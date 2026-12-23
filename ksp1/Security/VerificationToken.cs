using System.Security.Cryptography;
using System.Text;

namespace ksp1.Security
{
    public static class VerificationToken
    {
        public static string CreateRaw()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        }

        public static string Hash(string raw)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw.Trim()));
            return Convert.ToHexString(bytes);
        }
    }
}
