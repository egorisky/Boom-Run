using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using System.Collections;

public class CameraFollowPlayers : MonoBehaviourPunCallbacks
{
    private float initialCameraZPosition = -3.38f;
    private float cameraZOffset = 1.0f;
    private Dictionary<int, float> playerZOffsets = new Dictionary<int, float>();

    private float smoothSpeed = 5.0f; // Adjust the speed of camera movement here.

    private bool isCameraMoving = false;
    private Vector3 targetCameraPosition;

    private void Awake()
    {
        // Initialize the player Z offsets
        playerZOffsets.Clear();
        playerZOffsets.Add(PhotonNetwork.LocalPlayer.ActorNumber, 0f);
    }

    private void Start()
    {
        // Set the initial camera position
        SetCameraPosition();
    }

    public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer)
    {
        // Calculate the new camera Z position based on the number of players
        playerZOffsets[newPlayer.ActorNumber] = playerZOffsets.Count * cameraZOffset;

        // Update the camera position
        SetCameraPosition();
    }

    public override void OnPlayerLeftRoom(Photon.Realtime.Player otherPlayer)
    {
        // Remove the player's Z offset when they leave
        playerZOffsets.Remove(otherPlayer.ActorNumber);

        // Update the camera position
        SetCameraPosition();
    }

    private void SetCameraPosition()
    {
        // Calculate the new camera Z position based on the maximum player Z offset
        float maxZOffset = 0f;
        foreach (float zOffset in playerZOffsets.Values)
        {
            if (zOffset > maxZOffset)
            {
                maxZOffset = zOffset;
            }
        }

        // Set the target camera position
        targetCameraPosition = transform.position;
        targetCameraPosition.z = initialCameraZPosition - maxZOffset;

        // Smoothly move the camera
        StartCoroutine(MoveCamera());
    }

    private IEnumerator MoveCamera()
    {
        if (!isCameraMoving)
        {
            isCameraMoving = true;
            Vector3 initialPosition = transform.position;

            float startTime = Time.time;
            float journeyLength = Vector3.Distance(initialPosition, targetCameraPosition);

            while (Time.time - startTime < (journeyLength / smoothSpeed))
            {
                float distanceCovered = (Time.time - startTime) * smoothSpeed;
                float fractionOfJourney = distanceCovered / journeyLength;
                transform.position = Vector3.Lerp(initialPosition, targetCameraPosition, fractionOfJourney);
                yield return null;
            }

            transform.position = targetCameraPosition;
            isCameraMoving = false;
        }
    }
}
