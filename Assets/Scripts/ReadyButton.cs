using UnityEngine;
using Photon.Pun;
using TMPro;
using UnityEngine.UI;
using Photon.Realtime;

public class ReadyButton : MonoBehaviourPunCallbacks
{
    public bool imReady = false;
    
    [Header("UI Elements")]
    public GameObject ReadyObject, NotReadyObject;
    public GameObject ReadyImg, NotReadyImg;
    public TextMeshProUGUI readiness_Text;

    // משתנה עזר כדי להימנע מקריאה ל-SetActive בכל פריים
    private bool wasShopMenuOpen = false;

    private void Start()
    {      
        if (ReadyImg == null || NotReadyImg == null) return;
        
        if (photonView.IsMine)
        {
            ReadyImg.SetActive(false);
            NotReadyImg.SetActive(true); 
        } 
        
        readiness_Text.text = "Not Ready";
        imReady = false;
    }

    private void Update()
    {
        if (!photonView.IsMine) return;

        // אופטימיזציה: נבדוק אם הסטטוס של החנות השתנה מאז הפריים האחרון
        if (NetUI.shopMenuIsActive != wasShopMenuOpen)
        {
            wasShopMenuOpen = NetUI.shopMenuIsActive;
            
            if (wasShopMenuOpen)
            {
                ReadyObject.SetActive(false); 
                NotReadyObject.SetActive(false);
            }
            else
            {
                // כשסוגרים את החנות, מחזירים את התצוגה לפי הסטטוס הנוכחי.
                // גם מספר השחקנים נבדק: כשמשחקים לבד אין למי להיות מוכן,
                // ובלי הבדיקה הזאת הכפתור "Not Ready" נדלק מעצמו ביציאה
                // מהחנות, כי imReady הוא false וההיפוך שלו true.
                bool othersInRoom = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.PlayerCount > 1;

                ReadyObject.SetActive(othersInRoom && imReady);
                NotReadyObject.SetActive(othersInRoom && !imReady);
            }
        }
    }

    // פונקציה שמופעלת מלחיצה על הכפתור
    public void ImReady()
    {
        if (!photonView.IsMine) return;

        // חישוב הסטטוס החדש ושליחה לכולם (כולל עצמנו)
        bool newState = !imReady;
        photonView.RPC(nameof(SyncReadyState), RpcTarget.All, newState);
    }

    [PunRPC]
    public void SyncReadyState(bool isReady)
    {
        imReady = isReady;

        // עדכון התצוגה לכל השחקנים שרואים את הסטטוס שלנו
        ReadyImg.SetActive(isReady);
        NotReadyImg.SetActive(!isReady);    
        readiness_Text.text = isReady ? "Ready" : "Not Ready";

        // אם אנחנו הבעלים, נעדכן גם את אובייקטי הכפתורים שלנו
        if (photonView.IsMine)
        {
            ReadyObject.SetActive(isReady);
            NotReadyObject.SetActive(!isReady);
        }
    }
    
    // נקרא כאשר שחקן חדש נכנס לחדר
    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        // הבעלים של האובייקט הזה ישלח לשחקן החדש את הסטטוס הנוכחי שלו
        if (photonView.IsMine)
        {
            photonView.RPC(nameof(SyncReadyState), newPlayer, imReady);
        }
    }
}