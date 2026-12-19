using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using TojTech.Web.Common;
using TojTech.Web.Models;
using TojTech.Web.Repositories;
using TojTech.Web.ViewModels;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Services;

/// <summary>
/// Учётные записи. Пароли хешируются стандартным PasswordHasher из ASP.NET Core
/// (алгоритм PBKDF2 с солью и 100 000 итераций), сам пароль в базу не попадает.
/// </summary>
public class AccountService : IAccountService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher<User> _hasher;

    public AccountService(IUserRepository users, IUnitOfWork unitOfWork, IPasswordHasher<User> hasher)
    {
        _users = users;
        _unitOfWork = unitOfWork;
        _hasher = hasher;
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public async Task<ServiceResult<User>> RegisterAsync(RegisterViewModel form)
    {
        var email = NormalizeEmail(form.Email);
        if (await _users.EmailExistsAsync(email))
            return ServiceResult<User>.Failure(Tr("Пользователь с таким e-mail уже зарегистрирован."));

        var user = new User
        {
            FullName = form.FullName.Trim(),
            Email = email,
            Phone = InputRules.NormalizePhone(form.Phone),
            Role = UserRole.Customer,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = _hasher.HashPassword(user, form.Password);

        _users.Add(user);
        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (DuplicateException)
        {
            return ServiceResult<User>.Failure(Tr("Пользователь с таким e-mail уже зарегистрирован."));
        }
        return ServiceResult<User>.Success(user);
    }

    public async Task<ServiceResult<User>> ValidateCredentialsAsync(string email, string password)
    {
        var user = await _users.GetByEmailAsync(NormalizeEmail(email));

        // Одинаковое сообщение для «нет такого e-mail» и «неверный пароль»,
        // чтобы по ответу нельзя было подобрать список зарегистрированных адресов.
        var invalid = Tr("Неверный e-mail или пароль.");
        if (user is null)
        {
            // Тратим столько же времени, сколько на настоящую проверку: иначе по скорости
            // ответа можно узнать, какие адреса зарегистрированы
            _hasher.VerifyHashedPassword(new User(), DummyHash, password);
            return ServiceResult<User>.Failure(invalid);
        }

        var check = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (check == PasswordVerificationResult.Failed)
            return ServiceResult<User>.Failure(invalid);

        if (user.IsBlocked)
            return ServiceResult<User>.Failure(Tr("Учётная запись заблокирована. Обратитесь в магазин."));

        if (check == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _hasher.HashPassword(user, password);
            await _unitOfWork.SaveChangesAsync();
        }

        return ServiceResult<User>.Success(user);
    }

    private static readonly string DummyHash =
        new PasswordHasher<User>().HashPassword(new User(), Guid.NewGuid().ToString());

    /// <summary>Меняет пароль; все прежние входы в эту учётную запись перестают действовать.</summary>
    public async Task<ServiceResult<User>> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
    {
        var user = await _users.GetByIdAsync(userId);
        if (user is null)
            return ServiceResult<User>.Failure(Tr("Пользователь не найден."));
        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
            return ServiceResult<User>.Failure(Tr("Текущий пароль введён неверно."));

        user.PasswordHash = _hasher.HashPassword(user, newPassword);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult<User>.Success(user);
    }

    public const string StampClaim = "tojtech:stamp";

    /// <summary>Отпечаток пароля в cookie: после смены пароля старые cookie не подходят.</summary>
    public static string GetStamp(User user) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(user.PasswordHash)))[..24];

    /// <summary>Набор утверждений (claims), который будет записан в cookie аутентификации.</summary>
    public ClaimsPrincipal CreatePrincipal(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(StampClaim, GetStamp(user))
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    public Task<User?> GetByIdAsync(int userId) => _users.GetByIdAsync(userId);

    public Task<List<User>> GetAllAsync() => _users.GetAllAsync();

    public async Task<ServiceResult> SetBlockedAsync(int userId, bool blocked, int currentAdminId)
    {
        if (userId == currentAdminId)
            return ServiceResult.Failure(Tr("Нельзя заблокировать собственную учётную запись."));

        var user = await _users.GetByIdAsync(userId);
        if (user is null)
            return ServiceResult.Failure(Tr("Пользователь не найден."));

        user.IsBlocked = blocked;
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
