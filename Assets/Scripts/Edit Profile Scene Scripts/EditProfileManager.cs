using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using System.Text;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Text.RegularExpressions;


public class EditProfileManager : MonoBehaviourPunCallbacks
{
    public TMP_InputField inputUserName;

    void Start()
    {
        string getUserName = PlayerPrefs.GetString("UserName");

        inputUserName.onValueChanged.AddListener(delegate { ReplaceSpaceWithUnderscore(); });
        inputUserName.text = getUserName;

        if (getUserName == null)
        {
            PlayerPrefs.SetString("UserName", "");
        }
    }


    void ReplaceSpaceWithUnderscore()
    {
        // Convert to uppercase
        inputUserName.text = inputUserName.text.ToUpper();

        string pattern = @"[\uD83C-\uDBFF\uDC00-\uDFFF]+";
        inputUserName.text = Regex.Replace(inputUserName.text, pattern, "");

        // Allow only English letters, numbers, and underscores
        string validCharactersPattern = @"^[a-zA-Z0-9_ ]*$";
        if (!Regex.IsMatch(inputUserName.text, validCharactersPattern))
        {
            // Remove invalid characters
            inputUserName.text = Regex.Replace(inputUserName.text, @"[^a-zA-Z0-9_]", "");
        }

        if (inputUserName.text.Length > 20 || inputUserName.text.Length < 3)
        {
            inputUserName.text = inputUserName.text.Substring(3, 20);
        }


        
        inputUserName.text = inputUserName.text
            .Replace(" ", "_")    // Replace spaces with underscores
            .Replace(".", "")     // Remove periods
            .Replace(",", "")     // Remove commas
            .Replace("@", "")     // Remove at symbol
            .Replace("!", "")     // Remove exclamation marks
            .Replace("?", "")     // Remove question marks
            .Replace(";", "")     // Remove semicolons
            .Replace(":", "")     // Remove colons
            .Replace("'", "")     // Remove single quotes
            .Replace("\"", "")    // Remove double quotes
            .Replace("<", "")     // Remove less than symbol
            .Replace(">", "")     // Remove greater than symbol
            .Replace("(", "")     // Remove left parenthesis
            .Replace(")", "")     // Remove right parenthesis
            .Replace("[", "")     // Remove left square bracket
            .Replace("]", "")     // Remove right square bracket
            .Replace("{", "")     // Remove left curly brace
            .Replace("}", "")     // Remove right curly brace
            .Replace("#", "")     // Remove hash symbol
            .Replace("$", "")     // Remove dollar sign
            .Replace("%", "")     // Remove percent symbol
            .Replace("&", "")     // Remove ampersand
            .Replace("*", "")     // Remove asterisk
            .Replace("+", "")     // Remove plus symbol
            .Replace("=", "")     // Remove equals symbol
            .Replace("^", "")     // Remove caret symbol
            .Replace("~", "")     // Remove tilde
            .Replace("|", "")     // Remove pipe symbol
            .Replace("\\", "")    // Remove backslash
            .Replace("/", "")     // Remove forward slash
            .Replace("€", "")     // Remove euro symbol
            .Replace("£", "")     // Remove pound symbol
            .Replace("¥", "")     // Remove yen symbol
            .Replace("©", "")     // Remove copyright symbol
            .Replace("®", "")     // Remove registered trademark symbol
            .Replace("™", "")     // Remove trademark symbol
            .Replace("`", "")     // Remove backtick
            .Replace("°", "")     // Remove degree symbol
            .Replace("■", "")     // Remove solid square symbol
            .Replace("♦", "")     // Remove diamond symbol
            .Replace("♥", "")     // Remove heart symbol
            .Replace("✈", "")     // Remove airplane symbol
            .Replace("☀", "")     // Remove sun symbol
            .Replace("☁", "")     // Remove cloud symbol
            .Replace("☂", "")     // Remove umbrella symbol
            .Replace("✉", "")     // Remove envelope symbol
            .Replace("✖", "")     // Remove cross symbol
            .Replace("☠", "")     // Remove skull and crossbones symbol
            .Replace("★", "")     // Remove star symbol
            .Replace("☆", "")     // Remove star outline symbol
            .Replace("✩", "")     // Remove sparkling star symbol
            .Replace("→", "")     // Remove right arrow symbol
            .Replace("←", "")     // Remove left arrow symbol
            .Replace("↑", "")     // Remove up arrow symbol
            .Replace("↓", "")     // Remove down arrow symbol
            .Replace("☎", "")     // Remove telephone symbol
            .Replace("⚠", "")     // Remove warning symbol
            .Replace("☏", "")     // Remove telephone symbol (alternative)
            .Replace("\u200B", "") // Remove zero-width space
            .Replace("₣", "")     // Remove French Franc symbol
            .Replace("₤", "")     // Remove Lira symbol
            .Replace("₩", "")     // Remove South Korean Won symbol
            .Replace("₱", "")     // Remove Philippine Peso symbol
            .Replace("₹", "")     // Remove Indian Rupee symbol
            .Replace("₽", "")     // Remove Russian Ruble symbol
            .Replace("฿", "")     // Remove Thai Baht symbol
            .Replace("₴", "")     // Remove Ukrainian Hryvnia symbol
            .Replace("₺", "")     // Remove Turkish Lira symbol
            .Replace("₯", "")     // Remove Greek Drachma symbol
            .Replace("₱", "")     // Remove Peso sign
            .Replace("៛", "");    // Remove Cambodian Riel symbol


            inputUserName.text = Regex.Replace(inputUserName.text, @"_{2,}", "_"); // Replace multiple underscores with a single one

            // Move the cursor to the end after replacing
            inputUserName.caretPosition = inputUserName.text.Length;
    }

}
