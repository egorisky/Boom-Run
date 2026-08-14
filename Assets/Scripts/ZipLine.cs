using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ZipLine : MonoBehaviour
{

    [SerializeField] private ZipLine targetZip;
    public float zipSpeed;
    [SerializeField] private float zipScale = 0.2f;

    [SerializeField] private float arrivalThreshold = 0.4f;
    [SerializeField] private LineRenderer cable;

    public Transform zipTransform;

    public static bool zipping = false;
    private GameObject localZip;
    public GameObject zipLineTowRope;


    private void Awake()
    {
        if (cable != null)
        {
            cable.SetPosition(0, zipTransform.position);
            cable.SetPosition(1, targetZip.zipTransform.position);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && targetZip != null)
        {
            // Check if the colliding object is the player
            StartZipLine(other.gameObject);
        }
    }

    private void Update()
    {
        if (!zipping || localZip == null || targetZip == null) return;

        localZip.GetComponent<Rigidbody>().AddForce((targetZip.zipTransform.position - zipTransform.position).normalized * zipSpeed * Time.deltaTime, ForceMode.Acceleration);

        if (zipLineTowRope == null) return;
        zipLineTowRope.transform.position = new Vector3(localZip.transform.position.x, localZip.transform.position.y - 1.8f, localZip.transform.position.z);

        if (Vector3.Distance(localZip.transform.position, targetZip.zipTransform.position) <= arrivalThreshold)
        {
            ResetZipLine();
        }
    }

    public void StartZipLine(GameObject player)
    {
        if (zipping) return;

        localZip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        localZip.transform.position = zipTransform.position;
        localZip.transform.localScale = new Vector3(zipScale, zipScale, zipScale);
        localZip.AddComponent<Rigidbody>().useGravity = false;
        localZip.GetComponent<Collider>().isTrigger = true;

        player.GetComponent<Rigidbody>().useGravity = false;
        player.GetComponent<Rigidbody>().isKinematic = true;
        player.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        //
        //
        player.transform.parent = localZip.transform;
        player.transform.position = new Vector3(0f, player.transform.position.y + 0.2f, player.transform.position.z + 0.5f);
        zipping = true;
    }

    private void ResetZipLine()
    {
        if (!zipping) return;

        GameObject player = localZip.transform.GetChild(0).gameObject;
        player.GetComponent<Rigidbody>().useGravity = true;
        player.GetComponent<Rigidbody>().isKinematic = false;    
        player.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        player.transform.parent = null;
        Destroy(localZip);
        localZip = null;
        zipping = false;
    }
}
