using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task SeedDefaultAdminAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        try
        {
            // Check if there is already any user with the ADMIN role
            var hasAdmin = await db.UserRoles.AnyAsync(ur => ur.Role == UserRole.ADMIN);
            if (!hasAdmin)
            {
                logger.LogInformation("No ADMIN user found. Seeding default ADMIN user...");

                var adminSection = configuration.GetSection("DefaultAdmin");
                var email = adminSection.GetValue<string>("Email") ?? "lulicute1234@gmail.com";
                var phone = adminSection.GetValue<string>("Phone") ?? "0978408325";
                var password = adminSection.GetValue<string>("Password") ?? "Admin123";
                var fullName = adminSection.GetValue<string>("FullName") ?? "System Admin";

                // Ensure the email or phone does not conflict with existing users
                var normalizedEmail = email.Trim().ToLower();
                var trimmedPhone = phone.Trim();

                var emailExists = await db.Users.AnyAsync(u => u.Email != null && u.Email.ToLower() == normalizedEmail);
                var phoneExists = await db.Users.AnyAsync(u => u.Phone == trimmedPhone);

                if (emailExists || phoneExists)
                {
                    logger.LogWarning("Cannot seed default admin: User with email '{Email}' or phone '{Phone}' already exists.", email, phone);
                    return;
                }

                var adminUser = new User
                {
                    Id = Guid.NewGuid(),
                    Email = normalizedEmail,
                    Phone = trimmedPhone,
                    FullName = fullName.Trim(),
                    PasswordHash = hasher.HashPassword(password),
                    IsVerified = true,
                    IsActive = true
                };

                await db.Users.AddAsync(adminUser);

                var adminRole = new UserRoleMap
                {
                    UserId = adminUser.Id,
                    Role = UserRole.ADMIN,
                    CreatedAt = DateTimeOffset.UtcNow
                };

                await db.UserRoles.AddAsync(adminRole);

                // Create a default wallet for the Admin
                var adminWallet = new Wallet
                {
                    Id = Guid.NewGuid(),
                    UserId = adminUser.Id,
                    Balance = 0
                };
                await db.Wallets.AddAsync(adminWallet);

                await db.SaveChangesAsync();
                logger.LogInformation("Successfully seeded default ADMIN user with Email: {Email}", email);
            }
            else
            {
                logger.LogInformation("ADMIN user already exists in the database. Seeding skipped.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the default ADMIN user.");
        }
    }
}
