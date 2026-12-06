using System.Security.Cryptography;using System.Text;using Kavach.PasswordVault.Services.Abstractions;
namespace Kavach.PasswordVault.Infrastructure.Security;
public sealed class AesGcmSecretProtector(byte[] key):ISecretProtector
{
 public string Protect(string plaintext){var nonce=RandomNumberGenerator.GetBytes(12);var plain=Encoding.UTF8.GetBytes(plaintext);var cipher=new byte[plain.Length];var tag=new byte[16];using var aes=new AesGcm(key,16);aes.Encrypt(nonce,plain,cipher,tag);return Convert.ToBase64String([..nonce,..tag,..cipher]);}
 public string Unprotect(string ciphertext){var all=Convert.FromBase64String(ciphertext);if(all.Length<28)throw new CryptographicException("Invalid encrypted value.");var nonce=all[..12];var tag=all[12..28];var cipher=all[28..];var plain=new byte[cipher.Length];using var aes=new AesGcm(key,16);aes.Decrypt(nonce,cipher,tag,plain);return Encoding.UTF8.GetString(plain);}
}
