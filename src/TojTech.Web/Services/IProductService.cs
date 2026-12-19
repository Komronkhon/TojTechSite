using TojTech.Web.Common;
using TojTech.Web.Models;
using TojTech.Web.ViewModels;

namespace TojTech.Web.Services;

/// <summary>Управление товарами в админ-панели.</summary>
public interface IProductService
{
    Task<PagedResult<Product>> GetPagedAsync(ProductFilter filter);
    Task<ProductEditViewModel> CreateFormAsync();
    Task<ProductEditViewModel?> EditFormAsync(int id);
    Task FillListsAsync(ProductEditViewModel form);
    Task<ServiceResult<Product>> CreateAsync(ProductEditViewModel form);
    Task<ServiceResult> UpdateAsync(ProductEditViewModel form);
    Task<Product?> GetAsync(int id);
    Task<ServiceResult<string>> DeleteAsync(int id);
}
