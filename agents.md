# FunkyRunaway — Agent Context

Mobile multiplayer racing game (Fall Guys / Subway Surfers style). Unity 6000.5.1f1, URP, Android **landscape**.
(Verified from CanvasScaler reference resolutions across Home and SampleScene — all width > height.
An earlier version of this file said "portrait". That was wrong.)
Company `energyapp`, product name `FunkyRunaway`, repo folder `RunRunRun`.

---

## Stack

| Layer | Tech |
|---|---|
| Networking | Photon PUN 2 + Photon Chat |
| Backend | PlayFab (TitleId `EB66F`) — auth, currencies, XP, friends, CloudScript |
| Auth | Google Play Games, with guest fallback (`LoginWithCustomID`) |
| Render | URP 17.5, asset at `Assets/Renderer/New Universal Render Pipeline Asset.asset` |
| Navigation | Unity AI Navigation (NavMesh) — used only by NPC bots |

**Not used despite being installed:** `com.unity.netcode.gameobjects`, `com.unity.services.lobby`.
A grep for `Unity.Services` across `Assets/Scripts` returns one commented-out `using`. All networking is Photon.

---

## Scene flow

```
Loading (build index 0)
  └─ EntryScene.Start → Google Play auth → PlayFab
       ├─ success → Home | EditProfile
       └─ fail    → GuestLogin → Home | EditProfile, or LoginScene

Home  (the lobby — heaviest scene in the project)
  ├─ PhotonConnector → ConnectUsingSettings → JoinLobby → CreateRoom(max 5)
  ├─ SpawnPlayers.OnJoinedRoom → Instantiate "SimplePlayer" + DontDestroyOnLoad
  ├─ NewSpawnPlayers → assigns positionID → NetUI.SaveMyID → PlayerPrefs
  └─ exit:
       solo  → NetUI.Play          → SceneManager.LoadScene("WaitingRoom")
       multi → ReadyButton.ImReady → WaitingRoomManager → PhotonNetwork.LoadLevel("WaitingRoom")

WaitingRoom
  ├─ NPCSpawn — master fills empty slots 1..5 with bots
  ├─ NPCParentOrientation — on "npcParent"; DontDestroyOnLoad singleton that adopts every
  │    bot so they survive the load, and on entering a non-WaitingRoom scene rotates itself
  │    180° to mirror the lobby formation onto the start grid
  └─ MapVotingManager — 15s vote → PhotonNetwork.LoadLevel("SampleScene")

SampleScene (the race)
  ├─ MapBuilder.BuildMap — local Fisher-Yates shuffle, 300 units apart on Z
  ├─ NetUI.OnSceneLoaded → hides the lobby avatar
  ├─ SpawnPlayers.IfGetpositionID → Instantiate "MainPlayer" at slot from PlayerPrefs
  ├─ SkinSpawn.Awake → PlayFab → SetSkinForAll RPC → Find3D_Object
  └─ WorldManager.Start → SetStartTime(+3s) → Update → startCompetition = true  ← race begins

FinishRoom — podium, rewards already granted in FinishLine
```

Full trace: `FLOW_STARTUP_TO_RACE.md`. Class inventory: `SCRIPTS_INDEX.md`. Architecture critique: `REVIEW_01_LOADING_ARCHITECTURE.md`.

---

## Key prefabs

Both live in `Assets/Resources/` because Photon requires it.

- **`SimplePlayer.prefab`** — the *lobby* avatar. Carries `NetUI`, `ReadyButton`, `SkinManager`, `SkinSelect`, `SkinBuy`, `AboutPlayer`, `PlayerName`, `PlayerLevel`, `Settings`, `EditProfileManager`, `GuestToGooglePlayUpgrade`, `HomeThirdPersonAnimationsController`.
- **`MainPlayer.prefab`** — the *race* character. Carries `ThirdPersonCharacterMove`, `ThirdPersonCharacterCollisionManager`, `ThirdPersonAnimationsController`, `SkinSpawn`, `NetUI`, `PlayerName`, `SoundEffects`, `SwipeManager`.
- **`NPCMainPlayer.prefab`** — bot. `NPCData`, `NPCMovementManager`, `NPCSkinSpawn`, `AgentLinkMover`.

These two player prefabs are **different objects with different components**. Code that assumes one will break on the other — see the known `ThirdPersonCharacterMove is null` error below.

---

## Conventions in this codebase (descriptive, not prescriptive)

**State travels through `PlayerPrefs` as loose string keys.** There is no `DontDestroyOnLoad` service object holding app state. Keys in use:

```
UserName, guestLogin, positionID, StartSpeed, playerFinishPlace,
playerLastPos_x/y/z, ConnectToMyFriendRoom_new, RegistrationStageCompleted,
soundStatus, gameInvitesStatus, friendsRequestsStatus, joystickToRightStatus,
GooglePlayGamesDisplayNameInPlayFab, CustomGuestID (AES-encrypted)
```

`positionID` is the critical one: written in Home, read in SampleScene to pick the start slot.

**Cross-object communication uses public static fields.** Treat these as global variables:

```
WorldManager.startCompetition          ThirdPersonCharacterMove.stop
ThirdPersonCharacterCollisionManager.backToLife / .boost / .noPlayers
PhotonConnector.multiplayerGame        NetUI.shopMenuIsActive
SupriceBoxManager.noLimitHealth        CameraFollow.target
ZipLine.zipping                        ShopManager.coins / .instance
LobbyUI.connectionProblems
```

**Naming is inconsistent.** `lammout`, `SupriceBoxManager` (sic), `PhotonScripts/` holding PlayFab classes, `Home Scene Scripts/` holding `WaitingRoomManager`. Don't "fix" names without being asked — inspector references break.

---

## Known issues — do not re-report these as discoveries

Verified in code. Fix only when asked.

| Issue | Location |
|---|---|
| `GameLoader` never runs — its GameObject ships with `m_IsActive: 0` | `Home.unity` line ~3678 |
| `SpawnPlayers.HandleMasterClientSetup` NullReferences because of the above | `SpawnPlayers.cs:89` |
| `socialNotifications` + `socialNotificationsCount_Text` unassigned → exception every 3s | `Home.unity` line ~4057 |
| Two `InvokeRepeating(..., 3f)` fire PlayFab `GetUserData` forever in the lobby | `FriendRequestManager.cs:23`, `NewUIDisplayInvites.cs:43` |
| Duplicate `ConnectUsingSettings()` — race between two `Start` methods | `PhotonConnector.cs:30` vs `WaitingRoomManager.cs:22` |
| QuickOutline reads `vertices`/`normals` on meshes with `isReadable: false` — fails on ~12 meshes | `Outline.cs:224` |
| `ThirdPersonAnimationsController` looks for `ThirdPersonCharacterMove`, absent on the lobby avatar | `ThirdPersonAnimationsController.cs:23` |
| Map vote is cosmetic — both branches load `SampleScene` | `MapVotingManager.cs:121` |
| `LoadBannedWords()` is never called → the name filter is empty at registration | `RegisterWithPlayFab.cs:170` |
| Hardcoded AES key `"YourSecretKey1234"` | `SecureStorage.cs:8` |
| Google service-account JSON committed inside `Assets/` → ships in the build | `Assets/divine-quest-430715-d3-*.json` |
| `ZipLine.zipping` is static but 5 players can zip simultaneously | `ZipLine.cs:16` |

### Performance traps

- `ThirdPersonCharacterCollisionManager.Update` calls `GameObject.FindGameObjectsWithTag("Player")` **every frame, per player**.
- `FinishLine.Update` runs `Where().Select().OrderBy().ToList()` **every frame** — constant GC pressure.
- `MapBuilder` shuffles with unsynchronized `Random` — clients may build different tracks. No sync code found.

### Dead code — fully commented out, no active class

`UIInvite.cs`, `UIDisplayInvites.cs`, `UIDisplayRequests.cs`, `PhotonChat/FriendRequestController.cs`.
Superseded by `NewUIInvite`, `NewUIDisplayInvites`, `UIDisplayFriendsRequests`, `FriendRequestManager`.
Also dead: the `"WaitingRoom"` branch in `WaitingRoomManager.FindAllReadyPlayers` — that script only exists in the Home scene.

---

## Optimization work in progress

Tracked in `OPTIMIZATION_01_LOADING.md`.

**Loading scene — done.** Deleted the global `PP` Volume (it ran Bloom + ACES tonemapping + vignette over a static screen), disabled post-processing/HDR/MSAA/occlusion culling on the camera, narrowed the culling mask to UI, cleared the skybox, turned off raycast targets, switched CanvasScaler to Scale With Screen Size 1080×1920, disabled mipmaps on `Blue.jpg`.
`EntryScene.cs` rewritten: parallel `LoadSceneAsync` preload of Home, auth timeout, `targetFrameRate`, and three bug fixes.
`GuestLogin.cs` gained an optional `Action<string>` callback so `EntryScene` owns all navigation.

**LoginScene — done.** Deleted the `PP` GameObject and set 6 of 8 graphics to `m_RaycastTarget: 0` (the two Button target graphics on GameObjects `1188638300` and `1211411147` stay at 1). Camera: `m_HDR` → 0, `m_AllowMSAA` → 0, `m_OcclusionCulling` → 0, culling mask → 32 (UI only), far clip → 200. `UniversalAdditionalCameraData`: `m_RenderPostProcessing` → 0, `m_RenderShadows` → 0. `Canvas.m_RenderMode` → 1. `CanvasScaler`: mode → 1, reference resolution → 1080×1920, match → 0.5. Mipmaps off on `icons8-account-100 (1).png`, `720284.png`, `SearchInput.png`.
**The CanvasScaler change still needs a visual check** — it affects layout and cannot be verified from files. Open the scene and compare the Game view at 1080×2400 and 1080×1920.

Still pending in code (separate change): the LoginScene retry button calls `EntryScene.RetryAuthentication`, but `Start` returns early in that scene so **no timeout is armed** on that path.

---

## Working rules

- **Scene and prefab files are YAML.** Editing them while Unity has the scene open means Unity overwrites the change on save. Ask the user to close the scene first, or verify afterwards.
- **Never mass-replace `m_RaycastTarget`** — Button target graphics need it on.
- **Verify before asserting.** Scene membership is resolvable by matching `m_Script: {fileID: 11500000, guid: X}` against the `.cs.meta` guids. Do that instead of guessing from folder names — the folder names lie.
- **Say when you are unsure.** The user values a flagged uncertainty over a confident guess. Several real bugs in this project were found by chasing "I'm not sure what triggers this".
- **No visual verification is possible from files.** Anything affecting layout, colour, or Game view must be handed back to the user to check.
- **Do not rewrite systems wholesale.** The game works. Incremental, reversible changes only.
