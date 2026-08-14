using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public static class SecureStorage
{
    private static string encryptionKey = "YourSecretKey1234";  // using 16, 24, or 32 bytes
    private static byte[] GetKey()
    {
        return Encoding.UTF8.GetBytes(encryptionKey.PadRight(32, '0').Substring(0, 32)); 
    }

    public static void SaveEncrypted(string key, string value)
    {
        string encryptedValue = Encrypt(value);
        PlayerPrefs.SetString(key, encryptedValue);
        PlayerPrefs.Save();
    }

    public static string LoadEncrypted(string key)
    {
        string encryptedValue = PlayerPrefs.GetString(key, null);
        return string.IsNullOrEmpty(encryptedValue) ? null : Decrypt(encryptedValue);
    }

    private static string Encrypt(string plainText)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = GetKey();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            aes.GenerateIV(); 
            byte[] iv = aes.IV;
            using (ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, iv))
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(plainText);
                byte[] outputBytes = encryptor.TransformFinalBlock(inputBytes, 0, inputBytes.Length);

                byte[] result = new byte[iv.Length + outputBytes.Length];
                Buffer.BlockCopy(iv, 0, result, 0, iv.Length);
                Buffer.BlockCopy(outputBytes, 0, result, iv.Length, outputBytes.Length);

                return Convert.ToBase64String(result);
            }
        }
    }

    private static string Decrypt(string cipherText)
    {
        byte[] fullCipher = Convert.FromBase64String(cipherText);
        using (Aes aes = Aes.Create())
        {
            aes.Key = GetKey();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            byte[] iv = new byte[16];
            byte[] cipherBytes = new byte[fullCipher.Length - 16];

            Buffer.BlockCopy(fullCipher, 0, iv, 0, iv.Length);
            Buffer.BlockCopy(fullCipher, iv.Length, cipherBytes, 0, cipherBytes.Length);

            using (ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, iv))
            {
                byte[] outputBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
                return Encoding.UTF8.GetString(outputBytes);
            }
        }
    }
}
