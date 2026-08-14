using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CustomActorNumberManager : MonoBehaviour
{
    public List<int> availableActorNumbers = new List<int>();

    private void Awake()
    {
        // Initialize the available actor numbers. Assuming you have a maximum of 5 players.
        for (int i = 1; i <= 5; i++)
        {
            availableActorNumbers.Add(i);
        }
    }

    
    // public int AssignActorNumber()
    // {
    //     if (availableActorNumbers.Count > 0)
    //     {
    //         int actorNumber = availableActorNumbers.Min(); // Get the smallest available actor number.
    //         availableActorNumbers.Remove(actorNumber); // Remove it from the available list.
    //         return actorNumber;
    //     }
    //     else
    //     {
    //         Debug.LogError("No available actor numbers!");
    //         return -1; // Return an error code if there are no available actor numbers.
    //     }
    // }

    // public void ReleaseActorNumber(int actorNumber)
    // {
    //     availableActorNumbers.Add(actorNumber); // Add the released actor number back to the available list.
    //     availableActorNumbers.Sort(); // Sort the list to maintain order.
    // }
}
