// using System;
// using UnityEngine;
// using TMPro;
// using Photon.Pun;
// using System.Collections;
// using System.Collections.Generic;

// public class UIInvite : MonoBehaviour
// {
//     [SerializeField] private string _friendName;
//     [SerializeField] private string _roomName;
//     [SerializeField] private TMP_Text _friendNameText;

//     public static Action<UIInvite> OnInviteAccept = delegate { };
//     public static Action<string> OnRoomInviteAccept = delegate { };
//     public static Action<string> OnRoomInviteDecline = delegate { };

//     public static Action<UIInvite> OnInviteDecline = delegate { };

//     public TMP_Text debugText;

//     // public Animator inviteNotificationHome_Animation;


//     // private void Awake()
//     // {
//     //     if (inviteNotificationHome_Animation.GetComponent<Animation>())
//     //     {
//     //         inviteNotificationHome_AnimationActivate();
//     //     }
//     // }
//     private Coroutine _removeInvitationCoroutine;

//     public void Initialize(string friendName, string roomName)
//     {
//         _friendName = friendName;
//         _roomName = roomName;

//         _friendNameText.SetText(_friendName);

//         // Start the coroutine to remove the invitation after 10 seconds
//         _removeInvitationCoroutine = StartCoroutine(RemoveInvitationAfterDelay());
//     }

//     private IEnumerator RemoveInvitationAfterDelay()
//     {
//         yield return new WaitForSeconds(10f); // Wait for 10 seconds

//         // If the invitation is still active, remove it
//         if (gameObject.activeInHierarchy)
//         {
//             DeclineInvite();
//             Destroy(gameObject); // Destroy the prefab GameObject
//         }
//     }

//     public void AccecptInvite()
//     {
//         // Stop the coroutine if the invitation is accepted before it times out
//         if (_removeInvitationCoroutine != null)
//         {
//             StopCoroutine(_removeInvitationCoroutine);
//         }

//         OnInviteAccept?.Invoke(this);
//         OnRoomInviteAccept?.Invoke(_roomName); // Pass the room name to the event.
//         PlayerPrefs.SetString("ConnectToMyFriendRoom_new", _roomName);
//         StartCoroutine(DisconnectMyOwnRoom());

//         Destroy(this.gameObject);
//     }

//     // public void inviteNotificationHome_AnimationActivate()
//     // {
//     //     inviteNotificationHome_Animation.Play("socailNotification");
//     // }

//     IEnumerator DisconnectMyOwnRoom()
//     {
//         PhotonNetwork.DestroyAll();
//         PhotonNetwork.LeaveRoom();

//         GameObject friendContainer = GameObject.Find("Friends Container");
//         friendContainer.SetActive(false);

//         while (PhotonNetwork.InRoom)
//             yield return null;
//     }

//     public void DeclineInvite()
//     {
//         if (_removeInvitationCoroutine != null)
//         {
//             StopCoroutine(_removeInvitationCoroutine);
//         }

//         OnInviteDecline?.Invoke(this);
//         OnRoomInviteDecline?.Invoke(_roomName);
//         OnRoomInviteDecline?.Invoke(_friendName);

//         UIFriend[] friends = FindObjectsOfType<UIFriend>(); 
//         foreach (UIFriend friendUI in friends)
//         {
//             if (friendUI.friendName == _friendName)
//             {
//                 debugText.text = $"Resetting invitation for {_friendName}";
//                 friendUI.ResetInviteStatus(_friendName);
//                 break;
//             }
//         }
//     }
// }