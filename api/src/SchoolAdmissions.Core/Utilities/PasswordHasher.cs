using System.Security.Cryptography;
using System.Text;

namespace SchoolAdmissions.Core.Utilities;

public static class PasswordHasher
{
    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static bool VerifyPassword(string hashedPassword, string providedPassword)
    {
        return HashPassword(providedPassword) == hashedPassword;
    }
}
