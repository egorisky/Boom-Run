using UnityEngine;

public class JumpBooster : MonoBehaviour
{
    public Transform jumpTarget; // The target position where you want the player to jump
    public float rotationSpeed = 45.0f; // Adjust this value for the desired rotation speed
    public GameObject propeller;


    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Check if the colliding object is the player
            PlayerJump(other.gameObject);
        }
    }

    private void PlayerJump(GameObject player)
    {
        // Get the Rigidbody component of the player
        Rigidbody playerRigidbody = player.GetComponent<Rigidbody>();

        // Check if the player has a Rigidbody component
        if (playerRigidbody != null)
        {
            // Call the JumpToPosition function on the player
            player.GetComponent<ThirdPersonCharacterMove>().JumpToPosition(jumpTarget.transform.position);
        }
        else
        {
            Debug.LogError("Player does not have a Rigidbody component!");
        }
    }

    void Update()
    {
        RotateObject();
    }

    void RotateObject()
    {
        // Get the current rotation
        Vector3 currentRotation = propeller.transform.eulerAngles;

        // Calculate the new Y-axis rotation
        float newYRotation = currentRotation.y + rotationSpeed * Time.deltaTime;

        // Apply the new rotation
        propeller.transform.rotation = Quaternion.Euler(currentRotation.x, newYRotation, currentRotation.z);
    }
}
