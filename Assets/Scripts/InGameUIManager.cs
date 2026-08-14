using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class InGameUIManager : MonoBehaviour
{
    public TMP_Text countDownTimer_Text;
    public WorldManager _WorldManager;
    public GameObject player;

    public float movementSpeed = 2f; // Adjust the movement speed as needed

    public float targetX;

    private void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player");
    }

    private void Update()
    {
        if (WorldManager.startCompetition) countDownTimer_Text.text = null;

        // if (SwipeManager.swipeUp)
        //     localJumpButton();
        // if (SwipeManager.swipeDown)
        //     localSlideButton();
        // if (SwipeManager.swipeLeft)
        //     localLeftButton();
        // if (SwipeManager.swipeRight)
        //     localRightButton();
    }

    // public void localJumpButton()
    // {
    //     player.GetComponent<ThirdPersonCharacterMove>().Jump();
    // }

    public void localSlideButton()
    {
        player.GetComponent<ThirdPersonCharacterMove>().Slide();
    }

    public void localLeftButton()
    {
        StartCoroutine(MovePlayerSideways(-1));
    }

    public void localRightButton()
    {
        StartCoroutine(MovePlayerSideways(1));
    }

    private IEnumerator MovePlayerSideways(int direction)
    {
        targetX = player.transform.position.x + (direction * 2f);
        while (Mathf.Abs(player.transform.position.x - targetX) > 0.05f)
        {
            float newX = Mathf.MoveTowards(player.transform.position.x, targetX, movementSpeed * Time.deltaTime);
            player.transform.position = new Vector3(newX, player.transform.position.y, player.transform.position.z);
            yield return null;
        }
    }
}
