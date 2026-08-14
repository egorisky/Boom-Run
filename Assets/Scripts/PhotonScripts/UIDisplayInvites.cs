// using System;
// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
// using TMPro;


//     public class UIDisplayInvites : MonoBehaviour
//     {
//         [SerializeField] private Transform[] inviteContainesrs;
//         [SerializeField] private Transform declineInviteContainesr;

//         [SerializeField] private UIInvite uiInvitePrefab;

//         [SerializeField] private GameObject uiDeclineInvitePrefab;

//         public static int invitesCount;

//         private List<UIInvite> invites;

//         public LobbyUI _LobbyUI;

//         private void Awake()
//         {
//             invites = new List<UIInvite>();
//             PhotonChatController.OnRoomInvite += HandleRoomInvite;
//             PhotonChatController.OnRoomInviteDecline += HandleRoomInviteDecline;

//             UIInvite.OnInviteAccept += HandleInviteAccept;
//             UIInvite.OnInviteDecline += HandleInviteDecline;
//         }

//         private void OnDestroy()
//         {
//             PhotonChatController.OnRoomInvite -= HandleRoomInvite;
//             PhotonChatController.OnRoomInviteDecline -= HandleRoomInviteDecline;

//             UIInvite.OnInviteAccept -= HandleInviteAccept;
//             UIInvite.OnInviteDecline -= HandleInviteDecline;
//         }

//         private void Update()
//         {
//             if (_LobbyUI.FriendFrame.activeInHierarchy)
//             {
//                 inviteContainesrs[1].gameObject.SetActive(false);
                
//                 foreach (Transform child in inviteContainesrs[1])
//                 {
//                     Destroy(child.gameObject);
//                 }
//             }
//         }

//         private void HandleRoomInvite(string friend, string room)
//         {
//             Debug.Log($"Room invite for {friend} to room {room}");

//             inviteContainesrs[1].gameObject.SetActive(true);
//             UIInvite uiInvite = Instantiate(uiInvitePrefab, inviteContainesrs[0]);
//             uiInvite.Initialize(friend, room);
//             invites.Add(uiInvite);

//             // Update the invitesCount variable
//             invitesCount = invites.Count;
//         }
//         private void HandleRoomInviteDecline(string friend, string roomDecline)
//         {
//             Debug.Log($"{friend} is {roomDecline}");

//             // Instantiate the prefab
//             GameObject declineInviteObject = Instantiate(uiDeclineInvitePrefab, declineInviteContainesr);

//             // Find the Text component within the instantiated object
//             TMP_Text textComponent = declineInviteObject.GetComponentInChildren<TMP_Text>();

//             if (textComponent != null)
//             {
//                 // Set the text of the Text component
//                 textComponent.text = $"{friend} is {roomDecline}";
//             }
//             else
//             {
//                 Debug.LogWarning("Text component not found in the Decline Invite Prefab.");
//             }        
//         }

//         private void HandleInviteAccept(UIInvite invite)
//         {
//             if (invites.Contains(invite))
//             {
//                 invites.Remove(invite);
//                 Destroy(invite.gameObject);

//                 // Update the invitesCount variable
//                 invitesCount = invites.Count;
//             }
//         }

//         private void HandleInviteDecline(UIInvite invite)
//         {
//             if (invites.Contains(invite))
//             {
//                 invites.Remove(invite);
//                 Destroy(invite.gameObject);

//                 // Update the invitesCount variable
//                 invitesCount = invites.Count;
//             }
//         }
//     }