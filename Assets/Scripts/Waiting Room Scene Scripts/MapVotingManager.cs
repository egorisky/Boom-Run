using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class MapVotingManager : MonoBehaviourPunCallbacks
{
    public Button map1Button;
    public Button map2Button;
    public TMP_Text timerText, map1VotesText, map2VotesText;
    public int voteTime = 15;

    public int map1Votes = 0;
    public int map2Votes = 0;

    [SerializeField] private string map1Scene = "SampleScene";
    [SerializeField] private string map2Scene = "SampleScene";

    // The vote start lives in a room property rather than in a buffered RPC. Buffered RPCs stay
    // on the server for the lifetime of the room and get replayed - which used to make a second
    // visit to the waiting room end the vote instantly.
    private const string VoteStartKey = "voteStart";

    private double startTime;
    private double sceneEnterTime;
    private bool startTimeKnown;
    private bool votingEnded;
    private bool endRequested;
    private bool hasVoted;
    private int previousVote;

    private int displayedSeconds = -1;
    private string[] secondLabels;
    private string cachedMap1VotesLabel, cachedMap2VotesLabel;

    private void Start()
    {
        sceneEnterTime = PhotonNetwork.Time;

        // The two buttons already call VoteForMap(1) / VoteForMap(2) through their inspector
        // OnClick entries. Adding listeners here as well fired every vote twice.

        BuildSecondLabels();
        RefreshVoteLabels();
        SetTimerLabel(voteTime);

        if (PhotonNetwork.IsMasterClient && PhotonNetwork.InRoom)
        {
            PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { VoteStartKey, PhotonNetwork.Time } });
        }

        ReadStartTime();
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged != null && propertiesThatChanged.ContainsKey(VoteStartKey))
        {
            ReadStartTime();
        }
    }

    private void ReadStartTime()
    {
        if (!PhotonNetwork.InRoom)
        {
            // Offline / solo fallback so the countdown still runs.
            startTime = PhotonNetwork.Time;
            startTimeKnown = true;
            return;
        }

        if (!PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(VoteStartKey, out object stored) || !(stored is double stamp))
        {
            return;
        }

        // The room outlives a single waiting-room visit, so the property can still hold the stamp
        // from the previous round. Anything that had already expired when we walked in is stale.
        if (stamp + voteTime <= sceneEnterTime)
        {
            return;
        }

        startTime = stamp;
        startTimeKnown = true;
    }

    private void Update()
    {
        if (votingEnded) return;

        // A client that joined before the master published the start time just holds the full
        // countdown on screen; only the master ever ends the vote, so nothing can start early.
        if (!startTimeKnown) return;

        double timeLeft = voteTime - (PhotonNetwork.Time - startTime);

        if (timeLeft > 0d)
        {
            SetTimerLabel(Mathf.CeilToInt((float)timeLeft));
            return;
        }

        SetTimerLabel(0);

        if (endRequested) return;

        if (!PhotonNetwork.InRoom)
        {
            // Degraded case (no room). Nobody is going to drive us, so drive ourselves rather
            // than stranding the player in the waiting room.
            endRequested = true;
            EndVoting();
        }
        else if (PhotonNetwork.IsMasterClient)
        {
            endRequested = true;
            photonView.RPC(nameof(EndVoting), RpcTarget.All);
        }
    }

    public void VoteForMap(int mapNumber)
    {
        if (votingEnded) return;
        if (hasVoted && previousVote == mapNumber) return;

        int removedMap = hasVoted ? previousVote : 0;

        previousVote = mapNumber;
        hasVoted = true;

        // One RPC carries both halves of the change, so the tally is never briefly wrong and the
        // remove/add pair can never be split across two frames.
        photonView.RPC(nameof(ApplyVote), RpcTarget.All, removedMap, mapNumber);
    }

    [PunRPC]
    private void ApplyVote(int removedMap, int addedMap)
    {
        if (removedMap == 1) map1Votes--;
        else if (removedMap == 2) map2Votes--;

        if (addedMap == 1) map1Votes++;
        else if (addedMap == 2) map2Votes++;

        RefreshVoteLabels();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        // Late joiners get the current tally directly instead of replaying a buffer of votes.
        photonView.RPC(nameof(SyncVotes), newPlayer, map1Votes, map2Votes);
    }

    [PunRPC]
    private void SyncVotes(int currentMap1Votes, int currentMap2Votes)
    {
        map1Votes = currentMap1Votes;
        map2Votes = currentMap2Votes;
        RefreshVoteLabels();
    }

    [PunRPC]
    private void EndVoting()
    {
        if (votingEnded) return;

        votingEnded = true;
        endRequested = true;

        SetTimerLabel(0);
        map1Button.interactable = false;
        map2Button.interactable = false;

        // Only the master loads. AutomaticallySyncScene brings everybody else along; when every
        // client called LoadLevel itself the clients ran a second, redundant load on top of the
        // synced one, which is what the hitch on leaving the waiting room came from.
        if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient) return;

        PhotonNetwork.LoadLevel(SelectedScene());
    }

    private string SelectedScene()
    {
        int winner;

        if (map1Votes > map2Votes) winner = 1;
        else if (map2Votes > map1Votes) winner = 2;
        else winner = Random.Range(1, 3);

        string scene = winner == 1 ? map1Scene : map2Scene;

        return string.IsNullOrEmpty(scene) ? "SampleScene" : scene;
    }

    private void BuildSecondLabels()
    {
        int max = Mathf.Max(voteTime, 0);
        secondLabels = new string[max + 1];

        for (int i = 0; i <= max; i++)
        {
            secondLabels[i] = i.ToString();
        }
    }

    private void SetTimerLabel(int seconds)
    {
        // Writing to a TMP_Text rebuilds its mesh. Doing that every frame for a countdown that
        // only changes once a second was pure waste, plus a string allocation per frame.
        if (seconds == displayedSeconds) return;

        displayedSeconds = seconds;

        timerText.text = secondLabels != null && seconds >= 0 && seconds < secondLabels.Length
            ? secondLabels[seconds]
            : seconds.ToString();
    }

    private void RefreshVoteLabels()
    {
        string map1Label = map1Votes.ToString();
        if (map1Label != cachedMap1VotesLabel)
        {
            cachedMap1VotesLabel = map1Label;
            map1VotesText.text = map1Label;
        }

        string map2Label = map2Votes.ToString();
        if (map2Label != cachedMap2VotesLabel)
        {
            cachedMap2VotesLabel = map2Label;
            map2VotesText.text = map2Label;
        }
    }
}
