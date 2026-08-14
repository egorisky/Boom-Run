using System;
using TMPro;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UI;
using Photon.Chat;
using System.Collections;
using System.Collections.Generic;

    public class UIFriend : MonoBehaviour
    {
        [SerializeField] private TMP_Text friendNameText;
        [SerializeField] public string friendName;
        [SerializeField] private bool isOnline;
        [SerializeField] private Image onlineImage;
        [SerializeField] private Color onlineColor;
        [SerializeField] private Color offlineColor;

        public static Action<string> OnRemoveFriend = delegate { };
        public static Action<string> OnInviteFriend = delegate { };
        public static Action<string> OnGetCurrentStatus = delegate { };
        public static Action OnGetRoomStatus = delegate { };

        public Button inviteButton;
        public Image inviteButtonIcon;
        public Sprite inviteIcon, checkIcon;

        public Dictionary<string, bool> invitationStatus = new Dictionary<string, bool>(); // Store invitation status for each friend

        private void Awake()
        {
            PhotonChatController.OnStatusUpdated += HandleStatusUpdated;
            PhotonChatFriendController.OnStatusUpdated += HandleStatusUpdated;
        }
        private void OnDestroy()
        {
            PhotonChatController.OnStatusUpdated -= HandleStatusUpdated;
            PhotonChatFriendController.OnStatusUpdated -= HandleStatusUpdated;
        }

        private void OnEnable()
        {
            if (string.IsNullOrEmpty(friendName)) return;
            OnGetCurrentStatus?.Invoke(friendName);
            OnGetRoomStatus?.Invoke();
        }

        public void Initialize(FriendInfo friend)
        {
            Debug.Log($"{friend.UserId} is online: {friend.IsOnline} ; in room: {friend.IsInRoom} ; room name: {friend.Room}");

            SetupUI();
        }
        public void Initialize(string friendName)
        {
            Debug.Log($"{friendName} is added");
            this.friendName = friendName;

            SetupUI();
            OnGetCurrentStatus?.Invoke(friendName);
            OnGetRoomStatus?.Invoke();
        }

        private void HandleStatusUpdated(PhotonStatus status)
        {
            if (string.Compare(friendName, status.PlayerName) == 0)
            {
                Debug.Log($"Updating status in UI for {status.PlayerName} to status {status.Status}");
                SetStatus(status.Status);
            }
        }

        private void HandleInRoom(bool inRoom)
        {
            Debug.Log($"Updating invite ui to {inRoom}");            
        }

        private void SetupUI()
        {
            friendNameText.SetText(friendName);
        }

        private void SetStatus(int status)
        {
            if (status == ChatUserStatus.Online)
            {
                onlineImage.color = onlineColor;
                isOnline = true;
                OnGetRoomStatus?.Invoke();
            }
            else
            {
                onlineImage.color = offlineColor;
                isOnline = false;
            }
        }

        public void RemoveFriend()
        {
            Debug.Log($"Clicked to remove friend {friendName}");
            OnRemoveFriend?.Invoke(friendName);
        }

        public void InviteFriend()
        {
            Debug.Log($"Clicked to invite friend {friendName}");

            if (invitationStatus.ContainsKey(friendName) && invitationStatus[friendName])
            {
                Debug.Log("Invitation already sent to this friend.");
                return;
            }

            OnInviteFriend?.Invoke(friendName);
            invitationStatus[friendName] = true; // Mark invitation sent

            // Update button UI
            inviteButton.interactable = false;
            inviteButtonIcon.sprite = checkIcon;
            StartCoroutine(inviteButtonUnInteractableTime());
        }

        IEnumerator inviteButtonUnInteractableTime()
        {
            yield return new WaitForSeconds(10f);
            inviteButton.interactable = true;
            inviteButton.GetComponent<Image>().color = new Color(255, 255, 255, 255);
            inviteButtonIcon.sprite = inviteIcon;
        }

        // Call this when the invitation is declined
        public void ResetInviteStatus(string friendName)
        {
            if (invitationStatus.ContainsKey(friendName))
            {
                invitationStatus[friendName] = false; // Allow invite again
            
                // Enable invite button and reset icon
                inviteButton.interactable = true;
                inviteButton.GetComponent<Image>().color = new Color(255, 255, 255, 255);
                inviteButtonIcon.sprite = inviteIcon;
            }
        }
}
