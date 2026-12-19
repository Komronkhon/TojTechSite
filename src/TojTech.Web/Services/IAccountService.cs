using System.Security.Claims;
using TojTech.Web.Common;
using TojTech.Web.Models;
using TojTech.Web.ViewModels;

namespace TojTech.Web.Services;

/// <summary>Регистрация, проверка пароля и управление пользователями.</summary>
public interface IAccountService
{
    Task<ServiceResult<User>> RegisterAsync(RegisterViewModel form);
    Task<ServiceResult<User>> ValidateCredentialsAsync(string email, string password);
    ClaimsPrincipal CreatePrincipal(User user);
    Task<User?> GetByIdAsync(int userId);
    Task<List<User>> GetAllAsync();
    Task<ServiceResult> SetBlockedAsync(int userId, bool blocked, int currentAdminId);
    Task<ServiceResult<User>> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
}
