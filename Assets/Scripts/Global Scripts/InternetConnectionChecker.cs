using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;

public class InternetConnectionChecker : MonoBehaviour
{
    [Tooltip("Seconds between reachability checks.")]
    [SerializeField] private float checkInterval = 1f;

    private float nextCheckTime;
    private bool handled;

    private void Update()
    {
        // Reachability cannot change between frames in any way a player would notice, and the
        // old per-frame version also fired LeaveRoom + LoadScene once per frame while offline.
        if (handled || Time.unscaledTime < nextCheckTime) return;

        nextCheckTime = Time.unscaledTime + checkInterval;

        if (Application.internetReachability != NetworkReachability.NotReachable) return;

        handled = true;
        Debug.Log("Error. Check internet connection!");

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }

        SceneManager.LoadScene("Loading");
    }
}
