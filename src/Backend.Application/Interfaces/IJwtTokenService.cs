using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IJwtTokenService
{
    (string token, DateTimeOffset expiresAt) CreateAccessToken(User user, string[] roles);
}