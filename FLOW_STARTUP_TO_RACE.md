# פלואו הרצה — מפתיחת האפליקציה ועד תחילת הסיבוב

המסמך עוקב אחרי שרשרת הקריאות בפועל בקוד. סדר הסצנות נלקח מ-`ProjectSettings/EditorBuildSettings.asset`, ושיוך הסקריפטים לסצנות ולפריפאבים אומת לפי מזהי ה-GUID בקבצי ה-`.unity` וה-`.prefab`.

סדר הסצנות בבילד: `Loading` (0) → `LoginScene` → `EditProfile` → `Home` → `WaitingRoom` → `SampleScene` → `FinishRoom`.

---

## שלב 0 — סצנת Loading

הסצנה נטענת ראשונה. הסקריפט היחיד מהפרויקט שנמצא בה הוא `EntryScene` (שאר רכיבי ה-MonoBehaviour בסצנה שייכים ל-TextMeshPro ול-uGUI).

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 0.1 | EntryScene | `Start()` | בודק `SceneManager.GetActiveScene().name != "Loading"` ויוצא אם לא — כלומר הסקריפט פעיל רק כאן. אחרת קורא ל-`AuthenticateUser()`. |
| 0.2 | EntryScene | `AuthenticateUser()` | קורא ל-`PlayGamesPlatform.Instance.Authenticate(callback)` — אימות שקט מול Google Play Games. |
| 0.3 | EntryScene | callback של Authenticate | אם `status == SignInStatus.Success` → `RequestServerSideAccess(false, ProcessServerAuthCode)`. אחרת → `OnGooglePlaySignInFailed()`. |

### מסלול הצלחה

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 0.4 | EntryScene | `ProcessServerAuthCode(serverAuthCode)` | בונה `LoginWithGooglePlayGamesServicesRequest` עם `CreateAccount = true` ושולח ל-`PlayFabClientAPI.LoginWithGooglePlayGamesServices`. |
| 0.5 | EntryScene | `OnPlayFabLoginSuccess(result)` | קורא `PlayerPrefs.GetString("UserName")`. אם ריק → `SceneManager.LoadScene("EditProfile")`. אחרת → `SceneManager.LoadScene("Home")`. |

### מסלול כישלון

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 0.6 | EntryScene | `OnGooglePlaySignInFailed()` | בודק `PlayerPrefs.GetString("guestLogin") == "true"`. |
| 0.7 | EntryScene | אותה מתודה | אם כן: יוצר `new GuestLogin()` וקורא ל-`LoginAsGuest()`, ומיד אחר כך `SceneManager.LoadScene("Home")`. אם לא: `SceneManager.LoadScene("LoginScene")`. |
| 0.8 | GuestLogin | `LoginAsGuest()` | טוען מזהה מוצפן דרך `SecureStorage.LoadEncrypted("CustomGuestID")`, יוצר חדש אם אין, ומתחבר ב-`LoginWithCustomID`. בהצלחה קורא ל-`CheckIfPlayerHasDisplayName()`. |
| 0.9 | GuestLogin | `CheckIfPlayerHasDisplayName()` | שולף פרופיל מ-PlayFab; אם יש `DisplayName` → `Home`, אחרת → `EditProfile`. |

**נקודה בעייתית בשלב 0.7:** הפעולה `new GuestLogin()` יוצרת `MonoBehaviour` בקונסטרקטור — דבר ש-Unity לא תומך בו ומדפיס עליו אזהרה. בנוסף, `SceneManager.LoadScene("Home")` נקרא מיד, בלי להמתין לתשובה האסינכרונית של PlayFab, ובמקביל `LoginAsGuest` עצמו יטען סצנה בסיום. שתי טעינות סצנה מתחרות.

---

## שלב 1 — סצנת LoginScene (רק אם אין אורח שמור)

בסצנה יש שני סקריפטים מהפרויקט: `EntryScene` ו-`GuestLogin`. ה-`Start` של `EntryScene` יוצא מיד (שם הסצנה אינו "Loading"), ולכן שני הסקריפטים כאן מופעלים **מכפתורי ממשק בלבד**: `EntryScene.RetryAuthentication()` להתחברות ידנית ב-Google Play, ו-`GuestLogin.LoginAsGuest()` לכניסה כאורח.

*לא בדקתי את חיווט ה-onClick המדויק של הכפתורים בסצנה זו, ולכן איני בטוח איזה כפתור מחובר לאיזו מתודה.* התוצאה בשני המקרים זהה — מעבר ל-`Home` או ל-`EditProfile`.

---

## שלב 2 — סצנת EditProfile (רק בהרשמה ראשונה או כשאין שם)

הסקריפטים מהפרויקט בסצנה: `RegisterWithPlayFab`, `EditProfileManager`, `PlayfabLogin`, `InternetConnectionChecker`.

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 2.1 | RegisterWithPlayFab | `Start()` | ממלא את שדה השם מ-`PlayerPrefs("UserName")`, או מ-`PlayerPrefs("GooglePlayGamesDisplayNameInPlayFab")` אם הראשון ריק. |
| 2.2 | EditProfileManager | `Start()` → `ReplaceSpaceWithUnderscore()` | נרשם ל-`onValueChanged` ומסנן בזמן אמת אמוג'ים, תווים מיוחדים ורווחים מהשם. |
| 2.3 | RegisterWithPlayFab | `ContinueButtonClicked()` | מופעל מכפתור. מריץ `IsValidDisplayName` ואז `CheckIfUsernameExists(username)`. |
| 2.4 | RegisterWithPlayFab | `OnError` (עם `AccountNotFound`) | השם פנוי → `UpdateDisplayName()` → `UpdateUserTitleDisplayName` ב-PlayFab. |
| 2.5 | RegisterWithPlayFab | `OnDisplayNameUpdated()` | שומר `UserName` ו-`RegistrationStageCompleted` ב-PlayerPrefs וטוען `SceneManager.LoadScene("Home")`. |

הערה: `IsValidDisplayName` בודק מול `bannedWords`, אבל `LoadBannedWords()` בקלאס הזה **לא נקרא מאף מקום** — כך שרשימת המילים האסורות ריקה בפועל. בקלאס `Settings` המקבילה כן נטענת ב-`Start`.

---

## שלב 3 — סצנת Home (הלובי)

זו הסצנה הצפופה ביותר. הסקריפטים מהפרויקט שיושבים בה: `PhotonConnector`, `SpawnPlayers`, `NewSpawnPlayers`, `CustomActorNumberManager`, `GameLoader`, `WaitingRoomManager`, `LobbyUI`, `ShopManager`, `PhotonChatController`, `PhotonChatFriendController`, `PlayfabFriendController`, `FriendsOnlineStatusChecker`, `FriendRequestManager`, `NewUIDisplayInvites`, `UIUnconfirmedFriendsManager`, `UIAddFriend`, `InternetConnectionChecker`.

### 3א — התחברות ל-Photon

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 3.1 | PhotonConnector | `Awake()` | קורא `nickName` מ-`PlayerPrefs("UserName")`. |
| 3.2 | PhotonConnector | `Start()` | אם כבר מחוברים — יוצא. אחרת `ConnectToPhoton()`. |
| 3.3 | PhotonConnector | `ConnectToPhoton()` | מגדיר `AuthValues`, `AutomaticallySyncScene = true`, `NickName`, וקורא `PhotonNetwork.ConnectUsingSettings()`. |
| 3.4 | PhotonConnector | `OnConnectedToMaster()` | `PhotonNetwork.JoinLobby()`. |
| 3.5 | PhotonConnector | `OnJoinedLobby()` | מפעיל את האירוע הסטטי `GetPhotonFriends`, ואז: אם `PlayerPrefs("ConnectToMyFriendRoom_new")` ריק → `CreatePhotonRoom()`; אחרת `PhotonNetwork.JoinRoom(<שם החדר של החבר>)` ומאפס את המפתח. לבסוף מפעיל `OnLobbyJoined`. |
| 3.6 | PhotonConnector | `CreatePhotonRoom()` | `RoomOptions` עם `MaxPlayers = 5` ו-`EmptyRoomTtl = 30000`, ואז `PhotonNetwork.CreateRoom(null, ...)` — חדר בשם אקראי. |
| 3.7 | PhotonConnector | `OnJoinedRoom()` | שומר `previousRoomName` ומריץ `UpdateUI()`. |
| 3.8 | PhotonConnector | `UpdateUI()` | מגדיר את הסטטי `multiplayerGame = PhotonNetwork.PlayerList.Length > 1`. הדגל הזה שולט בהמשך בהתנהגות `LobbyUI`, `NetUI` ו-`WaitingRoomManager`. |

**אי-ודאות:** גם `WaitingRoomManager.Start()` (שנמצא באותה סצנה) קורא ל-`PhotonNetwork.AutomaticallySyncScene = true` ו-`PhotonNetwork.ConnectUsingSettings()`. סדר ה-`Start` בין שני האובייקטים אינו מוגדר ב-Unity, ולכן איני בטוח מי מהם מבצע בפועל את החיבור. אם `WaitingRoomManager` רץ ראשון, ה-`Start` של `PhotonConnector` ייצא מוקדם והשם (`AuthValues`/`NickName`) לא ייקבע — נקודה ששווה לבדוק.

### 3ב — יצירת הדמות בלובי

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 3.9 | SpawnPlayers | `Start()` | שם הסצנה הוא "Home", ולכן `IfGetpositionID()` **לא** נקרא. |
| 3.10 | SpawnPlayers | `OnJoinedRoom()` | קורא `InitialPosition()`. |
| 3.11 | SpawnPlayers | `InitialPosition()` | `PhotonNetwork.Instantiate("SimplePlayer", new Vector3(0,-10,0), ...)` — הדמות נוצרת מתחת לרצפה, ואז RPC `SetDontDestroyOnLoadForAllPlayers(viewID)`. |
| 3.12 | SpawnPlayers | `SetDontDestroyOnLoadForAllPlayers` [PunRPC] | `DontDestroyOnLoad` על אובייקט הדמות — כך היא שורדת את המעבר ל-WaitingRoom. |
| 3.13 | SpawnPlayers | `HandleMasterClientSetup()` | רק אצל ה-Master: מאתר `GameLoader`, מסמן `MasterClientIsFound = true` וקורא `CheckIfReady()`. |

הפריפאב שנוצר כאן הוא `Assets/Resources/SimplePlayer.prefab`, ועליו יושבים: `NetUI`, `ReadyButton`, `SkinManager`, `SkinSelect`, `SkinBuy`, `AboutPlayer`, `PlayerName`, `PlayerLevel`, `Settings`, `HomeThirdPersonAnimationsController`, `EditProfileManager`, `GuestToGooglePlayUpgrade` ו-`PhotonView`.

### 3ג — הקצאת מזהה עמדה

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 3.14 | NewSpawnPlayers | `OnJoinedRoom()` | אצל ה-Master בלבד: מקצה `playerId = 1`, שומר `PlayerPrefs("positionID") = 1`, ומשדר `SyncPlayerList` ל-All. |
| 3.15 | NewSpawnPlayers | `OnPlayerEnteredRoom(newPlayer)` | מקצה מזהה מהתור `availablePlayerIds` אם יש, אחרת `newPlayer.ActorNumber`, ומשדר `SyncPlayerList`. |
| 3.16 | NewSpawnPlayers | `SyncPlayerList` [PunRPC] | מוסיף ל-`playersInRoom`, משדר `RemovePlayerFromList` ומתחיל `WaitForPlayerObject`. |
| 3.17 | NewSpawnPlayers | `WaitForPlayerObject` (קורוטינה) | ממתין ל-`GameObject.Find(playerName)`, מציב `NetUI.myID`, קורא `SpawnPlayers.SpawnedPlayerFind(playerName)` ואז `NetUI.SaveMyID()`. |
| 3.18 | NetUI | `SaveMyID()` | `PlayerPrefs.SetInt("positionID", myID)` — הערך הזה הוא שיקבע את עמדת הזינוק בסצנת המירוץ. |
| 3.19 | SpawnPlayers | `SpawnedPlayerFind` → `PlayerSpawn(id, obj)` | מציב את הדמות באחת מחמש עמדות `waitingRoomSpawnPositions` ומפעיל את האובייקט. |

*הערה:* השם שלפיו מאתרים את האובייקט (`GameObject.Find(playerName)`) נקבע ב-`PlayerName.GetUserName()`, שרץ ב-`Start` של הדמות ומציב `mainPlayer.name = playerName`. התלות הזו בין קורוטינה לבין `Start` של אובייקט אחר היא תזמונית ולא מפורשת.

### 3ד — מסך הטעינה

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 3.20 | GameLoader | `Start()` → `LoadTitleData()` | `PlayFabClientAPI.GetTitleData`. |
| 3.21 | GameLoader | `OnGetTitleDataSuccess` | אם אין מפתח `CurrentXP` → `CreateCurrentXP()`; אחרת `CurrentXPFound = true` ו-`CheckIfReady()`. |
| 3.22 | GameLoader | `CheckIfReady()` | רק אם `MasterClientIsFound && CurrentXPFound` → `FinishLoading()` → `gameObject.SetActive(false)`. |

**נקודה בעייתית:** `MasterClientIsFound` נקבע רק ב-`SpawnPlayers.HandleMasterClientSetup`, שרץ אחרי `if(!PhotonNetwork.IsMasterClient) return;`. אצל לקוח שאינו Master הדגל לעולם לא נדלק, ולכן `FinishLoading` לא ייקרא. *איני בטוח* מה מסתיר את מסך הטעינה עבור לקוחות כאלה — ייתכן שיש אנימציה או אובייקט אחר בסצנה שמטפל בזה, וזה לא עולה מהקוד.

### 3ה — מעבר לחדר ההמתנה

יש שני מסלולים, והם נבדלים לפי `PhotonConnector.multiplayerGame`.

**מסלול יחיד (השחקן לבדו בחדר):**

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 3.23 | NetUI | `Play()` | מחובר לכפתור "Play" בפריפאב `SimplePlayer` (אומת ב-`m_OnClick` → `NetUI.Play`). קורא `ClearSentInvites(callback)`. |
| 3.24 | NetUI | `ClearSentInvites` | מריץ CloudScript בשם `clearSentInvites`; בהצלחה ה-callback מבצע `SceneManager.LoadScene("WaitingRoom")`. |

**מסלול מרובה משתתפים:**

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 3.25 | ReadyButton | `ImReady()` | מחובר לכפתורי המוכנות בפריפאב. משדר RPC `onReady` ל-All. |
| 3.26 | ReadyButton | `onReady` [PunRPC] | הופך את `imReady`, מעדכן אייקונים וטקסט, ואז `RpcSecure("SyncReadyStatus", ...)` לשאר. |
| 3.27 | WaitingRoomManager | `Update()` | יוצא מיד אם `!PhotonConnector.multiplayerGame`. אחרת `FindAllReadyPlayers()`. |
| 3.28 | WaitingRoomManager | `FindAllReadyPlayers()` | סורק `FindGameObjectsWithTag("Player")`, בודק `ReadyButton.imReady` בכל אחד. אם כולם מוכנים ו-`PhotonNetwork.IsMasterClient` — מסמן `isSceneLoaded` וקורא `ClearAllSentInvitesAndLoadScene()` (כי שם הסצנה "Home"). |
| 3.29 | WaitingRoomManager | `ClearAllSentInvitesAndLoadScene()` | מריץ `NetUI.ClearSentInvites` לכל שחקן; כשכולם הסתיימו בהצלחה → `LoadNextScene()`. |
| 3.30 | WaitingRoomManager | `LoadNextScene()` | `PhotonNetwork.LoadLevel("WaitingRoom")` — נטען אצל כולם בזכות `AutomaticallySyncScene`. |

הבדל שכדאי לשים לב אליו: המסלול היחיד משתמש ב-`SceneManager.LoadScene` (מקומי), והמסלול המרובה ב-`PhotonNetwork.LoadLevel` (מסונכרן).

---

## שלב 4 — סצנת WaitingRoom

הסקריפטים מהפרויקט בסצנה: `MapVotingManager`, `NPCSpawn`, `CustomActorNumberManager`, `InternetConnectionChecker`. אובייקט הדמות מ-Home ממשיך לחיות כאן דרך `DontDestroyOnLoad`.

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 4.1 | NPCSpawn | `Start()` | רק אצל ה-Master → `StartCoroutine(FindExistingIDs())`. |
| 4.2 | NPCSpawn | `FindExistingIDs()` | ממתין שנייה אחת, אוסף את כל `NetUI.myID` הקיימים, ומחשב `missingIDs` מתוך הטווח 1–5. |
| 4.3 | NPCSpawn | `SpawnNPC(id)` | `PhotonNetwork.Instantiate("NPCMainPlayer", ...)` בעמדה לפי `waitingRoomSpawnPositions`, מציב תחת `npcParent`, מפעיל `DontDestroyOnLoad(npcParent)`, נרשם ל-`SceneManager.sceneLoaded` לתיקון סיבוב, ומשדר `SetNPCName` עם שם אקראי. |
| 4.4 | MapVotingManager | `Start()` | מחבר את שני כפתורי המפה ל-`VoteForMap`, ואצל ה-Master שולח `SetStartTime(PhotonNetwork.Time)` ב-`AllBuffered`. |
| 4.5 | MapVotingManager | `Update()` | מחשב `timeLeft = 15 - (PhotonNetwork.Time - startTime)` ומעדכן טקסט. כשהזמן נגמר, ה-Master משדר `EndVoting` ב-`AllBuffered`. |
| 4.6 | MapVotingManager | `VoteForMap` / `ReceiveVote` / `RemoveVote` [PunRPC] | מנהלים את מוני ההצבעות אצל כולם. |
| 4.7 | MapVotingManager | `EndVoting` [PunRPC] | משווה את המונים (בתיקו — `Random.Range(1,3)`) וקורא `LoadMap(n)`. |
| 4.8 | MapVotingManager | `LoadMap(n)` | **שני הענפים טוענים את אותה סצנה** — `PhotonNetwork.LoadLevel("SampleScene")`. ההצבעה כרגע חסרת השפעה בפועל. |

*הערה:* `WaitingRoomManager` אינו נמצא בסצנה הזו (הוא סקריפט של סצנת Home בלבד), ולכן הענף שלו שמטפל ב-`"WaitingRoom"` — `PhotonNetwork.LoadLevel("SampleScene")` — הוא קוד מת. המעבר לסצנת המירוץ מתבצע אך ורק דרך `MapVotingManager`.

---

## שלב 5 — סצנת SampleScene (המירוץ)

הסקריפטים מהפרויקט בסצנה: `WorldManager`, `FinishLine`, `SpawnPlayers`, `MapBuilder`, `InGameUIManager`, `PositionIndicator`, `CameraFollow`, `CustomActorNumberManager`, `InternetConnectionChecker`.

### 5א — בניית המפה וניקוי דמות הלובי

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 5.1 | MapBuilder | `Start()` → `BuildMap()` | מערבב את `mapParts` בפישר-ייטס ומייצר אותם ברצף, כל אחד ב-300 יחידות בציר Z. הבנייה מקומית — *לא ראיתי סנכרון רשת של סדר החלקים, כלומר לכל לקוח עשוי להיבנות מסלול שונה.* |
| 5.2 | NetUI | `OnSceneLoaded(scene, mode)` | על דמות הלובי: כששם הסצנה `"SampleScene"` ובעלות מקומית → RPC `DestroyPlayer` ל-`AllBuffered`. |
| 5.3 | NetUI | `DestroyPlayer` [PunRPC] | `gameObject.SetActive(false)` — דמות הלובי מוסתרת (לא נהרסת). |

### 5ב — יצירת דמות המירוץ

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 5.4 | SpawnPlayers | `Start()` | שם הסצנה אינו "Home" → `IfGetpositionID()`. |
| 5.5 | SpawnPlayers | `IfGetpositionID()` | קורא `PlayerPrefs.GetInt("positionID")`, שולף ממנו עמדה מ-`scenePositions`, ומריץ `PhotonNetwork.Instantiate("MainPlayer", spawnPosition, ...)`. אחר כך RPC `AddPlayerToList(viewID)`. |
| 5.6 | SpawnPlayers | `AddPlayerToList` [PunRPC] | מוסיף את הדמות ל-`playersInGame` — הרשימה שמזינה את `PositionIndicator`. |

הפריפאב `Assets/Resources/MainPlayer.prefab` נושא: `ThirdPersonCharacterMove`, `ThirdPersonCharacterCollisionManager`, `ThirdPersonAnimationsController`, `SkinSpawn`, `NetUI`, `PlayerName`, `SoundEffects`, `SwipeManager` ו-`PhotonView`.

### 5ג — הרכבת הדמות

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 5.7 | SkinSpawn | `Awake()` | רק אצל הבעלים → `FindSelectedSkin()` → `PlayFabClientAPI.GetUserData`. |
| 5.8 | SkinSpawn | `OnDataRecieved` | קורא `SelectedSkinID` (ברירת מחדל 0) ומשדר `SetSkinForAll(viewID, skinIndex)` ל-All. |
| 5.9 | SkinSpawn | `SetSkinForAll` [PunRPC] | אצל הבעלים: `PhotonNetwork.Instantiate` של פריפאב הסקין, ואז RPC `SetSkinParent`. בכל הלקוחות: `StartCoroutine(InitializeComponents())`. |
| 5.10 | SkinSpawn | `SetSkinParent` [PunRPC] | מצמיד את הסקין כילד של הדמות ומקטין ל-`0.63`. |
| 5.11 | SkinSpawn | `InitializeComponents()` | ממתין פריים אחד ואז `ThirdPersonCharacterMove.Find3D_Object()` ו-`ThirdPersonCharacterCollisionManager.Find3D_Object()` — שמאתרים את `ThirdPersonAnimationsController` שבתוך הסקין. |
| 5.12 | ThirdPersonCharacterMove | `Start()` | אצל הבעלים: `FindPlayerCameraFollow()` (מציב `CameraFollow.target = transform` ומאתר את מצלמת ה-`MainCamera`), שומר `PlayerPrefs("StartSpeed")`, מאתר את חלקיקי `cameraWind` ומשהה אותם, ומאתחל `currentSpeed = m_Speed`. |
| 5.13 | ThirdPersonCharacterCollisionManager | `Start()` | אצל הבעלים: אוסף `FindGameObjectsWithTag("Respawn")`, מסמן `backToLife = true`, וקורא `myRacePlace()`. |
| 5.14 | PlayerName | `Start()` → `GetUserName()` | מציב את שם השחקן מעל הדמות ומסנכרן דרך `Custom Properties`. |

### 5ד — הספירה לאחור ותחילת הסיבוב

| # | קלאס | מתודה | מה קורה |
|---|---|---|---|
| 5.15 | FinishLine | `Start()` | מפעיל `WaitForPlayersToSpawn()` (ממתין עד שיש אובייקט עם התג `Player` ואז `FindPlayerTransforms()`) ו-`SelfEndGame()` (טיימר קשיח של 150 שניות שיסיים את הסיבוב בכל מקרה). |
| 5.16 | WorldManager | `Start()` | אצל ה-Master בלבד: `startTime = PhotonNetwork.Time + 3.0` ואז RPC `SetStartTime(startTime)` ב-`AllBuffered`. |
| 5.17 | WorldManager | `SetStartTime` [PunRPC] | כל לקוח שומר את `startTime` ומדליק `countdownStarted = true`. |
| 5.18 | WorldManager | `Update()` | מחשב `timeLeft = startTime - PhotonNetwork.Time` ומריץ את אנימציות "3", "2", "1" ב-`PlayNormalizedAnimation`, כל אחת בטווח שנייה משלה. |
| 5.19 | WorldManager | `Update()` — הענף האחרון | כש-`timeLeft <= 0`: מנגן את אנימציית `"Run"`, מציב **`startCompetition = true`** (סטטי) ומכבה את `countdownStarted`. **זו נקודת תחילת הסיבוב.** |

### 5ה — מה נפתח ברגע ש-startCompetition נדלק

| קלאס | מה משתנה |
|---|---|
| ThirdPersonCharacterMove | `HandleMovement` מתחיל להזיז את הדמות — עד לרגע זה תנאי `WorldManager.startCompetition` חסם את התנועה. גם `Jump()` ו-`Slide()` חסומים לפניו. |
| FinishLine | `Update()` יוצא מוקדם עד לרגע זה; מכאן מתחילים `UpdatePlayersPlace()` ו-`UpdateClosestPlayer()` (חישוב מקומות והעברת הכתר). |
| InGameUIManager | `Update()` מאפס את `countDownTimer_Text`. |

---

## תרשים מקוצר

```
Loading
  └─ EntryScene.Start → AuthenticateUser → Google Play → PlayFab
       ├─ הצלחה  → Home / EditProfile
       └─ כישלון → GuestLogin או LoginScene

Home
  ├─ PhotonConnector.Start → ConnectUsingSettings → JoinLobby → CreateRoom(max 5)
  ├─ SpawnPlayers.OnJoinedRoom → Instantiate("SimplePlayer") + DontDestroyOnLoad
  ├─ NewSpawnPlayers → הקצאת positionID → NetUI.SaveMyID
  └─ מעבר:
       ├─ יחיד:  NetUI.Play → SceneManager.LoadScene("WaitingRoom")
       └─ מרובה: ReadyButton.ImReady → WaitingRoomManager → PhotonNetwork.LoadLevel("WaitingRoom")

WaitingRoom
  ├─ NPCSpawn.FindExistingIDs → השלמת עמדות 1–5 בבוטים (DontDestroyOnLoad)
  └─ MapVotingManager (15 שניות) → EndVoting → PhotonNetwork.LoadLevel("SampleScene")

SampleScene
  ├─ MapBuilder.BuildMap (ערבוב מקומי)
  ├─ NetUI.OnSceneLoaded → הסתרת דמות הלובי
  ├─ SpawnPlayers.IfGetpositionID → Instantiate("MainPlayer") לפי positionID
  ├─ SkinSpawn.Awake → PlayFab → SetSkinForAll → Find3D_Object
  └─ WorldManager.Start → SetStartTime(+3s) → Update → startCompetition = true  ← תחילת הסיבוב
```

---

## מה לא הצלחתי לקבוע מהקוד

1. **סדר ה-`Start` בין `PhotonConnector` ל-`WaitingRoomManager`** בסצנת Home — שניהם קוראים ל-`ConnectUsingSettings()`, ו-Unity אינה מבטיחה סדר. לא בדקתי את `Script Execution Order` בהגדרות הפרויקט.
2. **מה מסתיר את מסך הטעינה אצל לקוח שאינו Master** — התנאי ב-`GameLoader.CheckIfReady` לא יכול להתקיים אצלו לפי הקוד.
3. **חיווט הכפתורים בסצנת LoginScene** — לא אימתתי איזה כפתור קורא ל-`RetryAuthentication` ואיזה ל-`LoginAsGuest`.
4. **סנכרון סדר חלקי המפה** — `MapBuilder` מריץ `Random` מקומי ללא seed משותף; לא מצאתי קוד שמסנכרן את הסדר בין לקוחות, אבל ייתכן שקיים מנגנון שלא זיהיתי.
5. **מי מציב `NPCMovementManager.finishPoint` ו-`supriceBoxManager`** בסצנת המירוץ — הקישור נעשה חלקית ב-`SupriceBoxManager.LinkNPCSupriceManagers`, אך לא עקבתי אחרי כל שרשרת האתחול של הבוטים.
