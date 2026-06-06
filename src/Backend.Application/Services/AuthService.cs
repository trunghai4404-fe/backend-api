using Backend.Application.DTOs.Auth;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Google.Apis.Auth;
using Microsoft.Extensions.Options;

namespace Backend.Application.Services;

public class AuthService
{
    private readonly IUserRepository _users;
    private readonly IOtpRepository _otps;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;
    private readonly IEmailSender _email;
    private readonly IUnitOfWork _uow;
    private readonly IWalletRepository _walletRepo;
    private readonly ILoyaltyRepository _loyaltyRepo;
    private readonly GoogleAuthOptions _googleOptions;

    public AuthService(
        IUserRepository users,
        IOtpRepository otps,
        IPasswordHasher hasher,
        IJwtTokenService jwt,
        IEmailSender email,
        IUnitOfWork uow,
        IWalletRepository walletRepo,
        ILoyaltyRepository loyaltyRepo,
        IOptions<GoogleAuthOptions> googleOptions)
    {
        _users = users;
        _otps = otps;
        _hasher = hasher;
        _jwt = jwt;
        _email = email;
        _uow = uow;
        _walletRepo = walletRepo;
        _loyaltyRepo = loyaltyRepo;
        _googleOptions = googleOptions.Value;
    }

    private static string Normalize(string value)
    {
        return value.Trim();
    }

    //Register and send OTP
    public async Task RegisterAsync(RegisterRequest req, CancellationToken ct)
    {

        if (string.IsNullOrWhiteSpace(req.Phone) && string.IsNullOrWhiteSpace(req.Email))
        {
            throw new Backend.Domain.Exceptions.BusinessException("Số điện thoại hoặc email là bắt buộc", "REQUIRED_FIELD");
        }
        if (!string.IsNullOrWhiteSpace(req.Phone) && await _users.PhoneExistsAsync(req.Phone, ct))
        {
            throw new Backend.Domain.Exceptions.BusinessException("Số điện thoại đã tồn tại", "PHONE_EXISTS");
        }
        if (!string.IsNullOrWhiteSpace(req.Email) && await _users.EmailExistsAsync(req.Email, ct))
        {
            throw new Backend.Domain.Exceptions.BusinessException("Email đã tồn tại", "EMAIL_EXISTS");
        }


        var user = new User
        {
            Id = Guid.NewGuid(),
            Phone = string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone,
            Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email,
            FullName = req.FullName?.Trim(),
            PasswordHash = _hasher.HashPassword(req.Password),
            IsVerified = false,
            IsActive = true,
        };

        await _users.AddUserAsync(user, ct);
        await _users.AddUserRoleAsync(new UserRoleMap
        {
            UserId = user.Id,
            Role = UserRole.USER
        }, ct);
        await _users.SaveChangesAsync(ct);

        // OTP (6 digits) 
        // var code = Random.Shared.Next(100000, 999999).ToString();
        // var otp = new OtpRequest
        // {
        //     Id = Guid.NewGuid(),
        //     UserId = user.Id,
        //     Purpose = "REGISTER",
        //     CodeHash = _hasher.HashPassword(code),
        //     ExpiredAt = DateTimeOffset.UtcNow.AddMinutes(5),
        //     AttemptCount = 0,
        // };

        // await _otps.AddAsync(otp, ct);

        await CreateAndStoreOtpAsync(user, "REGISTER", ct);

        await _users.SaveChangesAsync(ct);
        await _otps.SaveChangesAsync(ct);

        // Console.WriteLine($"[DEV OTP] REGISTER for {req.Phone ?? req.Email}: {code}");

    }

    //Request OTP resend
    public async Task RequestOtpAsync(RequestOtpRequest req, CancellationToken ct)
    {
        var user = await _users.FindByPhoneOrEmailAsync(Normalize(req.PhoneOrEmail), ct)
            ?? throw new InvalidOperationException("User không tồn tại.");

        await CreateAndStoreOtpAsync(user, req.Purpose, ct);
        await _otps.SaveChangesAsync(ct);
    }
    //Verify OTP
    public async Task VerifyOtpAsync(VerifyOtpRequest req, CancellationToken ct)
    {
        var user = await _users.FindByPhoneOrEmailAsync(Normalize(req.PhoneOrEmail), ct)
            ?? throw new InvalidOperationException("User không tồn tại.");

        var otp = await _otps.GetLatestValidAsync(user.Id, req.Purpose, DateTimeOffset.UtcNow, ct)
            ?? throw new InvalidOperationException("OTP không hợp lệ hoặc đã hết hạn.");

        if (otp.AttemptCount >= 5)
            throw new InvalidOperationException("OTP bị khóa do nhập sai quá nhiều lần.");

        if (!_hasher.Verify(req.Code, otp.CodeHash))
        {
            otp.AttemptCount += 1;
            await _otps.SaveChangesAsync(ct);
            throw new InvalidOperationException("OTP không đúng.");
        }

        otp.VerifiedAt = DateTimeOffset.UtcNow;

        if (req.Purpose == "REGISTER")
        {
            user.IsVerified = true;
            await _users.SaveChangesAsync(ct);
        }

        await _otps.SaveChangesAsync(ct);
    }

    //Login
    public async Task<LoginResponse> LoginAsync(LoginRequest req, CancellationToken ct)
    {
        var key = Normalize(req.PhoneOrEmail);
        var user = await _users.FindByPhoneOrEmailAsync(key, ct);
        if (user == null)
        {
            return LoginResponse.CreateFailure("Sai tài khoản hoặc mật khẩu.", "BUSINESS_ERROR");
        }

        if (!user.IsActive)
        {
            return LoginResponse.CreateFailure("Tài khoản đã bị khóa.", "BUSINESS_ERROR");
        }

        if (!user.IsVerified)
        {
            return LoginResponse.CreateFailure("Tài khoản chưa xác thực", "EMAIL_NOT_VERIFIED", new { email = user.Email });
        }

        if (!_hasher.Verify(req.Password, user.PasswordHash))
        {
            return LoginResponse.CreateFailure("Sai tài khoản hoặc mật khẩu.", "BUSINESS_ERROR");
        }

        var roles = await _users.GetUserRolesAsync(user.Id, ct);
        var (token, expiresAt) = _jwt.CreateAccessToken(user, roles);

        user.LastLoginAt = DateTimeOffset.UtcNow;
        await _users.SaveChangesAsync(ct);

        var authResponse = new AuthResponse(token, expiresAt, user.Id.ToString(), roles);
        return LoginResponse.CreateSuccess(authResponse);
    }

    public async Task<LoginResponse> GoogleLoginAsync(GoogleLoginRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.IdToken))
        {
            return LoginResponse.CreateFailure("Token Google không được để trống", "REQUIRED_FIELD");
        }

        GoogleJsonWebSignature.Payload payload;
        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { _googleOptions.ClientId }
            };
            payload = await GoogleJsonWebSignature.ValidateAsync(req.IdToken, settings);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Google Verification Error]: {ex.Message}");
            return LoginResponse.CreateFailure("Token Google không hợp lệ hoặc đã hết hạn", "INVALID_TOKEN");
        }

        if (payload == null)
        {
            return LoginResponse.CreateFailure("Token Google không hợp lệ", "INVALID_TOKEN");
        }

        if (!payload.EmailVerified)
        {
            return LoginResponse.CreateFailure("Tài khoản Google chưa được xác thực email", "EMAIL_NOT_VERIFIED");
        }

        var email = payload.Email.Trim().ToLower();
        var providerUserId = payload.Subject;

        // 1. Tìm user theo ProviderUserId trước
        var user = await _users.FindByExternalLoginAsync("GOOGLE", providerUserId, ct);

        // 2. Nếu không tìm thấy theo ProviderUserId, tìm theo Email
        if (user == null)
        {
            user = await _users.FindByPhoneOrEmailAsync(email, ct);
        }

        if (user == null)
        {
            // Đăng ký mới
            await _uow.BeginTransactionAsync(ct);
            try
            {
                user = new User
                {
                    Id = Guid.NewGuid(),
                    Email = email,
                    FullName = payload.Name?.Trim() ?? email,
                    AvatarUrl = payload.Picture,
                    PasswordHash = "",
                    IsVerified = true,
                    IsActive = true
                };

                await _users.AddUserAsync(user, ct);

                // Add Role USER
                await _users.AddUserRoleAsync(new UserRoleMap
                {
                    UserId = user.Id,
                    Role = UserRole.USER
                }, ct);

                // Add External Login
                var extLogin = new UserExternalLogin
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    Provider = "GOOGLE",
                    ProviderUserId = providerUserId,
                    Email = email
                };
                await _users.AddExternalLoginAsync(extLogin, ct);

                // Add Wallet
                await _walletRepo.GetOrCreateByUserIdAsync(user.Id, ct);

                // Add UserMembership
                var defaultTier = await _loyaltyRepo.GetDefaultTierAsync(ct);
                if (defaultTier == null)
                {
                    throw new InvalidOperationException("Chưa cấu hình hạng thành viên mặc định.");
                }
                var membership = new UserMembership
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    TierId = defaultTier.Id,
                    TierAchievedAt = DateTimeOffset.UtcNow,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                await _loyaltyRepo.AddUserMembershipAsync(membership, ct);

                await _users.SaveChangesAsync(ct);
                await _uow.CommitTransactionAsync(ct);
            }
            catch (Exception ex)
            {
                await _uow.RollbackTransactionAsync(ct);
                Console.WriteLine($"[Google registration error]: {ex.Message}");
                throw;
            }
        }
        else
        {
            // User đã tồn tại
            if (!user.IsActive)
            {
                return LoginResponse.CreateFailure("Tài khoản đã bị khóa.", "ACCOUNT_LOCKED");
            }

            bool updated = false;

            // Link Google account nếu chưa link
            var hasLink = await _users.HasExternalLoginAsync(user.Id, "GOOGLE", ct);
            if (!hasLink)
            {
                var extLogin = new UserExternalLogin
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    Provider = "GOOGLE",
                    ProviderUserId = providerUserId,
                    Email = email
                };
                await _users.AddExternalLoginAsync(extLogin, ct);
                updated = true;
            }

            // Cập nhật avatar/name nếu cần
            if (string.IsNullOrWhiteSpace(user.AvatarUrl) && !string.IsNullOrWhiteSpace(payload.Picture))
            {
                user.AvatarUrl = payload.Picture;
                updated = true;
            }
            if (string.IsNullOrWhiteSpace(user.FullName) && !string.IsNullOrWhiteSpace(payload.Name))
            {
                user.FullName = payload.Name.Trim();
                updated = true;
            }

            user.LastLoginAt = DateTimeOffset.UtcNow;
            updated = true;

            if (updated)
            {
                await _users.SaveChangesAsync(ct);
            }
        }

        var roles = await _users.GetUserRolesAsync(user.Id, ct);
        var (token, expiresAt) = _jwt.CreateAccessToken(user, roles);

        var authResponse = new AuthResponse(token, expiresAt, user.Id.ToString(), roles);
        return LoginResponse.CreateSuccess(authResponse);
    }




    //Change Password
    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest req, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(userId, ct) ?? throw new InvalidOperationException("Tài khoản không tồn tại.");
        if (!_hasher.Verify(req.CurrentPassword, user.PasswordHash))
        {
            throw new InvalidOperationException("Mật khẩu hiện tại không đúng.");
        }
        user.PasswordHash = _hasher.HashPassword(req.NewPassword);
        await _users.SaveChangesAsync(ct);
    }

    public async Task ForgotPasswordRequestOtpAsync(ForgotPasswordRequestOtp req, CancellationToken ct)
    {
        var user = await _users.FindByPhoneOrEmailAsync(Normalize(req.PhoneOrEmail), ct)
            ?? throw new InvalidOperationException("User không tồn tại.");

        await CreateAndStoreOtpAsync(user, "RESET_PASSWORD", ct);
        await _otps.SaveChangesAsync(ct);
    }

    public async Task ForgotPasswordConfirmAsync(ForgotPasswordConfirm req, CancellationToken ct)
    {
        var user = await _users.FindByPhoneOrEmailAsync(Normalize(req.PhoneOrEmail), ct)
            ?? throw new InvalidOperationException("User không tồn tại.");

        var otp = await _otps.GetLatestValidAsync(user.Id, "RESET_PASSWORD", DateTimeOffset.UtcNow, ct)
            ?? throw new InvalidOperationException("OTP không hợp lệ hoặc đã hết hạn.");

        if (otp.AttemptCount >= 5)
            throw new InvalidOperationException("OTP bị khóa do nhập sai quá nhiều lần.");

        if (!_hasher.Verify(req.Code, otp.CodeHash))
        {
            otp.AttemptCount += 1;
            await _otps.SaveChangesAsync(ct);
            throw new InvalidOperationException("OTP không đúng.");
        }

        otp.VerifiedAt = DateTimeOffset.UtcNow;
        user.PasswordHash = _hasher.HashPassword(req.NewPassword);

        await _users.SaveChangesAsync(ct);
        await _otps.SaveChangesAsync(ct);
    }
    private async Task CreateAndStoreOtpAsync(User user, string purpose, CancellationToken ct)
    {
        var code = Random.Shared.Next(100000, 999999).ToString();
        var otp = new OtpRequest
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Purpose = purpose,
            CodeHash = _hasher.HashPassword(code),
            ExpiredAt = DateTimeOffset.UtcNow.AddMinutes(5),
            AttemptCount = 0
        };

        await _otps.AddAsync(otp, ct);



        //Send OTP via Email
        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            var subject = "";
            if (purpose == "VERIFY_EMAIL_CHANGE")
            {
                subject = "OTP xác thực đổi email";
            }
            else if (purpose == "VERIFY_INFO_CHANGE")
            {
                subject = "OTP xác thực đổi thông tin";
            }
            else if (purpose == "RESET_PASSWORD")
            {
                subject = "OTP đặt lại mật khẩu";
            }
            else if (purpose == "REGISTER")
            {
                subject = "OTP xác thực tài khoản";
            }
            var html = $@"
            <div style='font-family:Arial'>
              <h2>Smart Charging OTP</h2>
              <p>Mã OTP của bạn là:</p>
              <div style='font-size:28px;font-weight:bold;letter-spacing:3px'>{code}</div>
              <p>Mã có hiệu lực trong <b>5 phút</b>.</p>
            </div>";


            await _email.SendAsync(user.Email, subject, html, ct);
        }
        //log OTP 
        Console.WriteLine($"[DEV OTP] {purpose} for {(user.Phone ?? user.Email)}: {code}");
    }


    public async Task RequestEmailChangeOtpAsync(User user, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(user.PendingEmail))
            throw new InvalidOperationException("Không có email chờ xác thực.");

        await CreateAndStoreOtpAsync(user, "VERIFY_EMAIL_CHANGE", ct);
        await _otps.SaveChangesAsync(ct);
    }

    public async Task VerifyEmailChangeAsync(Guid userId, string code, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(userId, ct)
            ?? throw new InvalidOperationException("User không tồn tại.");

        if (string.IsNullOrWhiteSpace(user.PendingEmail))
            throw new InvalidOperationException("Không có email chờ xác thực.");

        var otp = await _otps.GetLatestValidAsync(
            user.Id, "VERIFY_EMAIL_CHANGE", DateTimeOffset.UtcNow, ct)
            ?? throw new InvalidOperationException("OTP không hợp lệ.");

        if (!_hasher.Verify(code, otp.CodeHash))
            throw new InvalidOperationException("OTP không đúng.");

        otp.VerifiedAt = DateTimeOffset.UtcNow;

        // ✅ COMMIT EMAIL
        user.Email = user.PendingEmail.Trim();
        user.PendingEmail = null;
        user.IsVerified = true;

        await _users.SaveChangesAsync(ct);
        await _otps.SaveChangesAsync(ct);
    }


    public async Task RequestPhoneChangeOtpAsync(User user, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
            throw new InvalidOperationException("Không có email để gửi OTP.");

        if (string.IsNullOrWhiteSpace(user.PendingPhone))
            throw new InvalidOperationException("Không có số điện thoại chờ xác thực.");

        await CreateAndStoreOtpAsync(user, "VERIFY_INFO_CHANGE", ct);
        await _otps.SaveChangesAsync(ct);
    }

    public async Task VerifyPhoneChangeAsync(Guid userId, string code, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(userId, ct)
            ?? throw new InvalidOperationException("User không tồn tại.");

        if (string.IsNullOrWhiteSpace(user.PendingPhone))
            throw new InvalidOperationException("Không có số điện thoại chờ xác thực.");

        var otp = await _otps.GetLatestValidAsync(user.Id, "VERIFY_INFO_CHANGE", DateTimeOffset.UtcNow, ct)
            ?? throw new InvalidOperationException("OTP không hợp lệ hoặc đã hết hạn.");

        if (otp.AttemptCount >= 5)
            throw new InvalidOperationException("OTP bị khóa do nhập sai quá nhiều lần.");

        if (!_hasher.Verify(code, otp.CodeHash))
        {
            otp.AttemptCount += 1;
            await _otps.SaveChangesAsync(ct);
            throw new InvalidOperationException("OTP không đúng.");
        }

        otp.VerifiedAt = DateTimeOffset.UtcNow;

        // ✅ commit phone
        user.Phone = user.PendingPhone.Trim();
        user.PendingPhone = null;

        await _users.SaveChangesAsync(ct);
        await _otps.SaveChangesAsync(ct);
    }

}



