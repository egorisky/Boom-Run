using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

public class WorldManager : MonoBehaviourPunCallbacks
{
    public static bool startCompetition;

    public Animator anim3, anim2, anim1, animRun;
    private double startTime;
    private const double countdownDuration = 3.0;
    private bool countdownStarted = false;

    private void Awake()
    {
        // startCompetition is static, so it survives every scene load. Without this reset the
        // second race of a session begins with the gate already open - no countdown, and both
        // the players and the NPCs free to move before the lights go out.
        startCompetition = false;
    }

    private void Start()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            startTime = PhotonNetwork.Time + countdownDuration;

            // Not AllBuffered: a buffered RPC lives on the server for the room's whole lifetime
            // and replays, so the second race in the same room received the previous start time,
            // which had already passed, and skipped the countdown entirely.
            photonView.RPC("SetStartTime", RpcTarget.All, startTime);
        }
    }

    public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer)
    {
        // Takes over what the buffer used to do for anyone arriving mid-countdown. Sent even
        // after the countdown has finished, so a mid-race joiner still opens its own gate.
        if (!PhotonNetwork.IsMasterClient || startTime <= 0d) return;

        photonView.RPC("SetStartTime", newPlayer, startTime);
    }

    [PunRPC]
    private void SetStartTime(double networkStartTime)
    {
        startTime = networkStartTime;
        countdownStarted = true;
    }

    private void Update()
    {
        if (!countdownStarted) return;

        double timeLeft = startTime - PhotonNetwork.Time;

        timeLeft = Mathf.Max((float)timeLeft, 0);

        if (timeLeft > 2 && timeLeft <= 3)
        {
            PlayNormalizedAnimation(anim3, "countDownTimer", timeLeft - 2);
        }
        else if (timeLeft > 1 && timeLeft <= 2)
        {
            PlayNormalizedAnimation(anim2, "countDownTimer2And1", timeLeft - 1);
        }
        else if (timeLeft > 0 && timeLeft <= 1)
        {
            PlayNormalizedAnimation(anim1, "countDownTimer1", timeLeft);
        }
        else if (timeLeft <= 0 && !startCompetition)
        {
            animRun.Play("Run");
            startCompetition = true;
            countdownStarted = false;
        }
    }

    private void PlayNormalizedAnimation(Animator animator, string animationName, double localTimeLeft)
    {
        float normalizedTime = (float)(countdownDuration - localTimeLeft) / (float)countdownDuration;
        normalizedTime = Mathf.Clamp01(normalizedTime);
        animator.Play(animationName, -1, normalizedTime);
    }

}