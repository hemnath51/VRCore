using System;
using System.Security.Cryptography;

namespace VRCore.Authentication
{
    /// <summary>PBKDF2 (HMAC-SHA256) with a unique random salt per user.</summary>
    public sealed class PasswordHasher
    {
        public const int DefaultIterations = 100000;
        private const int SaltBytes = 16;
        private const int HashBytes = 32;

        public int Iterations { get; }

        public PasswordHasher(int iterations = DefaultIterations)
        {
            Iterations = iterations > 0 ? iterations : DefaultIterations;
        }

        public string GenerateSalt()
        {
            var salt = new byte[SaltBytes];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);
            return Convert.ToBase64String(salt);
        }

        public string Hash(string password, string saltBase64, int iterations)
        {
            byte[] salt = Convert.FromBase64String(saltBase64);
            using (var kdf = new Rfc2898DeriveBytes(password ?? string.Empty, salt, iterations, HashAlgorithmName.SHA256))
                return Convert.ToBase64String(kdf.GetBytes(HashBytes));
        }

        public bool Verify(string password, string saltBase64, int iterations, string expectedHashBase64)
        {
            if (string.IsNullOrEmpty(saltBase64) || string.IsNullOrEmpty(expectedHashBase64) || iterations <= 0)
                return false;

            try
            {
                byte[] actual = Convert.FromBase64String(Hash(password, saltBase64, iterations));
                byte[] expected = Convert.FromBase64String(expectedHashBase64);
                return ConstantTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static bool ConstantTimeEquals(byte[] a, byte[] b)
        {
            int diff = a.Length ^ b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}
