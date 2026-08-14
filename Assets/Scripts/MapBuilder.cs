using UnityEngine;
using System.Collections.Generic;

public class MapBuilder : MonoBehaviour
{
    public GameObject[] mapParts; // Array of map part prefabs

    private List<GameObject> instantiatedParts = new List<GameObject>();

    void Start()
    {
        BuildMap();
    }

    void BuildMap()
    {
        ShuffleMapParts(); // Randomize the order of map parts

        float zPosition = 0f;

        foreach (GameObject mapPartPrefab in mapParts)
        {
            GameObject mapPart = Instantiate(mapPartPrefab, new Vector3(0f, 0f, zPosition), Quaternion.identity);
            instantiatedParts.Add(mapPart);

            zPosition += 300f; // Increase the Z position for the next prefab
        }
    }

    void ShuffleMapParts()
    {
        // Fisher-Yates shuffle algorithm
        int n = mapParts.Length;
        while (n > 1)
        {
            n--;
            int k = Random.Range(0, n + 1);
            GameObject value = mapParts[k];
            mapParts[k] = mapParts[n];
            mapParts[n] = value;
        }
    }
}
