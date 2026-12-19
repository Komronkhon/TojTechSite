using System.Text.RegularExpressions;
using TojTech.Web.Common;
using TojTech.Web.Models;
using TojTech.Web.Repositories;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Services;

/// <summary>Добавление, изменение и удаление категорий и брендов.</summary>
public class DirectoryService : IDirectoryService
{
    private readonly ICategoryRepository _categories;
    private readonly IBrandRepository _brands;
    private readonly IUnitOfWork _unitOfWork;

    public DirectoryService(ICategoryRepository categories, IBrandRepository brands, IUnitOfWork unitOfWork)
    {
        _categories = categories;
        _brands = brands;
        _unitOfWork = unitOfWork;
    }

    // ---------- Категории ----------

    public Task<List<Category>> GetCategoriesAsync() => _categories.GetAllAsync();

    public Task<Dictionary<int, int>> GetCategoryCountsAsync() => _categories.GetProductCountsAsync();

    public Task<Category?> GetCategoryAsync(int id) => _categories.GetByIdAsync(id);

    public async Task<ServiceResult> SaveCategoryAsync(Category form)
    {
        var slug = form.Slug.Trim().ToLowerInvariant();
        if (!Regex.IsMatch(slug, "^[a-z0-9-]+$"))
            return ServiceResult.Failure(Tr("Адрес (slug) может содержать только латинские буквы, цифры и дефис."));

        int? exceptId = form.Id == 0 ? null : form.Id;
        if (await _categories.SlugExistsAsync(slug, exceptId))
            return ServiceResult.Failure(Tr("Категория с таким адресом уже существует."));

        Category category;
        if (form.Id == 0)
        {
            category = new Category();
            _categories.Add(category);
        }
        else
        {
            var existing = await _categories.GetByIdAsync(form.Id);
            if (existing is null)
                return ServiceResult.Failure(Tr("Категория не найдена."));
            category = existing;
        }

        category.Name = form.Name.Trim();
        category.Slug = slug;
        category.Description = form.Description?.Trim();
        category.Icon = string.IsNullOrWhiteSpace(form.Icon) ? "bi-box" : form.Icon.Trim();

        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (DuplicateException ex)
        {
            return ServiceResult.Failure(ex.Message);
        }
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteCategoryAsync(int id)
    {
        var category = await _categories.GetByIdAsync(id);
        if (category is null)
            return ServiceResult.Failure(Tr("Категория не найдена."));
        if (await _categories.HasProductsAsync(id))
            return ServiceResult.Failure(Tr("В категории есть товары. Сначала перенесите или удалите их."));

        _categories.Remove(category);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // ---------- Бренды ----------

    public Task<List<Brand>> GetBrandsAsync() => _brands.GetAllAsync();

    public Task<Brand?> GetBrandAsync(int id) => _brands.GetByIdAsync(id);

    public async Task<ServiceResult> SaveBrandAsync(Brand form)
    {
        var name = form.Name.Trim();
        int? exceptId = form.Id == 0 ? null : form.Id;
        if (await _brands.NameExistsAsync(name, exceptId))
            return ServiceResult.Failure(Tr("Бренд с таким названием уже существует."));

        Brand brand;
        if (form.Id == 0)
        {
            brand = new Brand();
            _brands.Add(brand);
        }
        else
        {
            var existing = await _brands.GetByIdAsync(form.Id);
            if (existing is null)
                return ServiceResult.Failure(Tr("Бренд не найден."));
            brand = existing;
        }

        brand.Name = name;
        brand.Country = form.Country?.Trim();

        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (DuplicateException ex)
        {
            return ServiceResult.Failure(ex.Message);
        }
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteBrandAsync(int id)
    {
        var brand = await _brands.GetByIdAsync(id);
        if (brand is null)
            return ServiceResult.Failure(Tr("Бренд не найден."));
        if (await _brands.HasProductsAsync(id))
            return ServiceResult.Failure(Tr("У бренда есть товары. Сначала перенесите или удалите их."));

        _brands.Remove(brand);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
