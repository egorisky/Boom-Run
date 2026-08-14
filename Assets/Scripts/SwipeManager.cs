using UnityEngine;

public class SwipeManager : MonoBehaviour
{
    // public static bool tap, swipeLeft, swipeRight, swipeUp, swipeDown;

    private bool isDragging = false;
    private Vector2 startTouch, swipeDelta;
    private float swipeThreshold;

    private bool isJumping = false;
    private float swipeDurationThreshold = 0.5f; // Adjust this value to set the minimum swipe duration
    private SoundEffects soundEffects;

    // private void Start()
    // {
    //     soundEffects = FindObjectOfType<SoundEffects>();
    //     swipeThreshold = Screen.width * 0.1f; // Adjust the swipe threshold based on screen size
    // }

    // private void Update()
    // {
    //     tap = swipeDown = swipeUp = swipeLeft = swipeRight = false;

    //     // Standalone Inputs
    //     if (Input.GetMouseButtonDown(0))
    //     {
    //         tap = true;
    //         isDragging = true;
    //         startTouch = Input.mousePosition;
    //     }
    //     else if (Input.GetMouseButtonUp(0))
    //     {
    //         isDragging = false;
    //         Reset();
    //     }

    //     // Mobile Input
    //     if (Input.touches.Length > 0)
    //     {
    //         if (Input.touches[0].phase == TouchPhase.Began)
    //         {
    //             tap = true;
    //             isDragging = true;
    //             startTouch = Input.touches[0].position;
    //         }
    //         else if (Input.touches[0].phase == TouchPhase.Ended || Input.touches[0].phase == TouchPhase.Canceled)
    //         {
    //             isDragging = false;
    //             Reset();
    //         }
    //     }

    //     // Calculate the distance
    //     swipeDelta = Vector2.zero;
    //     if (isDragging)
    //     {
    //         if (Input.touches.Length > 0)
    //             swipeDelta = Input.touches[0].position - startTouch;
    //         else if (Input.GetMouseButton(0))
    //             swipeDelta = (Vector2)Input.mousePosition - startTouch;
    //     }

    //     // Check for swipe
    //     if (swipeDelta.magnitude > swipeThreshold && !isJumping)
    //     {
    //         float duration = Time.time - Time.deltaTime;
    //         if (Mathf.Abs(swipeDelta.x) > Mathf.Abs(swipeDelta.y))
    //         {
    //             soundEffects.PlaySwipeSound();
    //             // Left or Right
    //             if (swipeDelta.x < 0 && transform.position.x > -4f)
    //             {
    //                 swipeLeft = true;
    //             }
    //             else if (swipeDelta.x > 0 && transform.position.x < 4f)
    //             {
    //                 swipeRight = true;
    //             }
    //         }
    //         // else
    //         // {
    //         //     // Up or Down
    //         //     if (swipeDelta.y < 0)
    //         //         swipeDown = true;
    //         //         swipeUp = true;
    //         // }

    //         Reset();
    //     }
    // }

    // private void Reset()
    // {
    //     startTouch = swipeDelta = Vector2.zero;
    //     isDragging = false;
    // }

    // // Call this method when the player jumps to set the jumping state
    // public void SetJumpingState(bool jumping)
    // {
    //     isJumping = jumping;
    // }
}
