# Technical Interview Prep — FunkyRunaway

Concrete talking points sourced from this codebase. Every claim below was verified against the actual files.

---

# 1. Coroutines vs async/await

## The factual baseline

A grep for `async`, `await`, `Task<` and `UniTask` across `Assets/Scripts` returns **zero matches**.
Every asynchronous operation in this project is either a **PlayFab callback** or a **Unity coroutine**.

That is itself a good opening line: *"I know exactly what my codebase does and doesn't use, and I can tell you where each was the right call and where it wasn't."*

---

## 1a. Where a coroutine is the correct choice

### `ThirdPersonCharacterMove.JumpCoroutine(Vector3 targetPosition)`

```csharp
private IEnumerator JumpCoroutine(Vector3 targetPosition)
{
    Vector3 startingPosition = transform.position;
    float elapsedTime = 0f;

    while (elapsedTime < timeToJump)
    {
        float jumpProgress = elapsedTime / timeToJump;
        float yOffset = Mathf.Sin(jumpProgress * Mathf.PI) * jumpHeight;

        transform.position = Vector3.Lerp(startingPosition, targetPosition, jumpProgress)
                             + new Vector3(0, yOffset, 0);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation,
                                              r_Speed * Time.deltaTime);
        elapsedTime += Time.deltaTime;
        yield return null;          // ← resume next frame
    }
}
```

**Why a coroutine is right here:**

- The work is **per-frame interpolation**. `yield return null` means "continue on the next frame", which is exactly the granularity a jump arc needs.
- It is driven by `Time.deltaTime`, so it automatically respects `Time.timeScale` — pausing the game pauses the jump.
- It is **owned by the MonoBehaviour**. If the player object is destroyed mid-jump (disconnect, scene change), Unity kills the coroutine automatically. No dangling work touching a destroyed `transform`.

### `ThirdPersonCharacterCollisionManager.KillTimer()` → `backToLifeTimerDown()`

```csharp
public IEnumerator KillTimer()
{
    yield return new WaitForSeconds(1f);
    backToLife = false;
    player_3D.SetActive(true);
    view.RPC("PlayerActiveSet", RpcTarget.Others);
    StartCoroutine(backToLifeTimerDown());
}
```

A respawn is a **gameplay timer**, not an I/O wait. It should scale with game time and die with the object. Coroutine is correct.

Same category: `FinishLine.SelfEndGame()` (150-second hard race timeout), `ThirdPersonCharacterMove.Boost()` (2-second speed multiplier), `LightningSystem.LightningColliderActivate()`.

---

## 1b. Where async/await would be better

### `EntryScene` — the authentication chain

The startup flow is four sequential network steps, and it is currently expressed as **nested callbacks**:

```csharp
PlayGamesPlatform.Instance.Authenticate(OnGooglePlayAuthResult);
  → PlayGamesPlatform.Instance.RequestServerSideAccess(false, ProcessServerAuthCode);
      → PlayFabClientAPI.LoginWithGooglePlayGamesServices(request,
              OnPlayFabLoginSuccess, OnPlayFabLoginFailure);
          → GoToScene(...)
```

Because there is no linear control flow, the class needs machinery to stay correct:

- a `bool flowCompleted` guard checked at the top of **every** callback, so a late Google Play callback cannot navigate twice after the timeout already fired
- a separate `AuthTimeout` coroutine, restarted manually for the guest fallback
- error handling duplicated across four separate failure callbacks

With async/await the same logic collapses into readable, linear code:

```csharp
private async Task<string> ResolveDestinationAsync(CancellationToken ct)
{
    try
    {
        var status = await AuthenticateAsync(ct);
        if (status != SignInStatus.Success) return await GuestFallbackAsync(ct);

        var authCode = await RequestServerAccessAsync(ct);
        var login    = await PlayFabLoginAsync(authCode, ct);

        return HasUserName() ? HomeSceneName : EditProfileSceneName;
    }
    catch (OperationCanceledException) { return LoginSceneName; }   // timeout
    catch (PlayFabException)           { return await GuestFallbackAsync(ct); }
}
```

**What you gain:**

| Callbacks (today) | async/await |
|---|---|
| `flowCompleted` guard in 6 places | one `CancellationToken` |
| manual timeout coroutine | `cts.CancelAfter(8000)` |
| 4 separate error callbacks | one `try/catch` |
| control flow is implicit | control flow is the code |

### The worse case: `NewUIFriend`

`CheckIfThisPlayerSentInvite` → `CheckSentInvites` → `SendInvitation` → `AddFriendToSentInvites`.
Four chained PlayFab calls, each nested inside the previous one's success lambda, each with its own error lambda. This is the classic callback pyramid, and it is the strongest "here is where I would refactor" example in the project.

---

## 1c. The nuance that separates a good answer from a great one

**PlayFab's Unity SDK is callback-based, not Task-based.** You cannot simply `await` it. You wrap it:

```csharp
private static Task<LoginResult> PlayFabLoginAsync(LoginWithGooglePlayGamesServicesRequest req)
{
    var tcs = new TaskCompletionSource<LoginResult>();
    PlayFabClientAPI.LoginWithGooglePlayGamesServices(req,
        result => tcs.TrySetResult(result),
        error  => tcs.TrySetException(new PlayFabException(error)));
    return tcs.Task;
}
```

**And the danger you must name:** a C# `Task` is **not** owned by the MonoBehaviour. If the GameObject is destroyed mid-await, the continuation still runs and will touch a destroyed object — in the Editor this throws, in a build it can be worse. Coroutines do not have this problem.

Mitigations to mention: pass a `CancellationToken` tied to `OnDestroy`, check `if (this == null) return;` after every await, or use **UniTask**, which is allocation-free and integrates with Unity's player loop and object lifetime.

### The rule of thumb to state out loud

> **Coroutines for anything measured in frames. async/await for anything measured in network round trips.**

Jump arcs, respawn delays, countdowns → coroutine.
Login, fetch inventory, CloudScript → async.

---

# 2. Optimization, GC and Object Pooling

## 2a. Object pooling: the honest answer

**There is none.** A grep for pooling patterns across `Assets/Scripts` returns one comment about a static string list in `NPCSpawn` — no GameObject pool anywhere. There are **72 `Instantiate`/`Destroy` calls across 36 files.**

Do not pretend otherwise in an interview. Say: *"I have no pooling today, and I can point at exactly the three places where it would pay for itself first."*

### Candidate #1 — `SoundEffects.PlaySound()`

```csharp
GameObject audioSourceObject = Instantiate(audioSourcePrefab, transform.position, Quaternion.identity);
AudioSource audioSource = audioSourceObject.GetComponent<AudioSource>();
audioSource.clip = sound;
audioSource.Play();
Destroy(audioSourceObject, sound.length);
```

Every jump, every death, every surprise-box pickup allocates a GameObject + AudioSource and destroys it a second later. With 5 racers on screen this is a steady drip of garbage in the middle of gameplay. **Textbook pooling target:** a ring buffer of ~8 `AudioSource` components, claimed and released.

> Side finding worth mentioning: the RPC in this method is broken. It sends one argument —
> `photonView.RPC("PlaySoundRPC", RpcTarget.Others, sound.name)` — but the receiver is declared
> `PlaySoundRPC(string soundName, Vector3 position)`. Photon will not resolve a matching method.
> Remote sound effects are silently not playing.

### Candidate #2 — combat FX in `ThirdPersonCharacterCollisionManager`

`BombSpawn`, `BananaSpawn`, `BombExplosion` (two objects), `Kill` (blood), `RocketSpawn`, and `ringPrefab` on `StandZone` collisions. All raw `Instantiate`, none pooled, all short-lived. This is the "combat system" answer.

### Candidate #3 — `ZipLine.StartZipLine()`

```csharp
localZip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
localZip.AddComponent<Rigidbody>().useGravity = false;
```

Creating a **primitive with a mesh, collider and rigidbody at runtime**, then `Destroy`ing it. Should be a pre-made pooled prefab.

---

## 2b. The CPU bottleneck to name

### `ThirdPersonCharacterCollisionManager.Update()`

```csharp
private void Update()
{
    if (!view.IsMine) return;
    ...
    GameObject[] players = GameObject.FindGameObjectsWithTag("Player");   // every frame
    foreach (GameObject player in players) { ...distance check... }
    if (!foundPlayerAhead)
        foreach (GameObject player in players) { ...second pass... }
}
```

Why this is the answer to give:

- `FindGameObjectsWithTag` walks the scene **and allocates a new array every call**. That array is garbage 16 ms later.
- It runs **per frame, per player**. In a 5-player race that is 5 arrays per frame — roughly **300 allocations per second at 60 fps**, before any gameplay FX.
- Two `foreach` passes over the same set makes it O(n²) across the room.

**The fix:** the player list only changes on join/leave. Cache it, and refresh from `OnPlayerEnteredRoom` / `OnPlayerLeftRoom` — Photon callbacks that already exist in `FinishLine` and `SpawnPlayers`. Event-driven instead of polled.

### Runner-up: `FinishLine.UpdatePlayersPlace()`

```csharp
var activePlayers = players.Where(p => !finishedPlayers.Contains(p)).ToList();
var playerDistances = activePlayers
    .Select(p => new { p, distance = Vector3.Distance(p.transform.position, transform.position) })
    .OrderBy(x => x.distance)
    .ToList();
```

Also every frame. Each `new { ... }` is an **anonymous class → heap allocation**, one per player per frame. Plus two `ToList()` arrays and the `OrderBy` sort buffer. Place ordering does not need 60 Hz — 4 Hz is imperceptible.

### Honourable mention

`ThirdPersonCharacterMove.SpeedLost()` calls `GetComponent<Rigidbody>()` **three times in a single statement**. The class already caches `rb` in `Start()`.

---

## 2c. How you would actually investigate — the profiling story

Interviewers want the *method*, not the conclusion.

**1. Profile on device, not in the Editor.**
Build a **Development Build** with **Autoconnect Profiler** and **Deep Profiling Support**. Editor numbers include Editor overhead and mislead on mobile. This project targets Android — an ARM mid-tier phone behaves nothing like a desktop.

**2. CPU Usage module → Hierarchy view, sort by `GC Alloc`.**
This is where `FindGameObjectsWithTag` and the LINQ chain surface immediately: a per-frame allocation with a big number next to it.

**3. Confirm with the Memory module.**
Watch the sawtooth. Frequent GC spikes on a mobile game manifest as periodic frame hitches — exactly the "stutter every few seconds" complaint.

**4. Use Deep Profile sparingly.**
It instruments every method call and distorts absolute timings. Use it to find *which* method, then turn it off and use `ProfilerMarker` / `Profiler.BeginSample` around the suspect block for clean numbers.

**5. Frame Debugger for the render side.**
Separate axis. Step draw calls to see batching breaks. Relevant here because the UI Canvas work we did in `Loading` and `LoginScene` — post-processing over static screens, raycast targets, HDR — was exactly this class of waste.

**6. Close the loop with a number.**
"Before: X ms/frame and Y KB/frame allocated. After caching the player list: A and B." A measured delta is worth more than a described optimisation.

---

# 3. AI Tooling — Rules, Skills, MCP

## 3a. The Rule

First — a correction worth making, because it demonstrates you read your own code:

> **The obvious rule "always use `PhotonNetwork.Instantiate` for networked objects" would be wrong for this project.**
> `ThirdPersonCharacterCollisionManager.BombSpawn` is marked `[PunRPC]` and calls plain `Instantiate`.
> That is deliberate and correct: the RPC fires on every client and each one spawns its own local
> copy. For short-lived FX this is cheaper than a networked instantiate, because it creates no
> `PhotonView`, no ownership record, and nothing to clean up. A blanket rule would have "fixed"
> working code into something slower.

### The rule I would actually add

```
Never mutate authoritative player state from the client.
Currency, XP, inventory and progression must be granted through PlayFab CloudScript,
never through PlayFabClientAPI. If a change makes the client the source of truth,
stop and flag it instead of implementing it.
```

**Grounded in a real bug in this codebase.** `FinishLine.AddCurrency()`:

```csharp
PlayFabClientAPI.AddUserVirtualCurrency(request, ...);   // client grants itself coins
```

Any player can call this. Note that `AddXPViaCloudScript()` in the *same class* does it correctly via `ExecuteCloudScript` — so the codebase already contains both the bug and its own fix pattern.

**Runner-up rules**, both earned the hard way in this project:

- *Before editing any `.unity` or `.prefab` file, confirm the scene is closed in the Editor* — otherwise Unity overwrites the YAML on save.
- *Do not add `public static` fields for cross-object state.* There are already ~11, and one of them (`ZipLine.zipping`) is a single global boolean representing whether **anyone** is ziplining, in a game where five players can zipline at once.

## 3b. The Skill

**`scene-audit`** — because it is the workflow we ran manually three times and it is entirely mechanical.

Given a scene name, it would:

1. Resolve every `m_Script: {fileID: 11500000, guid: X}` against the `.cs.meta` GUIDs, producing the true component inventory. *This matters because folder names lie in this project — `WaitingRoomManager` lives in `Home Scene Scripts/` and only exists in the Home scene.*
2. Flag **unassigned serialized references** (`{fileID: 0}` on a non-nullable field). This alone would have caught `socialNotifications` in `Home.unity`, which throws an exception every three seconds.
3. Report render waste: post-processing Volumes on UI-only scenes, `m_HDR: 1`, `m_RaycastTarget: 1` on non-interactive graphics, culling masks set to Everything.
4. Report `m_IsActive: 0` on objects whose scripts other code expects to find — which is the root cause of the `GameLoader` NullReference.

It is a good Skill because the output is deterministic, verifiable from files, and the same checks apply to all seven scenes.

Alternatives: `photon-rpc-map` (enumerate every `[PunRPC]` and its callers — would have caught the `PlaySoundRPC` signature mismatch), `playfab-audit` (list every `PlayFabClientAPI` write that should be CloudScript).

## 3c. MCP

MCP lets an agent call **live systems**, not just read files. Three that fit this project:

**PlayFab MCP** — query TitleData, player data, currencies and CloudScript logs from inside the Editor.
Concrete payoff: the console currently logs `Price not found for skin: Free` from `SkinManager`. Today diagnosing that means opening the PlayFab dashboard and eyeballing the `SkinPrices` JSON. With an MCP the agent reads the code *and* the live TitleData and answers directly: *"`skinBuyButtons[0].name` is `Free`, but the `SkinPrices` key is `Default` — rename one."* That is a class of bug you cannot find from files alone, because the code is correct and the **data** is wrong.

**Photon dashboard MCP** — CCU, room lifetimes, disconnect cause distribution. Would let you ask "what fraction of races end in a mid-race disconnect, and on which regions?" — a live-ops question, answered without leaving the Editor.

**Unity Editor MCP** — already installed in this project. Gives the agent the live scene hierarchy, the console, and play-mode state. This closes the exact gap hit repeatedly during the optimisation work: an agent editing scene YAML **cannot verify a visual change**. The `CanvasScaler` switch from Constant Pixel Size to Scale With Screen Size had to be handed back to a human because nothing in the files says what the screen looks like.

### The point to land

The interesting capability is not any single MCP — it is the **intersection**:

> code (files) + live backend config (PlayFab MCP) + live editor state (Unity MCP)

That combination lets an agent answer *"does this code path actually match the deployed configuration?"* — which is where a large share of live-ops bugs live, and which no single source can answer alone.
