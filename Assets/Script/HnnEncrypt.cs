using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

class HnnEncrypt
{
    public static string keyParse1 = "9e3163794f5743fa92fde7f94a0982ce75432ef18c1399fd0d35315845008128";
    //static void Main(string[] args)
    //{


    //    Console.WriteLine("Welcome to the Aes Encryption Test tool");
    //    Console.WriteLine("Provide the Aes Key in base64 format :");
    //    string keyBase64 = Console.ReadLine();
    //    Console.WriteLine("--------------------------------------------------------------");
    //    Console.WriteLine("Please enter the text that you want to encrypt:");
    //    string plainText = Console.ReadLine();
    //    Console.WriteLine("--------------------------------------------------------------");
    //    string cipherText = EncryptDataWithAes(plainText, keyBase64, out string vectorBase64);

    //    Console.WriteLine("--------------------------------------------------------------");
    //    Console.WriteLine("Here is the cipher text:");
    //    Console.WriteLine(cipherText);

    //    Console.WriteLine("--------------------------------------------------------------");
    //    Console.WriteLine("Here is the Aes IV in Base64:");
    //    Console.WriteLine(vectorBase64);
    //}

    static void CreateKey()
    {
        Console.WriteLine("Creating Aes Encryption 256 bit key");
        using (Aes aesAlgorithm = Aes.Create())
        {
            aesAlgorithm.KeySize = 256;
            aesAlgorithm.GenerateKey();
            string keyBase64 = Convert.ToBase64String(aesAlgorithm.Key);
            Console.WriteLine($"Aes Key Size : {aesAlgorithm.KeySize}");
            Console.WriteLine("Here is the Aes key in Base64:");
            Console.WriteLine(keyBase64);
        }
    }

    public static string EncryptDataWithAes(string plainText, string keyBase64, out string vectorBase64)
    {
        using (Aes aesAlgorithm = Aes.Create())
        {
            aesAlgorithm.Key = Convert.FromBase64String(keyBase64);
            aesAlgorithm.GenerateIV();
            //Console.WriteLine($"Aes Cipher Mode : {aesAlgorithm.Mode}");
            //Console.WriteLine($"Aes Padding Mode: {aesAlgorithm.Padding}");
            //Console.WriteLine($"Aes Key Size : {aesAlgorithm.KeySize}");

            //set the parameters with out keyword
            aesAlgorithm.Padding = PaddingMode.PKCS7;
            aesAlgorithm.KeySize = 256;
            vectorBase64 = Convert.ToBase64String(aesAlgorithm.IV);

            // Create encryptor object
            ICryptoTransform encryptor = aesAlgorithm.CreateEncryptor();

            byte[] encryptedData;

            //Encryption will be done in a memory stream through a CryptoStream object
            using (MemoryStream ms = new MemoryStream())
            {
                using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                {
                    using (StreamWriter sw = new StreamWriter(cs))
                    {
                        sw.Write(plainText);
                    }
                    encryptedData = ms.ToArray();
                }
            }

            Debug.LogError(aesAlgorithm.IV.Length);
            List<byte> IV = aesAlgorithm.IV.ToList();
            IV.AddRange(encryptedData.ToList());
            byte[] magicData = IV.ToArray();
            return Convert.ToBase64String(magicData);
        }
    }

    public static string DecryptDataWithAes(string cipherText, string keyBase64)
    {
        byte[] allBytes = Convert.FromBase64String(cipherText);

        // The IV is the first 16 bytes (128 bits, which is the default block size for AES)
        byte[] iv = new byte[16];
        Array.Copy(allBytes, 0, iv, 0, 16);

        // The actual encrypted data is the rest of the bytes
        byte[] encryptedData = new byte[allBytes.Length - 16];
        Array.Copy(allBytes, 16, encryptedData, 0, allBytes.Length - 16);

        using (Aes aesAlgorithm = Aes.Create())
        {
            aesAlgorithm.Key = Convert.FromBase64String(keyBase64);
            aesAlgorithm.IV = iv;
            aesAlgorithm.Padding = PaddingMode.PKCS7; // Must match encryption
            aesAlgorithm.KeySize = 256; // Must match encryption

            // Create decryptor object
            ICryptoTransform decryptor = aesAlgorithm.CreateDecryptor();

            string plainText = null;

            //Decryption will be done in a memory stream through a CryptoStream object
            using (MemoryStream ms = new MemoryStream(encryptedData))
            {
                using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                {
                    using (StreamReader sr = new StreamReader(cs))
                    {
                        plainText = sr.ReadToEnd();
                    }
                }
            }

            return plainText;
        }
    }
}