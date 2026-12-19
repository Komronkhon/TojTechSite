using TojTech.Web.Models;

namespace TojTech.Web.Repositories;

/// <summary>Доступ к таблице брендов.</summary>
public interface IBrandRepository
{
    Task<List<Brand>> GetAllAsync();
    Task<Brand?> GetByIdAsync(int id);
    Task<bool> NameExistsAsync(string name, int? exceptBrandId);
    Task<bool> HasProductsAsync(int brandId);
    void Add(Brand brand);
    void Remove(Brand brand);
}
