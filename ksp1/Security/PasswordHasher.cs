using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace ksp1.Security
{
    public enum PasswordCheckResult
    {
        Failed,
        Success,
        SuccessRehashNeeded
    }

    public static class PasswordHasher
    {
        private static readonly Microsoft.AspNetCore.Identity.PasswordHasher<object> AspNetHasher = new();

        public static string HashPassword(string password)
        {
            return AspNetHasher.HashPassword(new object(), password);
        }

        public static PasswordCheckResult VerifyPassword(string password, string hash)
        {
            if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(hash))
            {
                return PasswordCheckResult.Failed;
            }

            if (IsLegacySha256Hash(hash))
            {
                var legacyHash = HashLegacySha256(password);
                return FixedTimeEquals(legacyHash, hash)
                    ? PasswordCheckResult.SuccessRehashNeeded
                    : PasswordCheckResult.Failed;
            }

            var result = AspNetHasher.VerifyHashedPassword(new object(), hash, password);
            return result switch
            {
                PasswordVerificationResult.Success => PasswordCheckResult.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordCheckResult.SuccessRehashNeeded,
                _ => PasswordCheckResult.Failed
            };
        }

        private static string HashLegacySha256(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            var builder = new StringBuilder();
            foreach (var b in bytes)
            {
                builder.Append(b.ToString("x2"));
            }

            return builder.ToString();
        }

        private static bool IsLegacySha256Hash(string hash)
        {
            return hash.Length == 64 && hash.All(IsLowerHex);
        }

        private static bool IsLowerHex(char value)
        {
            return (value >= '0' && value <= '9') || (value >= 'a' && value <= 'f');
        }

        private static bool FixedTimeEquals(string left, string right)
        {
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(left),
                Encoding.UTF8.GetBytes(right));
        }
    }
}
