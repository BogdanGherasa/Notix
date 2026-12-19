using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Notix.Api.Exceptions.Common;
using Notix.Api.Logging;
using Notix.Api.Models.Dtos.Auth;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Interfaces;
using Notix.Api.Security.Captcha;
using Notix.Api.Services.Interfaces;

namespace Notix.Api.Services.Implementations;

public class AuthService : IAuthService
{
    private const string InvalidCredentialsMessage = "Email or password is incorrect.";

    private readonly IUserRepository userRepository;
    private readonly IActivityLogger activityLogger;
    private readonly ICaptchaVerifier captchaVerifier;
    private readonly PasswordHasher<User> passwordHasher;

    public AuthService(IUserRepository userRepository, IActivityLogger activityLogger, ICaptchaVerifier captchaVerifier)
    {
        this.userRepository = userRepository;
        this.activityLogger = activityLogger;
        this.captchaVerifier = captchaVerifier;
        this.passwordHasher = new PasswordHasher<User>();
    }

    public async Task<User> RegisterAsync(RegisterRequest request)
    {
        await EnsureCaptchaAsync(request.CaptchaToken);

        string email = request.Email.Trim().ToLowerInvariant();
        string displayName = request.DisplayName.Trim();

        Dictionary<string, string> errors = new Dictionary<string, string>();

        if (!IsValidEmail(email))
        {
            errors["email"] = "Enter a valid email address.";
        }

        if (!IsValidPassword(request.Password))
        {
            errors["password"] = "The password must have 8-100 characters, with at least one letter and one digit.";
        }

        if (displayName.Length < 2 || displayName.Length > 50)
        {
            errors["displayName"] = "The name must have 2-50 characters.";
        }

        bool roleIsValid = TryParseRole(request.Role, out UserRole role);
        if (!roleIsValid)
        {
            errors["role"] = "The role must be Buyer or Seller.";
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("The submitted data is not valid.", errors);
        }

        bool emailIsTaken = await userRepository.EmailExistsAsync(email);
        if (emailIsTaken)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        User user = new User
        {
            Email = email,
            DisplayName = displayName,
            Role = role
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        await userRepository.AddAsync(user);
        await userRepository.SaveChangesAsync();

        activityLogger.Log(ActivityAction.Register, user.Id, user.Email, "Role: " + user.Role);

        return user;
    }

    public async Task<User> LoginAsync(LoginRequest request)
    {
        await EnsureCaptchaAsync(request.CaptchaToken);

        User? user = await userRepository.GetByEmailAsync(request.Email);
        if (user == null)
        {
            activityLogger.Log(ActivityAction.LoginFailed, null, request.Email.Trim().ToLowerInvariant(), "Unknown email");
            throw new ValidationException(InvalidCredentialsMessage);
        }

        PasswordVerificationResult result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            activityLogger.Log(ActivityAction.LoginFailed, user.Id, user.Email, "Wrong password");
            throw new ValidationException(InvalidCredentialsMessage);
        }

        if (user.IsBlocked)
        {
            activityLogger.Log(ActivityAction.LoginFailed, user.Id, user.Email, "Account blocked");
            throw new ForbiddenException("Your account has been blocked.");
        }

        activityLogger.Log(ActivityAction.Login, user.Id, user.Email);
        return user;
    }

    public async Task<User> GetUserAsync(int userId)
    {
        User? user = await userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            throw new NotFoundException("User not found.");
        }

        return user;
    }

    private async Task EnsureCaptchaAsync(string? token)
    {
        bool isHuman = await captchaVerifier.VerifyAsync(token);
        if (!isHuman)
        {
            Dictionary<string, string> errors = new Dictionary<string, string>
            {
                ["captcha"] = "Please confirm you are not a robot."
            };
            throw new ValidationException("Please confirm you are not a robot.", errors);
        }
    }

    private static bool IsValidEmail(string email)
    {
        if (email.Length == 0 || email.Length > 254)
        {
            return false;
        }

        bool isParsed = MailAddress.TryCreate(email, out MailAddress? address);
        return isParsed && address!.Address == email;
    }

    private static bool IsValidPassword(string password)
    {
        if (password.Length < 8 || password.Length > 100)
        {
            return false;
        }

        bool hasLetter = false;
        bool hasDigit = false;
        foreach (char character in password)
        {
            if (char.IsLetter(character))
            {
                hasLetter = true;
            }

            if (char.IsDigit(character))
            {
                hasDigit = true;
            }
        }

        return hasLetter && hasDigit;
    }

    private static bool TryParseRole(string role, out UserRole parsedRole)
    {
        string normalized = role.Trim().ToLowerInvariant();

        if (normalized == "buyer")
        {
            parsedRole = UserRole.Buyer;
            return true;
        }

        if (normalized == "seller")
        {
            parsedRole = UserRole.Seller;
            return true;
        }

        parsedRole = default;
        return false;
    }
}
