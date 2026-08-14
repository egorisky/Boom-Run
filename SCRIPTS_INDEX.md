# מפת הסקריפטים — Assets/Scripts

סך הכול נסרקו 88 קבצי `.cs`, ובהם 90 קלאסים פעילים ו-enum אחד. ארבעה קבצים מכילים קוד מוער בלבד ואין בהם קלאס פעיל.

הערה על עמודת הירושה: הבסיסים `MonoBehaviourPun`, `MonoBehaviourPunCallbacks` ו-`Singleton<T>` כולם יורשים בסופו של דבר מ-`MonoBehaviour`, ולכן מסומנים "כן". הבסיס המדויק מצוין בסוגריים.

---

## תיקיית השורש

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| AnimatedBoosterPath | מגלגל את היסט הטקסטורה של מסלול הבוסטר כדי ליצור אשליית זרימה. | כן |
| BendControllerRadial | מזין לשיידר הגלובלי פרמטרי עיקום עולם ליצירת אפקט אופק מעוגל. | כן |
| BombWorkSystem | מחזיק הפניה לשחקן שהניח את הפצצה או הבננה, כדי למנוע פגיעה עצמית. | כן |
| CameraFollow | עוקב בהחלקה אחרי השחקן המקומי עם הגבלת ציר X ואפקט רעידת מצלמה. | כן |
| CameraFollowPlayers | מזיז את המצלמה בציר Z לפי מספר השחקנים שנכנסו או יצאו מהחדר. | כן (MonoBehaviourPunCallbacks) |
| FinishLine | מנהל את קו הסיום — דירוג מקומות, כתר מוביל, פרסים ומעבר לחדר הסיום. | כן (MonoBehaviourPunCallbacks) |
| FinishRoomManager | מתחבר לחדר "FinishRoom" ומפעיל את הכתר עבור הזוכה. | כן (MonoBehaviourPunCallbacks) |
| InGameUIManager | מנהל את ממשק המשחק בזמן מירוץ — טיימר ספירה וכפתורי פעולה. | כן |
| JumpBooster | מקפיץ שחקן שנוגע בו אל יעד מוגדר ומסובב את הפרופלור. | כן |
| KickingSpinnerManager | מסובב מכשול סביב ציר ודוחף באימפולס שחקנים שנפגעים. | כן |
| lammout | מסנכרן מיקום וסיבוב ברשת עם פיצוי לאג, אינטרפולציה וטלפורט למרחק חריג. | כן (MonoBehaviourPun) |
| LobbyUI | מנהל את ממשק הלובי — חלון חברים והזמנות, טוגלים והודעות ניתוק. | כן (MonoBehaviourPunCallbacks) |
| MapBuilder | מערבב את חלקי המפה באלגוריתם פישר-ייטס ומרכיב מסלול רציף בציר Z. | כן |
| NetUI | מנהל את הממשק של אובייקט השחקן המרושת — חנות, הגדרות, מזהה עמדה ומעברי סצנה. | כן (MonoBehaviourPunCallbacks) |
| PlayerCameraFollow | עוטף מצלמת Cinemachine ומצמיד אותה לשחקן שנבחר. | כן (Singleton&lt;T&gt;) |
| PlayerControllerNet | מסנכרן מיקום פתיחה ברשת עם תיקון השהיה ומפעיל טיימר התחלה. | כן (MonoBehaviourPunCallbacks) |
| PlayerListUI | מציג ברשימת טקסט את שמות כל השחקנים המחוברים לחדר. | כן (MonoBehaviourPunCallbacks) |
| PlayerName | קובע ומסנכרן את שם השחקן מעל הדמות דרך Custom Properties. | כן (MonoBehaviourPunCallbacks) |
| ReadyButton | מנהל את מצב המוכנות של השחקן ומסנכרן אותו לכל שאר החדר. | כן (MonoBehaviourPunCallbacks) |
| RocketMovement | טיל מונחה עם חיזוי מסלול המטרה וסטייה מלאכותית לאפקט ויזואלי. | כן |
| RoomList | אוסף ומדפיס את רשימת החדרים הפתוחים והגלויים בלובי. | כן (MonoBehaviourPunCallbacks) |
| Settings | מנהל הגדרות משתמש ושינוי שם תצוגה עם סינון מילים אסורות. | כן |
| ShopManager | טוען ומציג מ-PlayFab את יתרות המטבעות (FC) והגביעים (GB). | כן |
| SoundEffects | מנגן אפקטי קול מקומיים ומסנכרן אותם לשאר השחקנים. | כן (MonoBehaviourPunCallbacks) |
| SpawnPlayerFinishRoom | יוצר את דמות השחקן על הפודיום לפי מקום הסיום שנשמר. | כן (MonoBehaviourPunCallbacks) |
| SupriceBoxManager | מגריל את תוכן קופסת ההפתעה לפי המיקום במירוץ, כולל מנגנון "רחמים". | כן |
| SwipeManager | שלד ריק לזיהוי החלקות מסך — כל הלוגיקה מוערת. | כן |
| ThirdPersonAnimationsController | מתרגם מצבי משחק לפרמטרים וטריגרים של האנימטור. | כן |
| ThirdPersonCharacterCollisionManager | מטפל בהתנגשויות, מלאי חפצים, הפעלת פאוור-אפים, מוות והחייאה. | כן (MonoBehaviourPun) |
| ThirdPersonCharacterMove | תנועת השחקן — ג'ויסטיק, האצה הדרגתית, קפיצה, ריצה על קיר ובוסט. | כן (MonoBehaviourPun) |
| WorldManager | מנהל ספירה לאחור מסונכרנת ברשת ומכריז על תחילת המירוץ. | כן (MonoBehaviourPunCallbacks) |
| ZipLine | מצמיד את השחקן לגלגלת ומחליק אותו אל נקודת היעד. | כן |

## Core

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| Singleton&lt;T&gt; | בסיס גנרי שמאתר או יוצר מופע יחיד מסוג Component בסצנה. | כן |

## Edit Profile Scene Scripts

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| EditProfileManager | מסנן ומנרמל בזמן אמת את שדה שם המשתמש מתווים לא חוקיים. | כן (MonoBehaviourPunCallbacks) |
| PlayfabLogin | התחברות דרך פייסבוק ל-PlayFab ועדכון שם תצוגה — לא בשימוש בזרימה הראשית. | כן |
| RegisterWithPlayFab | רושם או מעדכן שם תצוגה ב-PlayFab לאחר ולידציה, ומעביר לסצנת הבית. | כן |

## Global Scripts

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| InternetConnectionChecker | מזהה נתק אינטרנט, עוזב את החדר ומחזיר את השחקן לסצנת הטעינה. | כן |

## Home Scene Scripts

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| AboutPlayer | מציג כרטיס שחקן — מטבעות, רמה ומזהה — ומאפשר הוספה או הסרה כחבר. | כן (MonoBehaviourPunCallbacks) |
| FriendsOnlineStatusChecker | לקוח Photon עצמאי לבדיקת סטטוס מקוון של חברים מחוץ לחדר. | כן |
| GameLoader | מוודא קיום ערך CurrentXP ואיתור מאסטר לפני הסרת מסך הטעינה. | כן |
| GuestToGooglePlayUpgrade | משדרג חשבון אורח לחשבון Google Play מקושר דרך PlayFab. | כן |
| HomeThirdPersonAnimationsController | מבצע מעברי משקל חלקים לשכבת אנימציה בסצנת הבית. | כן |
| PlayerLevel | מחשב ומציג רמה, סליידר ניסיון וסמל לפי מערך ערכי סף. | כן |
| WaitingRoomManager | בודק שכל השחקנים לחצו "מוכן" וטוען את הסצנה הבאה. | כן (MonoBehaviourPunCallbacks) |

## Loading Scene Scripts

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| EntryScene | זרימת הכניסה — אימות Google Play ואז PlayFab, עם נפילה לאורח או למסך התחברות. | כן |
| GooglePlayauthentication | התחברות ידנית ב-Google Play והעברת קוד האימות ל-PlayFab. | כן |
| GuestLogin | התחברות אנונימית עם מזהה מכשיר מוצפן ובדיקת קיום שם תצוגה. | כן |
| SecureStorage | הצפנת AES ופענוח של ערכים הנשמרים ב-PlayerPrefs. | לא (static) |

## Main Player Scripts

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| CrownPosition | מפעיל ומכבה את הכתר מעל הדמות בקריאת RPC. | כן (MonoBehaviourPunCallbacks) |

## NPCScripts

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| OffMeshLinkMoveMethod | מונה (enum) המגדיר את שיטת המעבר בקישורי NavMesh. | לא (enum) |
| AgentLinkMover | מזיז סוכן NavMesh לאורך OffMeshLink בקפיצה פרבולית או לפי עקומה. | כן |
| NPCData | מחזיק את המזהה ואת שם התצוגה של הבוט. | כן |
| NPCMovementManager | מנווט את הבוט ליעד, מאתר קופסאות הפתעה ומנהל אנימציות ומיקום במירוץ. | כן (MonoBehaviourPun) |
| NPCSkinSpawn | בוחר סקין אקראי לבוט, יוצר אותו ומחבר את רכיבי התנועה. | כן |

## PhotonChat

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| PhotonChatController | מתחבר ל-Photon Chat ומפרש הודעות פרטיות של הזמנה, דחייה וחיפוש. | כן |
| PhotonChatFriendController | מסנכרן את רשימת החברים מ-PlayFab אל Photon Chat ומנהל את הסטטוסים. | כן |
| *FriendRequestController.cs* | הקובץ מוער במלואו — אין בו קלאס פעיל. | — |

## PhotonScripts

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| CreateAndJoinRooms | יצירה או הצטרפות לחדר לפי שם שהוקלד, וטעינת חדר ההמתנה. | כן (MonoBehaviourPunCallbacks) |
| FriendRequestManager | טוען בקשות חברות ורשימת חברים, ומעדכן את מונה ההתראות החברתיות. | כן |
| NewSpawnPlayers | מקצה מזהי עמדה לשחקנים הנכנסים לחדר ומסנכרן את הרשימה. | כן (MonoBehaviourPunCallbacks) |
| PlayerInfo | מבנה נתונים לשם, מזהה ותפוסת עמדה של שחקן. | לא |
| NewUIDisplayInvites | טוען הזמנות למשחק, מסנן פגי תוקף ומציג אותן בממשק. | כן |
| Invite | מבנה נתונים להזמנה בודדת — חדר, שולח וחותמת זמן. | לא |
| InvitesList | עטיפה לרשימת הזמנות לצורך פענוח JSON. | לא |
| NewUIFriend | שורת חבר בממשק — שליחת הזמנה, בדיקת הקפאה והסרת חבר. | כן |
| InviteList | עטיפה לרשימת הזמנות שהתקבלו. | לא |
| InviteData | מבנה נתונים להזמנה בודדת שהתקבלה. | לא |
| NewUIInvite | כרטיס הזמנה בממשק — קבלה ומעבר לחדר החבר, או דחייה. | כן |
| PhotonConnector | מתחבר ל-Photon, יוצר או מצטרף לחדר ומזהה מצב מרובה משתתפים. | כן (MonoBehaviourPunCallbacks) |
| PhotonFriendController | שולף חברים מ-PlayFab ומאתר אותם ב-Photon בקצב רענון קבוע. | כן (MonoBehaviourPunCallbacks) |
| PhotonStatus | אובייקט נתונים לסטטוס הצ'אט של שחקן — שם, קוד סטטוס והודעה. | לא |
| PlayFabEvent | אובייקט נתונים לאירוע PlayFab — שם ומילון נתונים. | לא |
| PlayFabEventsManager | מנהל אירועים סטטי המרים אירועי PlayFab למאזינים. | לא (static) |
| PlayfabFriendController | הוספה, הסרה ושליפה של רשימת החברים מול PlayFab. | כן |
| SpawnPlayers | יוצר את השחקנים במיקומי הפתיחה ומנהל את רשימת השחקנים במשחק. | כן (MonoBehaviourPunCallbacks) |
| UIAddFriend | שולח בקשת חברות לפי שם תצוגה ומעדכן את רשימת הבקשות שנשלחו. | כן |
| FriendRequestData | עטיפה לרשימת בקשות החברות שנשלחו. | לא |
| UIDisplayFriends | בונה את רשימת החברים בממשק מתוך אירועי עדכון החברים. | כן |
| UIDisplayFriendsRequests | טוען בקשות חברות מ-PlayFab ומייצר עבורן פריטי ממשק. | כן |
| UIFriend | פריט חבר בממשק הישן — סטטוס מקוון, שליחת הזמנה והסרה. | כן |
| UIFriendRequest | כרטיס בקשת חברות — אישור או דחייה מול PlayFab ו-CloudScript. | כן |
| UIUnconfirmedFriend | פריט בקשה ממתינה בממשק, עם אפשרות ביטול. | כן |
| UIUnconfirmedFriendsManager | טוען ומנהל את רשימת בקשות החברות שנשלחו וטרם אושרו. | כן |
| *UIDisplayInvites.cs* | הקובץ מוער במלואו — אין בו קלאס פעיל. | — |
| *UIDisplayRequests.cs* | הקובץ מוער במלואו — אין בו קלאס פעיל. | — |
| *UIInvite.cs* | הקובץ מוער במלואו — אין בו קלאס פעיל. | — |

## SampleSceneScripts

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| LightningSystem | מפעיל אפקט ברק וקוליידר הורג לזמן קצוב, ואז משמיד את עצמו. | כן |
| PositionIndicator | מעדכן סליידרים המציגים את התקדמות כל שחקן לעבר קו הסיום. | כן (MonoBehaviourPun) |

## SkinsScripts

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| SkinBuy | רכישת סקין דרך CloudScript, עדכון מצב נעילה ואפקט קונפטי. | כן |
| SkinManager | טוען מחירים וסקין נבחר מ-PlayFab ומסנכרן את התצוגה ברשת. | כן (MonoBehaviourPunCallbacks) |
| SkinSelect | כפתור בחירת סקין הבודק בעלות ומעדכן את הבחירה ב-PlayFab. | כן (MonoBehaviourPunCallbacks) |
| SkinSpawn | יוצר את הסקין הנבחר ומצמיד אותו לשחקן אצל כל הלקוחות. | כן (MonoBehaviourPunCallbacks) |

## Waiting Room Scene Scripts

| שם קלאס | אחריות | יורש מ-MonoBehaviour |
|---|---|---|
| CustomActorNumberManager | מנהל מאגר מזהי שחקן פנויים — רוב הלוגיקה מוערת. | כן |
| MapVotingManager | מנהל הצבעה מתוזמנת על מפה וטוען את הסצנה שנבחרה. | כן (MonoBehaviourPunCallbacks) |
| NPCSpawn | משלים עמדות ריקות בבוטים ומקצה להם שמות אקראיים מרשימה. | כן (MonoBehaviourPunCallbacks) |
