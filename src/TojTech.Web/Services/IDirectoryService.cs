using TojTech.Web.Common;
using TojTech.Web.Models;

namespace TojTech.Web.Services;

/// <summary>Справочники каталога: категории и бренды.</summary>
public interface IDirectoryService
{
    Task<List<Category>> GetCategoriesAsync();
    Task<Dictionary<int, int>> GetCategoryCountsAsync();
    Task<Category?> GetCategoryAsync(int id);
    Task<ServiceResult> SaveCategoryAsync(Category form);
    Task<ServiceResult> DeleteCategoryAsync(int id);

    Task<List<Brand>> GetBrandsAsync();
    Task<Brand?> GetBrandAsync(int id);
    Task<ServiceResult> SaveBrandAsync(Brand form);
    Task<ServiceResult> DeleteBrandAsync(int id);
}
