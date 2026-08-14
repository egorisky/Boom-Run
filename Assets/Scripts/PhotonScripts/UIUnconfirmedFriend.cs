using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIUnconfirmedFriend : MonoBehaviour
{
    [SerializeField] private TMP_Text friendNameText;
    [SerializeField] private Button cancelButton;

    private string friendId;
    private UIUnconfirmedFriendsManager manager;

    // הגדרת פרטי החבר
    public void SetFriendInfo(string id, string name)
    {
        friendId = id;
        friendNameText.text = name;
    }

    // חיבור הסקריפט של המנהל כדי שנוכל לקרוא לו לבטל את הבקשה
    private void Start()
    {
        manager = FindObjectOfType<UIUnconfirmedFriendsManager>();

        cancelButton.onClick.AddListener(CancelFriendRequest);
    }

    // פונקציית ביטול בקשת החברות
    private void CancelFriendRequest()
    {
        manager.CancelFriendRequest(friendId);
        Destroy(gameObject); // השמדת ה-Prefab מה-UI
    }
}
