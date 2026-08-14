using System.Collections.Generic;
using Photon.Realtime;
using UnityEngine;
using System.Linq;
using System;
using TMPro;


    public class UIDisplayFriends : MonoBehaviour
    {
        [SerializeField] private Transform friendContainer;
        [SerializeField] private UIFriend uiFriendPrefab;

        private void Awake()
        {
            PhotonFriendController.OnDisplayFriends += HandleDisplayFriends;
            PhotonChatFriendController.OnDisplayFriends += HandleDisplayChatFriends;

        }

        private void OnDestroy()
        {
            PhotonFriendController.OnDisplayFriends -= HandleDisplayFriends;
            PhotonChatFriendController.OnDisplayFriends -= HandleDisplayChatFriends;
        }


        private void HandleDisplayFriends(List<FriendInfo> friends)
        {
            Debug.Log("UI remove prior friends displayed");
            foreach (Transform child in friendContainer)
            {
                Destroy(child.gameObject);
            }

            Debug.Log($"UI instantiate friends display {friends.Count}");

            var sortedFriends = friends.OrderByDescending(o => o.IsOnline ? 1 : 0).ThenBy(u => u.UserId);

            foreach (FriendInfo friend in sortedFriends)
            {
                UIFriend uifriend = Instantiate(uiFriendPrefab, friendContainer);
                uifriend.Initialize(friend);
            }
        }
        private void HandleDisplayChatFriends(List<string> friends)
        {
            Debug.Log("UI remove prior friends displayed");
            foreach (Transform child in friendContainer)
            {
                Destroy(child.gameObject);
            }

            Debug.Log($"UI instantiate friends display {friends.Count}");

            foreach (string friend in friends)
            {
                UIFriend uifriend = Instantiate(uiFriendPrefab, friendContainer);
                uifriend.Initialize(friend);
            }
        }
    }
