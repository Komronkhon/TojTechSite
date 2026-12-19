using TojTech.Web.Models;

namespace TojTech.Web.Repositories;

/// <summary>Доступ к таблице категорий.</summary>
public interface ICategoryRepository
{
    Task<List<Category>> GetAllAsync();
    Task<Dictionary<int, int>> GetProductCountsAsync();
    Task<Category?> GetByIdAsync(int id);
    Task<Category?> GetBySlugAsync(string slug);
    Task<bool> SlugExistsAsync(string slug, int? exceptCategoryId);
    Task<bool> HasProductsAsync(int categoryId);
    void Add(Category category);
    void Remove(Category category);
}
