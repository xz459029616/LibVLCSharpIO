using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace StockYard.common
{
    public class AESHelper
    {

        public static byte[] StringToByteArray(string hex)
        {
            int numberChars = hex.Length;
            byte[] bytes = new byte[numberChars / 2];
            for (int i = 0; i < numberChars; i += 2)
            {
                bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
            }
            return bytes;
        }

        public static string Encrypt2(string plainText, string hexKey, string hexIv)
        {
            hexKey = "pigxpigxpigxpigx"; // hex-base64: pigxpigxpigxpigx
            hexIv = "pigxpigxpigxpigx"; // hex-base64: pigxpigxpigxpigx

            using (Aes aes = Aes.Create())
            {
                aes.Mode = CipherMode.CFB;
                aes.Padding = PaddingMode.None;
                aes.KeySize = 128;
                aes.Key = StringToByteArray(hexKey);
                aes.IV = StringToByteArray(hexIv);

                byte[] plaintextBytes = Encoding.UTF8.GetBytes(plainText);
                byte[] ciphertextBytes = new byte[plaintextBytes.Length];

                using (ICryptoTransform encryptor = aes.CreateEncryptor())
                {
                    int blockLength = aes.BlockSize / 8;
                    byte[] feedback = new byte[blockLength];

                    for (int i = 0; i < plaintextBytes.Length; i += blockLength)
                    {
                        int length = Math.Min(blockLength, plaintextBytes.Length - i);
                        encryptor.TransformBlock(feedback, 0, blockLength, feedback, 0);
                        for (int j = 0; j < length; j++)
                        {
                            ciphertextBytes[i + j] = (byte)(feedback[j] ^ plaintextBytes[i + j]);
                        }
                    }
                }

                string encryptedText = Convert.ToBase64String(ciphertextBytes);

                return encryptedText;
            }
        }

        /// <summary>
        /// AES加密 
        /// </summary>
        /// <param name="text">加密字符</param>
        /// <param name="password">加密的密码</param>
        /// <param name="iv">密钥</param>
        /// <returns></returns>
        public static string AESEncrypt(string text, string password, string iv)
        {
            RijndaelManaged rijndaelCipher = new RijndaelManaged();

            rijndaelCipher.Mode = CipherMode.CFB;

            rijndaelCipher.Padding = PaddingMode.PKCS7;

            rijndaelCipher.KeySize = 128;

            rijndaelCipher.BlockSize = 128;

            byte[] pwdBytes = System.Text.Encoding.UTF8.GetBytes(password);

            byte[] keyBytes = new byte[16];

            int len = pwdBytes.Length;

            if (len > keyBytes.Length) len = keyBytes.Length;

            System.Array.Copy(pwdBytes, keyBytes, len);

            rijndaelCipher.Key = keyBytes;

            byte[] ivBytes = Encoding.UTF8.GetBytes(iv);

            rijndaelCipher.IV = ivBytes;

            ICryptoTransform transform = rijndaelCipher.CreateEncryptor();

            byte[] plainText = Encoding.UTF8.GetBytes(text);

            byte[] cipherBytes = transform.TransformFinalBlock(plainText, 0, plainText.Length);

           // return Convert.ToBase64String(cipherBytes).Substring(0, 8);

            string input= Convert.ToBase64String(cipherBytes);

            string firstPart = input.Substring(0, 13);
            string secondPart = input.Substring(input.Length - 3);
            string output = firstPart + secondPart;

            return output;

        }

        /// <summary>
        /// AES解密
        /// </summary>
        /// <param name="text"></param>
        /// <param name="password"></param>
        /// <param name="iv"></param>
        /// <returns></returns>
        public static string AESDecrypt(string text, string password, string iv)
        {
            RijndaelManaged rijndaelCipher = new RijndaelManaged();

            rijndaelCipher.Mode = CipherMode.CBC;

            rijndaelCipher.Padding = PaddingMode.Zeros;

            rijndaelCipher.KeySize = 128;

            rijndaelCipher.BlockSize = 128;

            byte[] encryptedData = Convert.FromBase64String(text);

            byte[] pwdBytes = System.Text.Encoding.UTF8.GetBytes(password);

            byte[] keyBytes = new byte[16];

            int len = pwdBytes.Length;

            if (len > keyBytes.Length) len = keyBytes.Length;

            Array.Copy(pwdBytes, keyBytes, len);

            rijndaelCipher.Key = keyBytes;

            byte[] ivBytes = System.Text.Encoding.UTF8.GetBytes(iv);
            rijndaelCipher.IV = ivBytes;

            ICryptoTransform transform = rijndaelCipher.CreateDecryptor();

            byte[] plainText = transform.TransformFinalBlock(encryptedData, 0, encryptedData.Length);

            return Encoding.UTF8.GetString(plainText);

        }
    }
}
