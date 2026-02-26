using Backend.Application.Interfaces;

namespace Backend.Infrastructure.Security;

public class BcryptPasswordHasher : IPasswordHasher
{
    public string HashPassword(string raw) => BCrypt.Net.BCrypt.HashPassword(raw);
    public bool Verify(string raw, string hash) => BCrypt.Net.BCrypt.Verify(raw, hash);
}
