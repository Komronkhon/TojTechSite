using Microsoft.AspNetCore.Mvc.Rendering;
using TojTech.Web.Common;
using TojTech.Web.Models;
using TojTech.Web.Repositories;
using TojTech.Web.ViewModels;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Services;

/// <summary>Добавление, изменение и удаление товаров.</summary>
public class ProductService : IProductService
{
    private const string DefaultImage = "/images/products/default.svg";

    private readonly IProductRepository _products;
    private readonly ICategoryRepository _categories;
    private readonly IBrandRepository _brands;
    private readonly IImageStorage _images;
    private readonly IUnitOfWork _unitOfWork;

    public ProductService(IProductRepository products, ICategoryRepository categories, IBrandRepository brands,
                          IImageStorage images, IUnitOfWork unitOfWork)
    {
        _products = products;
        _categories = categories;
        _brands = brands;
        _images = images;
        _unitOfWork = unitOfWork;
    }

    public Task<PagedResult<Product>> GetPagedAsync(ProductFilter filter)
    {
        filter.Normalize();
        filter.IncludeInactive = true;
        filter.PageSize = 15;
        return _products.SearchAsync(filter);
    }

    public async Task<ProductEditViewModel> CreateFormAsync()
    {
        var form = new ProductEditViewModel { IsActive = true };
        await FillListsAsync(form);
        return form;
    }

    public async Task<ProductEditViewModel?> EditFormAsync(int id)
    {
        var product = await _products.GetByIdAsync(id);
        if (product is null)
            return null;

        var form = new ProductEditViewModel
        {
            Id = product.Id,
            Version = product.Version,
            Name = product.Name,
            NameEn = product.NameEn,
            NameTg = product.NameTg,
            Sku = product.Sku,
            CategoryId = product.CategoryId,
            BrandId = product.BrandId,
            Price = product.Price,
            OldPrice = product.OldPrice,
            Stock = product.Stock,
            Description = product.Description,
            Specifications = product.Specifications,
            IsFeatured = product.IsFeatured,
            IsActive = product.IsActive,
            ImageUrl = product.ImageUrl
        };
        await FillListsAsync(form);
        return form;
    }

    public async Task FillListsAsync(ProductEditViewModel form)
    {
        form.Categories = (await _categories.GetAllAsync())
            .Select(c => new SelectListItem(TrContent(c.Name), c.Id.ToString(), c.Id == form.CategoryId));
        form.Brands = (await _brands.GetAllAsync())
            .Select(b => new SelectListItem(b.Name, b.Id.ToString(), b.Id == form.BrandId));
    }

    private async Task<List<string>> ValidateAsync(ProductEditViewModel form)
    {
        var errors = new List<string>();
        if (await _categories.GetByIdAsync(form.CategoryId) is null)
            errors.Add(Tr("Выбранная категория не существует."));
        if (await _brands.GetByIdAsync(form.BrandId) is null)
            errors.Add(Tr("Выбранный бренд не существует."));
        if (await _products.SkuExistsAsync(form.Sku.Trim().ToUpperInvariant(), form.Id))
            errors.Add(Tr("Товар с таким артикулом уже существует."));
        if (form.OldPrice.HasValue && form.OldPrice > 0 && form.OldPrice <= form.Price)
            errors.Add(Tr("Старая цена должна быть больше текущей (или оставьте поле пустым)."));
        return errors;
    }

    private static void Map(ProductEditViewModel form, Product product)
    {
        product.Name = form.Name.Trim();
        product.NameEn = string.IsNullOrWhiteSpace(form.NameEn) ? null : form.NameEn.Trim();
        product.NameTg = string.IsNullOrWhiteSpace(form.NameTg) ? null : form.NameTg.Trim();
        product.Sku = form.Sku.Trim().ToUpperInvariant();
        product.CategoryId = form.CategoryId;
        product.BrandId = form.BrandId;
        product.Price = form.Price;
        product.OldPrice = form.OldPrice is > 0 ? form.OldPrice : null;
        product.Stock = form.Stock;
        product.Description = form.Description?.Trim();
        product.Specifications = form.Specifications?.Replace("\r", "").Trim();
        product.IsFeatured = form.IsFeatured;
        product.IsActive = form.IsActive;
    }

    public async Task<ServiceResult<Product>> CreateAsync(ProductEditViewModel form)
    {
        var errors = await ValidateAsync(form);
        if (errors.Count > 0)
            return ServiceResult<Product>.Failure(errors.ToArray());

        var product = new Product { CreatedAt = DateTime.UtcNow };
        Map(form, product);

        if (form.Image is not null)
        {
            var saved = await _images.SaveAsync(form.Image);
            if (!saved.Succeeded)
                return ServiceResult<Product>.Failure(saved.Errors.ToArray());
            product.ImageUrl = saved.Value;
        }
        else
        {
            var category = await _categories.GetByIdAsync(form.CategoryId);
            product.ImageUrl = category is null ? DefaultImage : $"/images/products/{category.Slug}.svg";
        }

        _products.Add(product);
        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (DuplicateException)
        {
            _images.Delete(product.ImageUrl);
            return ServiceResult<Product>.Failure(Tr("Товар с таким артикулом уже существует."));
        }
        return ServiceResult<Product>.Success(product);
    }

    public async Task<ServiceResult> UpdateAsync(ProductEditViewModel form)
    {
        if (form.Id is null)
            return ServiceResult.Failure(Tr("Не указан товар."));

        var product = await _products.GetByIdAsync(form.Id.Value);
        if (product is null)
            return ServiceResult.Failure(Tr("Товар не найден."));
        // Иначе сохранение старой формы вернуло бы на склад уже проданные товары
        if (form.Version != product.Version)
            return ServiceResult.Failure(Tr("Товар изменился, пока форма была открыта (например, его купили). Откройте форму заново."));

        var errors = await ValidateAsync(form);
        if (errors.Count > 0)
            return ServiceResult.Failure(errors.ToArray());

        Map(form, product);

        var oldImage = product.ImageUrl;
        if (form.Image is not null)
        {
            var saved = await _images.SaveAsync(form.Image);
            if (!saved.Succeeded)
                return ServiceResult.Failure(saved.Errors.ToArray());
            product.ImageUrl = saved.Value;
        }

        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is ConcurrencyException or DuplicateException)
        {
            if (form.Image is not null)
                _images.Delete(product.ImageUrl);
            return ServiceResult.Failure(ex.Message);
        }
        // Старую фотографию удаляем только после успешного сохранения
        if (form.Image is not null)
            _images.Delete(oldImage);
        return ServiceResult.Success();
    }

    public Task<Product?> GetAsync(int id) => _products.GetByIdAsync(id);

    /// <summary>
    /// Товар, который уже есть в заказах, физически не удаляется (иначе сломается история заказов),
    /// а только скрывается. Возвращает сообщение о том, что именно было сделано.
    /// </summary>
    public async Task<ServiceResult<string>> DeleteAsync(int id)
    {
        var product = await _products.GetByIdAsync(id);
        if (product is null)
            return ServiceResult<string>.Failure(Tr("Товар не найден."));

        if (await _products.HasOrdersAsync(id))
        {
            product.IsActive = false;
            await _unitOfWork.SaveChangesAsync();
            return ServiceResult<string>.Success(Tr("Товар «{0}» есть в заказах, поэтому он скрыт из каталога, а не удалён.", product.DisplayName));
        }

        _products.Remove(product);
        await _unitOfWork.SaveChangesAsync();
        _images.Delete(product.ImageUrl);
        return ServiceResult<string>.Success(Tr("Товар «{0}» удалён.", product.DisplayName));
    }
}
