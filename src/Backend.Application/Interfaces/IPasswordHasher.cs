namespace Backend.Application.Interfaces;

public interface IPasswordHasher
{
    string HashPassword(string raw);
    bool Verify(string raw, string hash);
}