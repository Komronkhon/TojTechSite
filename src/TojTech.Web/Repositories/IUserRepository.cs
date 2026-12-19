using TojTech.Web.Models;

namespace TojTech.Web.Repositories;

/// <summary>Доступ к таблице пользователей.</summary>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task<bool> EmailExistsAsync(string email);
    Task<List<User>> GetAllAsync();
    Task<int> CountAsync();
    void Add(User user);
}
