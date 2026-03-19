using Ecommerce.Common;
using Ecommerce.Data;
using Ecommerce.DTOs.Auth;
using Ecommerce.DTOs.Common;
using Ecommerce.Models;
using Ecommerce.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Ecommerce.Services.Implementation;

public class AuthServiceImpl : IAuthService
{
    private readonly EcommerceDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;

    public AuthServiceImpl(
        EcommerceDbContext dbContext,
        IJwtTokenService jwtTokenService,
        IEmailService emailService,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _emailService = emailService;
        _configuration = configuration;
    }

    public async Task<ResponseDto<LoginResponseDto>> LoginAsync(LoginRequestDto request)
    {
        try
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);
            if (user is null)
            {
                return ResponseDto<LoginResponseDto>.Failure("The email address you entered isn't connected to an account.");
            }

            if (!user.IsVerified)
            {
                return ResponseDto<LoginResponseDto>.Failure("Your email address has not been verified. Please verify your email first.");
            }

            if (!VerifyPassword(request.Password, user.PasswordHash))
            {
                return ResponseDto<LoginResponseDto>.Failure("Invalid email or password");
            }

            var roles = new List<string> { user.UserRole };
            var accessToken = _jwtTokenService.GenerateAccessToken(user.UserId.ToString(), user.Email, roles);
            var refreshToken = _jwtTokenService.GenerateRefreshToken();
            await _jwtTokenService.SaveRefreshTokenAsync(user.UserId.ToString(), refreshToken);

            var response = new LoginResponseDto
            {
                Token = accessToken,
                RefreshToken = refreshToken,
                User = MapToUserDto(user)
            };

            return ResponseDto<LoginResponseDto>.Success(response, "Log in successful");
        }
        catch (Exception ex)
        {
            return ResponseDto<LoginResponseDto>.Failure($"Log in failed: {ex.Message}");
        }
    }

    public async Task<ResponseDto<UserDto>> RegisterAsync(RegisterRequestDto request)
    {
        try
        {
            var role = request.Role?.Trim();
            if (role != AppRoles.Seller && role != AppRoles.Customer)
            {
                return ResponseDto<UserDto>.Failure($"Role must be '{AppRoles.Seller}' or '{AppRoles.Customer}'.");
            }

            var existingUser = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (existingUser != null)
                return ResponseDto<UserDto>.Failure("User with this email already exists");

            var existingUsername = await _dbContext.Users.FirstOrDefaultAsync(u => u.UserName == request.Email);
            if (existingUsername != null)
                return ResponseDto<UserDto>.Failure("Username already exists");

            if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
            {
                var existingPhone = await _dbContext.Users.FirstOrDefaultAsync(u => u.PhoneNumber == request.PhoneNumber);
                if (existingPhone != null) return ResponseDto<UserDto>.Failure("Phone number already exists");
            }

            var nameParts = request.FullName.Trim().Split(' ', 2);
            var firstName = nameParts.Length > 0 ? nameParts[0] : request.FullName;
            var lastName = nameParts.Length > 1 ? nameParts[1] : "";

            var user = new User
            {
                UserId = Guid.NewGuid(),
                UserName = request.Email,
                Email = request.Email,
                FirstName = firstName,
                LastName = lastName,
                PhoneNumber = request.PhoneNumber,
                PasswordHash = HashPassword(request.Password),
                UserRole = role,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                IsVerified = false,
            };

            user.VerificationToken = GenerateOtpCode();
            user.VerificationTokenExpiry = DateTime.UtcNow.AddMinutes(5);

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();

            await _emailService.SendEmailAsync(user.Email, "Verify your account",
                $"Your OTP is: {user.VerificationToken}. It expires in 5 minutes.");

            var emailUser = _configuration["EmailSettings:Username"] ?? string.Empty;
            var emailPass = _configuration["EmailSettings:Password"] ?? string.Empty;
            var isEmailConfigured = !(string.IsNullOrWhiteSpace(emailUser)
                                     || string.IsNullOrWhiteSpace(emailPass)
                                     || emailUser.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
                                     || emailPass.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
                                     || emailPass.StartsWith("${", StringComparison.OrdinalIgnoreCase));

            var msg = isEmailConfigured
                ? "User registered successfully. Check your email to verify."
                : $"User registered (DEV). OTP: {user.VerificationToken}";

            return ResponseDto<UserDto>.Success(MapToUserDto(user), msg);
        }
        catch (Exception ex)
        {
            return ResponseDto<UserDto>.Failure($"Registration failed: {ex.Message}");
        }
    }

    public async Task<ResponseDto<string>> VerifyEmailAsync(VerifyEmailDto request)
    {
        try
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u =>
                u.Email == request.Email && u.VerificationToken == request.Otp && u.IsActive);

            if (user == null) return ResponseDto<string>.Failure("Invalid OTP or email");
            if (user.VerificationTokenExpiry < DateTime.UtcNow) return ResponseDto<string>.Failure("OTP expired. Please request a new one.");

            user.IsVerified = true;
            user.VerificationToken = null;
            user.VerificationTokenExpiry = null;
            user.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
            return ResponseDto<string>.Success(string.Empty, "Email verified successfully");
        }
        catch (Exception ex)
        {
            return ResponseDto<string>.Failure($"Email verification failed: {ex.Message}");
        }
    }

    public async Task<ResponseDto<string>> ResendOtpAsync(string email)
    {
        try
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
            if (user == null) return ResponseDto<string>.Failure("User not found");
            if (user.IsVerified) return ResponseDto<string>.Failure("Email already verified");

            user.VerificationToken = GenerateOtpCode();
            user.VerificationTokenExpiry = DateTime.UtcNow.AddMinutes(5);
            user.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();

            await _emailService.SendEmailAsync(user.Email, "Resend OTP",
                $"Your new OTP is: {user.VerificationToken}. It expires in 5 minutes.");

            return ResponseDto<string>.Success(string.Empty, "OTP resent successfully");
        }
        catch (Exception ex)
        {
            return ResponseDto<string>.Failure($"Resend OTP failed: {ex.Message}");
        }
    }

    public async Task<ResponseDto<string>> ForgotPasswordAsync(ForgotPasswordDto request)
    {
        try
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);
            if (user == null) return ResponseDto<string>.Failure("User not found");

            user.ResetToken = GenerateOtpCode();
            user.ResetTokenExpiry = DateTime.UtcNow.AddMinutes(15);
            user.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();

            await _emailService.SendEmailAsync(user.Email, "Reset password",
                $"Your password reset OTP is: {user.ResetToken}. It expires in 15 minutes.");

            return ResponseDto<string>.Success(string.Empty, "Reset password OTP sent successfully");
        }
        catch (Exception ex)
        {
            return ResponseDto<string>.Failure($"Forgot password failed: {ex.Message}");
        }
    }

    public async Task<ResponseDto<string>> ResetPasswordAsync(ResetPasswordDto request)
    {
        try
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u =>
                u.Email == request.Email && u.ResetToken == request.Otp && u.IsActive);

            if (user == null) return ResponseDto<string>.Failure("Invalid OTP or email");
            if (user.ResetTokenExpiry < DateTime.UtcNow) return ResponseDto<string>.Failure("Reset token expired. Please request again.");

            user.PasswordHash = HashPassword(request.NewPassword);
            user.ResetToken = null;
            user.ResetTokenExpiry = null;
            user.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
            return ResponseDto<string>.Success(string.Empty, "Password reset successfully");
        }
        catch (Exception ex)
        {
            return ResponseDto<string>.Failure($"Reset password failed: {ex.Message}");
        }
    }

    public async Task<ResponseDto<string>> LogoutAsync(string userId)
    {
        try
        {
            await _jwtTokenService.RevokeRefreshTokenAsync(userId);
            return ResponseDto<string>.Success(string.Empty, "Logout successful");
        }
        catch (Exception ex)
        {
            return ResponseDto<string>.Failure($"Logout failed: {ex.Message}");
        }
    }

    public async Task<ResponseDto<string>> RefreshTokenAsync(string refreshToken)
    {
        try
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.RefreshToken == refreshToken && u.IsActive);
            if (user == null) return ResponseDto<string>.Failure("Invalid refresh token");

            var isValid = await _jwtTokenService.ValidateRefreshTokenAsync(user.UserId.ToString(), refreshToken);
            if (!isValid) return ResponseDto<string>.Failure("Refresh token expired or invalid");

            var roles = new List<string> { user.UserRole };
            var newAccessToken = _jwtTokenService.GenerateAccessToken(user.UserId.ToString(), user.Email, roles);
            return ResponseDto<string>.Success(newAccessToken, "Token refreshed successfully");
        }
        catch (Exception ex)
        {
            return ResponseDto<string>.Failure($"Token refresh failed: {ex.Message}");
        }
    }

    private string GenerateOtpCode() => RandomNumberGenerator.GetInt32(100000, 999999).ToString();

    private UserDto MapToUserDto(User user)
    {
        return new UserDto
        {
            Id = user.UserId.ToString(),
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            UserRole = user.UserRole,
            IsVerified = user.IsVerified,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            IsActive = user.IsActive
        };
    }

    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(hashedBytes);
    }

    private bool VerifyPassword(string password, string hashedPassword) => HashPassword(password) == hashedPassword;
}

