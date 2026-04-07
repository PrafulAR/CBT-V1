using System.Security.Cryptography;

namespace CBT.Web.Services;

public sealed class PasswordService
{
    private const int SaltSize = 32;
    private const int KeySize = 64;
    private const int Iterations = 120_000;

    public (byte[] hash, byte[] salt) HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);
        return (hash, salt);
    }

    public bool Verify(string password, byte[] expectedHash, byte[] salt)
    {
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);
        return CryptographicOperations.FixedTimeEquals(hash, expectedHash);
    }
}

