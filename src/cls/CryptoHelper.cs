using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace GWconfig.cls;

internal static class CryptoHelper
{
	public static byte[] SHA256GetHash(byte[] passphrase)
	{
		return SHA256.Create().ComputeHash(passphrase);
	}

	public static byte[] SHA256GetHash(string passphrase)
	{
		return SHA256GetHash(Encoding.ASCII.GetBytes(passphrase));
	}

	public static byte[] AES256Decrypt(byte[] msg, byte[] key)
	{
		_ = string.Empty;
		byte[] array = new byte[msg.Length];
		using RijndaelManaged rijndaelManaged = new RijndaelManaged();
		rijndaelManaged.KeySize = 256;
		rijndaelManaged.BlockSize = 128;
		rijndaelManaged.Key = key;
		rijndaelManaged.Mode = CipherMode.ECB;
		rijndaelManaged.Padding = PaddingMode.Zeros;
		rijndaelManaged.IV = new byte[16];
		ICryptoTransform transform = rijndaelManaged.CreateDecryptor(rijndaelManaged.Key, rijndaelManaged.IV);
		using MemoryStream stream = new MemoryStream(msg);
		using CryptoStream cryptoStream = new CryptoStream(stream, transform, CryptoStreamMode.Read);
		cryptoStream.ReadExactly(array);
		return array;
	}

	public static byte[] AES256Decrypt(byte[] msg, string passphrase)
	{
		return AES256Decrypt(msg, SHA256GetHash(passphrase));
	}

	public static byte[] AES256Encrypt(byte[] msg, byte[] key)
	{
		using RijndaelManaged rijndaelManaged = new RijndaelManaged();
		rijndaelManaged.KeySize = 256;
		rijndaelManaged.BlockSize = 128;
		rijndaelManaged.Key = key;
		rijndaelManaged.Mode = CipherMode.ECB;
		rijndaelManaged.Padding = PaddingMode.Zeros;
		rijndaelManaged.IV = new byte[16];
		ICryptoTransform transform = rijndaelManaged.CreateEncryptor(rijndaelManaged.Key, rijndaelManaged.IV);
		using MemoryStream memoryStream = new MemoryStream();
		using (CryptoStream cryptoStream = new CryptoStream(memoryStream, transform, CryptoStreamMode.Write))
		{
			cryptoStream.Write(msg, 0, msg.Length);
		}
		return memoryStream.ToArray();
	}

	public static byte[] AES256Encrypt(byte[] msg, string passphrase)
	{
		return AES256Encrypt(msg, SHA256GetHash(passphrase));
	}

	public static string AES128Decrypt(byte[] msg, string passphrase)
	{
		MD5CryptoServiceProvider mD5CryptoServiceProvider = new MD5CryptoServiceProvider();
		byte[] key = mD5CryptoServiceProvider.ComputeHash(Encoding.ASCII.GetBytes(passphrase));
		string empty = string.Empty;
		mD5CryptoServiceProvider.Initialize();
		using RijndaelManaged rijndaelManaged = new RijndaelManaged();
		rijndaelManaged.KeySize = 128;
		rijndaelManaged.Key = key;
		rijndaelManaged.BlockSize = 128;
		rijndaelManaged.Mode = CipherMode.ECB;
		rijndaelManaged.Padding = PaddingMode.Zeros;
		rijndaelManaged.IV = new byte[16];
		ICryptoTransform transform = rijndaelManaged.CreateDecryptor(rijndaelManaged.Key, rijndaelManaged.IV);
		using MemoryStream stream = new MemoryStream(msg);
		using CryptoStream stream2 = new CryptoStream(stream, transform, CryptoStreamMode.Read);
		using StreamReader streamReader = new StreamReader(stream2);
		return streamReader.ReadToEnd();
	}

	public static byte[] GetShortPasswordHash(string passphrase)
	{
		byte[] sourceArray = SHA256GetHash(passphrase);
		byte[] array = new byte[16];
		Array.Copy(sourceArray, array, 16);
		return array;
	}
}
