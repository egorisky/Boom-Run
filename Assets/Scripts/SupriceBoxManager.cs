using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

public class SupriceBoxManager : MonoBehaviour
{
    public Sprite[] icons;

    public Sprite supriceButtonIcon;
    public bool bomb, speedBoost, banana, rocket, lightning;

    // היה static. משמעות הדבר הייתה דגל מגן אחד המשותף לכל השחקנים ולכל
    // התיבות: כל איסוף תיבה חדשה — של כל שחקן, גם מרוחק — אפס אותו, ולכן
    // המגן נעלם באמצע והשחקן מת מהמים. עכשיו זהו שדה מופע, והמגן הפעיל
    // נשמר על השחקן עצמו ב-ThirdPersonCharacterCollisionManager.shieldActive.
    public bool noLimitHealth;

    // Player data
    public int playerPosition;  // Player's position in the race
    public int totalPlayers;    // Total number of players in the race
    private int triesWithoutRare = 0; // Number of times the player hasn't received a rare prize

    // Probability for each prize
    private int commonChance = 70;
    private int uncommonChance = 20;
    private int rareChance = 5;


    void Start()
    {
        LinkNPCSupriceManagers();
    }

    // Find all NPCs and link their surprise box manager
    public void LinkNPCSupriceManagers()
    {
        // Find all NPCs with the NPCMovementManager script
        NPCMovementManager[] npcMovementManagers = FindObjectsOfType<NPCMovementManager>();

        // Iterate through each NPC and assign this surprise box manager to them
        foreach (var npc in npcMovementManagers)
        {
            if (npc != null)
            {
                // Initialize the SupriceBoxManager array for each NPC
                if (npc.supriceBoxManager == null)
                {
                    npc.supriceBoxManager = new SupriceBoxManager[] { this };
                }
                else
                {
                    // Add this box manager to the NPC's array if it's not already present
                    List<SupriceBoxManager> updatedList = new List<SupriceBoxManager>(npc.supriceBoxManager);
                    if (!updatedList.Contains(this))
                    {
                        updatedList.Add(this);
                    }
                    npc.supriceBoxManager = updatedList.ToArray();
                }
            }
        }
    }
    
    public void RandomizeSupriceID()
    {
        int supriceID = GetSupriceID(playerPosition, totalPlayers);

        // if (!ThirdPersonCharacterCollisionManager.noPlayers)
        // {
        //     List<int> availableIDs = new List<int> {5};
        //     supriceID = availableIDs[Random.Range(0, availableIDs.Count)];   
        // }
        // else // there is no 4 - no rocket.
        // {
        //     List<int> availableIDs = new List<int> { 0, 1, 2, 3};
        //     supriceID = availableIDs[Random.Range(0, availableIDs.Count)];   
        // }

        // כל חמשת הדגלים מתאפסים. קודם התאפסו רק שלושה, ו-banana/rocket/
        // lightning נשארו true לנצח מרגע שנדלקו — ולכן לחיצה אחת על הכפתור
        // שיגרה כמה אפקטים יחד.
        bomb = speedBoost = noLimitHealth = banana = rocket = lightning = false;
        supriceButtonIcon = icons[supriceID];

        switch (supriceID)
        {
            case 0:
                bomb = true;
                break;
            case 1:
                speedBoost = true;
                break;
            case 2:
                noLimitHealth = true;
                break;
            case 3:
                banana = true;
                break;
            case 4:
                rocket = true;
                break;
            case 5:
                lightning = true;
                break;
            default:
                break;
        }
    }



    // Function to implement the prize selection algorithm
    //
    // triesWithoutRare אינו פרמטר יותר. קודם הוא הוצל כפרמטר שהסתיר את השדה,
    // כך שכל ++ נכתב אל העותק המקומי ונזרק בסוף הקריאה — מערכת ה-pity
    // מעולם לא התקדמה מעבר ל-0.
    private int GetSupriceID(int playerPosition, int totalPlayers)
    {
        // Pity System: If the player hasn't received a rare prize after X tries, they'll get one
        if (triesWithoutRare >= 10)
        {
            triesWithoutRare = 0; // Reset the counter
            return RareSupriceID();
        }

        // Adjusting chances based on player position in the race
        int adjustedChance = GetAdjustedChance(playerPosition, totalPlayers);

        // Adjusting the chance for speedBoost based on player position (lower position = higher chance)
        int speedBoostChance = GetSpeedBoostChance(playerPosition, totalPlayers);

        // Randomly selecting a prize based on the adjusted probabilities
        int roll = Random.Range(1, 101);

        // First, check for rare prizes
        if (roll <= rareChance + adjustedChance)
        {
            triesWithoutRare = 0; // Reset pity counter
            return RareSupriceID();
        }
        // Then check for speedBoost
        else if (roll <= rareChance + adjustedChance + speedBoostChance)
        {
            triesWithoutRare++;
            return 1; // SpeedBoost prize
        }
        // Then check for uncommon prizes
        else if (roll <= rareChance + adjustedChance + speedBoostChance + uncommonChance)
        {
            triesWithoutRare++;
            return Random.Range(0, 4); // Uncommon prize
        }
        else
        {
            triesWithoutRare++;
            return Random.Range(0, 3); // Common prize (bomb, speedBoost, banana)
        }
    }


    /// <summary>
    /// הפרס הנדיר: טיל או ברק.
    ///
    /// קודם כל ענפי ה"נדיר" החזירו 5 קבוע, ושני ענפי ה"נפוץ" הגרילו
    /// Random.Range(0,4) ו-Random.Range(0,3) — כלומר 0..3. המזהה 4, הטיל,
    /// לא היה יכול לצאת מהפונקציה הזאת באף מסלול. זו הסיבה שהטיל "לא היה
    /// באפשרויות".
    /// </summary>
    private int RareSupriceID()
    {
        return Random.Range(0, 2) == 0 ? 4 : 5;
    }

    // Calculating adjusted probability based on player position
    private int GetAdjustedChance(int playerPosition, int totalPlayers)
    {
        float positionFactor = (float)playerPosition / totalPlayers;

        if (positionFactor < 0.25f) // Player is at the bottom of the race
        {
            return 10; // Higher chance for a rare prize
        }
        else if (positionFactor > 0.75f) // Player is in a leading position
        {
            return 0; // No chance for a rare prize
        }
        else
        {
            return 5; // Medium chance
        }
    }


    // Calculating the chance for speedBoost based on player position and total players
    private int GetSpeedBoostChance(int playerPosition, int totalPlayers)
    {
        // As the player is in a lower position, the chance for speedBoost increases
        float positionFactor = (float)playerPosition / totalPlayers;

        if (positionFactor < 0.25f) // Player is at the bottom of the race
        {
            return 25; // Higher chance for speedBoost
        }
        else if (positionFactor > 0.75f) // Player is in a leading position
        {
            return 10; // Lower chance for speedBoost
        }
        else
        {
            return 15; // Medium chance for speedBoost
        }
    }
}
