using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class KickingSpinnerManager : MonoBehaviour
{
    public Transform customPivot;
    public GameObject wing;
    public float rotateSpeed;

    void Update()
    {
        transform.RotateAround(customPivot.position, Vector3.up, rotateSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Check if the collided object is a player (you can adjust the tag or layer accordingly)
        if (other.CompareTag("Player"))
        {
            // Calculate the direction vector from the spinner to the player
            Vector3 direction = other.transform.position - wing.transform.position;

            // Apply a force to knock the player away (you can adjust the force as needed)
            other.GetComponent<Rigidbody>().AddForce(direction.normalized * 13.5f, ForceMode.Impulse);
        }
    }
}
