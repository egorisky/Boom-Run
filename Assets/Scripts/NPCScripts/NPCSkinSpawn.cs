using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NPCSkinSpawn : MonoBehaviour
{  
    public GameObject[] skins; // Assign your skin GameObjects to these slots in the Inspector
    private int randomSkinIndex;

    private void Awake() 
    {
        randomSkinIndex = Random.Range(0, skins.Length);
        ShowSkin(randomSkinIndex);
    }

    public void ShowSkin(int selectedSkinIndex)
    {        
        Instantiate(skins[selectedSkinIndex], this.gameObject.transform);
        StartCoroutine(InitializeComponents());
    }



    private IEnumerator InitializeComponents()
    {
        yield return null;

        GetComponent<NPCMovementManager>().Find3D_Object();
    }
}
