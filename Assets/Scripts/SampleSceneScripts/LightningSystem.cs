using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LightningSystem : MonoBehaviour
{
    public ParticleSystem lightning;
    public GameObject killCollider;
    void Start()
    {
        StartCoroutine(LightningColliderActivate());
    }
    public IEnumerator LightningColliderActivate()
    {
        yield return new WaitForSeconds (1);
        lightning.GetComponent<ParticleSystem>().Play();

        yield return new WaitForSeconds (0.2f);
        killCollider.SetActive(true);
        
        yield return new WaitForSeconds (1f);
        Destroy(this.gameObject);
    }

}
