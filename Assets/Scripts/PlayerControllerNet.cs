using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using System.Collections;

public class PlayerControllerNet : MonoBehaviourPunCallbacks
{
    private Vector3 startingPosition;
    private float startingTime;

    // Set the duration of the timer in seconds
    public float timerDuration = 3f;
    private bool timerStarted = false;

    private void Start()
    {
        if (photonView.IsMine)
        {
            // Get the starting position and time for this player
            startingPosition = GetStartingPosition();
            startingTime = ((float)PhotonNetwork.Time);

            // Call the RPC to synchronize the starting position of all players
            photonView.RPC("SetStartingPosition", RpcTarget.AllBuffered, startingPosition, startingTime);
        }
    }

    private Vector3 GetStartingPosition()
    {
        // TODO: Calculate the starting position of the player using a formula or algorithm
        // In this example, we just return the current position of the player
        return transform.position;
    }

    [PunRPC]
    private void SetStartingPosition(Vector3 position, float time)
    {
        // Calculate the delay between the current time and the starting time
        float delay = (float)(PhotonNetwork.Time - time);

        // Set the position of the player to the starting position adjusted by the delay
        transform.position = position + (delay * transform.forward);

        // Start the timer after the starting position has been set
        StartCoroutine(StartTimer());
    }

    private IEnumerator StartTimer()
    {
        // Wait for the duration of the timer
        yield return new WaitForSeconds(timerDuration);
        Debug.Log("Start!");

        // Set the timerStarted flag to true to indicate that the timer has ended
        timerStarted = true;
    }
}
