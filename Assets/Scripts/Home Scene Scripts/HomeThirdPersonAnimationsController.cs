using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HomeThirdPersonAnimationsController : MonoBehaviour
{
    private Animator animator;  // Reference to the Animator
    public string layerName = "hello";  // Name of the layer (in case you want to make it flexible)
    private float targetWeight = 0f;  // The target weight for the layer (0 means no influence)
    private float currentWeight = 1f;  // The current weight (initially set to 1)
    private float transitionDuration = 0.1f;  // Duration of the transition (in seconds)
    private float timer = 0f;  // Timer to track the passage of time

    // Start is called before the first frame update
    void Awake()
    {
        animator = GetComponent<Animator>();

        // Start the weight transition after a delay of 1 second
        StartCoroutine(StartAnimationWithDelay());
    }
    // Coroutine to start animation with a delay
    IEnumerator StartAnimationWithDelay()
    {
        // Wait for 1 second before starting the animation
        yield return new WaitForSeconds(1f);

        // Set the initial weight of the layer to 1 smoothly
        float startWeight = 0f; // Starting weight is 0
        float targetWeight = 1f; // Target weight is 1
        float duration = 0.1f; // The duration of the transition (in seconds)
        
        float elapsedTime = 0f;

        // Gradually increase the weight from 0 to 1
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float weight = Mathf.Lerp(startWeight, targetWeight, elapsedTime / duration);
            animator.SetLayerWeight(animator.GetLayerIndex(layerName), weight);
            yield return null;
        }

        // Ensure the final weight is exactly 1
        animator.SetLayerWeight(animator.GetLayerIndex(layerName), targetWeight);

        // After that, start the transition of weight reduction
        StartCoroutine(TransitionLayerWeight());
    }

    // Coroutine to transition the layer weight smoothly
    IEnumerator TransitionLayerWeight()
    {
        // Wait for 3 seconds before starting the weight reduction
        yield return new WaitForSeconds(1.25f);

        // Gradually reduce the weight from 1 to 0
        while (timer < transitionDuration)
        {
            timer += Time.deltaTime;
            currentWeight = Mathf.Lerp(1f, targetWeight, timer / transitionDuration);
            animator.SetLayerWeight(animator.GetLayerIndex(layerName), currentWeight);
            yield return null;
        }

        // Ensure that the final weight is exactly 0
        animator.SetLayerWeight(animator.GetLayerIndex(layerName), targetWeight);
    }
}
