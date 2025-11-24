using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace FirebirdAdmin.Services.Security
{
    public class CredentialManager(IConfiguration configuration) : ICredentialManager
    {
        // Ideally, the key should be 32 bytes for AES-256
        private readonly string _key = configuration["Encryption:Key"] ?? throw new ArgumentNullException("Encryption:Key is missing in configuration");

        public string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return plainText;

            using var aes = Aes.Create();
            var keyBytes = Convert.FromBase64String(_key);
            aes.Key = keyBytes;
            aes.GenerateIV(); // Generate a new IV for each encryption
            var iv = aes.IV;

            using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            using var msEncrypt = new MemoryStream();
            // Prepend IV to the stream
            msEncrypt.Write(iv, 0, iv.Length);
            
            using (var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
            using (var swEncrypt = new StreamWriter(csEncrypt))
            {
                swEncrypt.Write(plainText);
            }

            return Convert.ToBase64String(msEncrypt.ToArray());
        }

        public string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return cipherText;

            var fullCipher = Convert.FromBase64String(cipherText);

            using var aes = Aes.Create();
            var keyBytes = Convert.FromBase64String(_key);
            aes.Key = keyBytes;

            // Extract IV from the beginning
            var iv = new byte[aes.BlockSize / 8];
            if (fullCipher.Length < iv.Length) throw new ArgumentException("Invalid cipher text");
            
            Array.Copy(fullCipher, 0, iv, 0, iv.Length);
            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            using var msDecrypt = new MemoryStream(fullCipher, iv.Length, fullCipher.Length - iv.Length);
            using var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read);
            using var srDecrypt = new StreamReader(csDecrypt);
            
            return srDecrypt.ReadToEnd();
        }
    }
}
