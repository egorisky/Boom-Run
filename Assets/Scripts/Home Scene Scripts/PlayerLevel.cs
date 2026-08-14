using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using TMPro;
using UnityEngine.UI;

public class PlayerLevel : MonoBehaviour
{
    private int currentXP; // Variable to store CurrentXP locally.
    public TMP_Text currentXP_Text; // Reference to the TextMeshPro object to display CurrentXP.
    public Slider xpSlider; // Reference to the Slider for XP.
    public Image levelImage; // Reference to the Image component to display the level sprite.

    // XP thresholds for each level
    private int[] xpThresholds = { 100, 300, 1000, 2100, 4500, 6500, 10000, 15000, 20000, 30000 };

    // Array of sprites for each level
    public Sprite[] levelSprites;

    void Start()
    {
        GetPlayerXP();
    }

    // Function to get CurrentXP from PlayFab
    private void GetPlayerXP()
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(), OnGetUserDataSuccess, OnGetUserDataError);
    }

    // Callback when data is successfully retrieved
    private void OnGetUserDataSuccess(GetUserDataResult result)
    {
        if (result.Data != null && result.Data.ContainsKey("CurrentXP"))
        {
            currentXP = int.Parse(result.Data["CurrentXP"].Value);
            UpdateXPDisplay();
            UpdateXPSlider();
            UpdateLevelSprite();
        }
        else
        {
            Debug.Log("CurrentXP not found. Setting it to 0.");
        }
    }

    // Callback for errors during data retrieval
    private void OnGetUserDataError(PlayFabError error)
    {
        Debug.LogError("Error retrieving user data: " + error.GenerateErrorReport());
    }

    // Function to calculate and display currentXP/nextLevelXP
    private void UpdateXPDisplay()
    {
        int nextLevelXP = GetNextLevelXP(currentXP);
        currentXP_Text.text = $"{currentXP}/{nextLevelXP}";
    }

    // Function to update the Slider based on currentXP
    private void UpdateXPSlider()
    {
        int currentLevelXP = GetCurrentLevelXP(currentXP);
        int nextLevelXP = GetNextLevelXP(currentXP);

        // Set Slider min and max values
        xpSlider.minValue = currentLevelXP;
        xpSlider.maxValue = nextLevelXP;

        // Set Slider current value
        xpSlider.value = currentXP;
    }

    // Function to update the sprite based on the player's level
    private void UpdateLevelSprite()
    {
        int level = GetPlayerLevel(currentXP);

        // If the level is within the bounds of the levelSprites array, update the sprite
        if (level >= 0 && level < levelSprites.Length)
        {
            levelImage.sprite = levelSprites[level];
        }
        else
        {
            Debug.LogError("Invalid level for sprite update");
        }
    }

    // Function to get the level of the player based on XP
    private int GetPlayerLevel(int xp)
    {
        int level = 0;
        for (int i = 0; i < xpThresholds.Length; i++)
        {
            if (xp < xpThresholds[i])
            {
                break;
            }
            level = i;
        }
        return level;
    }

    // Function to get the XP threshold for the current level
    private int GetCurrentLevelXP(int xp)
    {
        int previousThreshold = 0;
        foreach (int threshold in xpThresholds)
        {
            if (xp < threshold)
            {
                return previousThreshold;
            }
            previousThreshold = threshold;
        }

        // If current XP is greater than or equal to the max threshold, return the max threshold
        return xpThresholds[xpThresholds.Length - 1];
    }

    // Function to get the XP required for the next level
    private int GetNextLevelXP(int xp)
    {
        foreach (int threshold in xpThresholds)
        {
            if (xp < threshold)
            {
                return threshold;
            }
        }

        // If current XP is greater than or equal to the max threshold, return the max XP
        return xpThresholds[xpThresholds.Length - 1];
    }
}
