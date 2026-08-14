using UnityEngine;
using System;
using Photon.Chat;
using Photon.Pun;
using ExitGames.Client.Photon;
using System.Collections.Generic;
using PlayFab.ClientModels;

    public class PhotonChatController : MonoBehaviour, IChatClientListener
    {
        [SerializeField] private string nickName;
        private ChatClient chatClient;

        public static Action<string, string> OnRoomInvite = delegate { };
        public static Action<string, string> OnRoomInviteDecline = delegate { };

        public static Action<ChatClient> OnChatConnected = delegate { };
        public static Action<PhotonStatus> OnStatusUpdated = delegate { };

        public static Action<string, string> OnFriendInviteReceived = delegate { };

        #region Unity Methods

        private void Awake()
        {
            nickName = PlayerPrefs.GetString("UserName");
            UIFriend.OnInviteFriend += HandleFriendInvite;
            UIAddFriend.OnAddFriend += HandleFriendSearch;
        }

        private void OnDestroy()
        {
            UIFriend.OnInviteFriend -= HandleFriendInvite;
            UIAddFriend.OnAddFriend -= HandleFriendSearch;
        }
    
        private void Start()
        {
            chatClient = new ChatClient(this);
            ConnectoToPhotonChat();
        }

        private void Update()
        {
            chatClient.Service();
        }

        #endregion

        #region  Private Methods

        private void ConnectoToPhotonChat()
        {
            Debug.Log("Connecting to Photon Chat");
            chatClient.AuthValues = new AuthenticationValues(nickName);
            chatClient.Connect(PhotonNetwork.PhotonServerSettings.AppSettings.AppIdChat, PhotonNetwork.AppVersion, new AuthenticationValues(nickName));
        }

        #endregion

        #region  Public Methods

        public void HandleFriendInvite(string recipient)
        {
            if (!PhotonNetwork.InRoom) return;
            chatClient.SendPrivateMessage(recipient, "INVITE:" + PhotonNetwork.CurrentRoom.Name);
        }

        private void HandleFriendSearch(string friendName)
        {
            if (!PhotonNetwork.InRoom) return;
            // Send a message to the player being searched
            string message = $"SEARCH:{PhotonNetwork.NickName} is searching for you.";
            chatClient.SendPrivateMessage(friendName, message);
        }

        #endregion

        #region Photon Chat Callbacks

        public void DebugReturn(DebugLevel level, string message)
        {
            Debug.Log($"Photon Chat DebugReturn: {message}");
        }

        public void OnDisconnected()
        {
            Debug.Log("You have disconnected from the Photon Chat");
            chatClient.SetOnlineStatus(ChatUserStatus.Offline);
        }

        public void OnConnected()
        {
            Debug.Log("You have connected to the Photon Chat");
            OnChatConnected?.Invoke(chatClient);
            chatClient.SetOnlineStatus(ChatUserStatus.Online);
        }

        public void OnChatStateChange(ChatState state)
        {
            Debug.Log($"Photon Chat OnChatStateChange: {state.ToString()}");
        }

        public void OnGetMessages(string channelName, string[] senders, object[] messages)
        {
            Debug.Log($"Photon Chat OnGetMessages {channelName}");
            for (int i = 0; i < senders.Length; i++)
            {
                Debug.Log($"{senders[i]} messaged: {messages[i]}");
            }
        }

        public void OnPrivateMessage(string sender, object message, string channelName)
        {
            if (!string.IsNullOrEmpty(message.ToString()))
            {
                // Channel Name format [Sender : Recipient]
                string[] splitNames = channelName.Split(new char[] { ':' });
                string senderName = splitNames[0];

                if (!sender.Equals(senderName, StringComparison.OrdinalIgnoreCase))
                {
                    string messageContent = message.ToString();

                    if (messageContent.StartsWith("INVITE:"))
                    {
                        string roomName = messageContent.Substring("INVITE:".Length);
                        Debug.Log($"{sender} invited you to join room {roomName}");
                        OnRoomInvite?.Invoke(sender, roomName);
                    }
                    
                    if (message.ToString().StartsWith("DECLINE:"))
                    {
                        string declineMessage = message.ToString().Substring("DECLINE:".Length);
                        Debug.Log($"invite declined message from {sender}: {declineMessage}");
                        OnRoomInviteDecline?.Invoke(sender, declineMessage);

                        // UIFriend friend = FindObjectOfType<UIFriend>();
                        // if (friend.invitationStatus.ContainsKey(sender) && friend.invitationStatus[sender])
                        // {
                        //     friend.invitationStatus[sender] = false; // Allow invite again
                        // }
                    }

                    if (message.ToString().StartsWith("SEARCH:"))
                    {
                        string searchMessage = message.ToString().Substring("SEARCH:".Length);
                        Debug.Log($"Received search message from {sender}: {searchMessage}");
                        OnFriendInviteReceived?.Invoke(sender, searchMessage);
                    }
                }
            }
        }
        // Method to reset invite status for the sender when declined
        private void ResetInviteForSender(string sender)
        {
            UIFriend[] friends = FindObjectsOfType<UIFriend>(); 
            foreach (UIFriend friendUI in friends)
            {
                if (friendUI.friendName == sender && friendUI.invitationStatus.ContainsKey(sender))
                {
                    friendUI.ResetInviteStatus(sender); // Reset invite status
                }
            }
        }

        public void OnSubscribed(string[] channels, bool[] results)
        {
            Debug.Log($"Photon Chat OnSubscribed");
            for (int i = 0; i < channels.Length; i++)
            {
                Debug.Log($"{channels[i]}");
            }
        }

        public void OnUnsubscribed(string[] channels)
        {
            Debug.Log($"Photon Chat OnUnsubscribed");
            for (int i = 0; i < channels.Length; i++)
            {
                Debug.Log($"{channels[i]}");
            }
        }

        public void OnStatusUpdate(string user, int status, bool gotMessage, object message)
        {
            Debug.Log($"Photon Chat OnStatusUpdate: {user} changed to {status}: {message}");
            PhotonStatus newStatus = new PhotonStatus(user, status, (string)message);
            Debug.Log($"Status Update for {user} and its now {status}.");
            OnStatusUpdated?.Invoke(newStatus);
        }

        public void OnUserSubscribed(string channel, string user)
        {
            Debug.Log($"Photon Chat OnUserSubscribed: {channel} {user}");
        }

        public void OnUserUnsubscribed(string channel, string user)
        {
            Debug.Log($"Photon Chat OnUserUnsubscribed: {channel} {user}");
        }

        #endregion
    }
