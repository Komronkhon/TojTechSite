using Microsoft.EntityFrameworkCore;
using TojTech.Web.Common;
using TojTech.Web.Models;
using TojTech.Web.Repositories;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Data;

/// <summary>Репозиторий товаров на EF Core + PostgreSQL.</summary>
public class EfProductRepository : IProductRepository
{
    private readonly AppDbContext _db;

    public EfProductRepository(AppDbContext db) => _db = db;

    private IQueryable<Product> WithDetails() =>
        _db.Products.Include(p => p.Category).Include(p => p.Brand);

    public async Task<PagedResult<Product>> SearchAsync(ProductFilter filter)
    {
        var query = WithDetails().AsNoTracking().ApplyFilter(filter);
        var total = await query.CountAsync();
        var items = await query.ApplySort(filter.Sort)
                               .ApplyPage(filter.Page, filter.PageSize)
                               .ToListAsync();

        return new PagedResult<Product>
        {
            Items = items,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = total
        };
    }

    public Task<Product?> GetByIdAsync(int id) =>
        WithDetails().FirstOrDefaultAsync(p => p.Id == id);

    public Task<List<Product>> GetByIdsAsync(IReadOnlyCollection<int> ids) =>
        WithDetails().Where(p => ids.Contains(p.Id)).ToListAsync();

    public Task<List<Product>> GetFeaturedAsync(int count) =>
        WithDetails().AsNoTracking()
            .Where(p => p.IsActive && p.IsFeatured)
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync();

    public Task<List<Product>> GetNewestAsync(int count) =>
        WithDetails().AsNoTracking()
            .Where(p => p.IsActive)
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync();

    public Task<List<Product>> GetSimilarAsync(Product product, int count) =>
        WithDetails().AsNoTracking()
            .Where(p => p.IsActive && p.CategoryId == product.CategoryId && p.Id != product.Id)
            .OrderBy(p => Math.Abs(p.Price - product.Price))
            .Take(count)
            .ToListAsync();

    public Task<bool> SkuExistsAsync(string sku, int? exceptProductId) =>
        _db.Products.AnyAsync(p => p.Sku == sku && p.Id != exceptProductId);

    public Task<bool> HasOrdersAsync(int productId) =>
        _db.OrderItems.AnyAsync(i => i.ProductId == productId);

    public Task<int> CountAsync() => _db.Products.CountAsync();

    public Task<int> CountLowStockAsync(int threshold) =>
        _db.Products.CountAsync(p => p.IsActive && p.Stock <= threshold);

    public void Add(Product product) => _db.Products.Add(product);

    public void Remove(Product product) => _db.Products.Remove(product);
}

/// <summary>Репозиторий категорий на EF Core.</summary>
public class EfCategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _db;

    public EfCategoryRepository(AppDbContext db) => _db = db;

    public Task<List<Category>> GetAllAsync() =>
        _db.Categories.AsNoTracking().OrderBy(c => c.Id).ToListAsync();

    public Task<Dictionary<int, int>> GetProductCountsAsync() =>
        _db.Products.Where(p => p.IsActive)
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

    public Task<Category?> GetByIdAsync(int id) =>
        _db.Categories.FirstOrDefaultAsync(c => c.Id == id);

    public Task<Category?> GetBySlugAsync(string slug) =>
        _db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Slug == slug);

    public Task<bool> SlugExistsAsync(string slug, int? exceptCategoryId) =>
        _db.Categories.AnyAsync(c => c.Slug == slug && c.Id != exceptCategoryId);

    public Task<bool> HasProductsAsync(int categoryId) =>
        _db.Products.AnyAsync(p => p.CategoryId == categoryId);

    public void Add(Category category) => _db.Categories.Add(category);

    public void Remove(Category category) => _db.Categories.Remove(category);
}

/// <summary>Репозиторий брендов на EF Core.</summary>
public class EfBrandRepository : IBrandRepository
{
    private readonly AppDbContext _db;

    public EfBrandRepository(AppDbContext db) => _db = db;

    public Task<List<Brand>> GetAllAsync() =>
        _db.Brands.AsNoTracking().OrderBy(b => b.Name).ToListAsync();

    public Task<Brand?> GetByIdAsync(int id) =>
        _db.Brands.FirstOrDefaultAsync(b => b.Id == id);

    public Task<bool> NameExistsAsync(string name, int? exceptBrandId) =>
        _db.Brands.AnyAsync(b => b.Name.ToLower() == name.ToLower() && b.Id != exceptBrandId);

    public Task<bool> HasProductsAsync(int brandId) =>
        _db.Products.AnyAsync(p => p.BrandId == brandId);

    public void Add(Brand brand) => _db.Brands.Add(brand);

    public void Remove(Brand brand) => _db.Brands.Remove(brand);
}

/// <summary>Репозиторий заказов на EF Core.</summary>
public class EfOrderRepository : IOrderRepository
{
    private readonly AppDbContext _db;

    public EfOrderRepository(AppDbContext db) => _db = db;

    public Task<Order?> GetByIdAsync(int id) =>
        _db.Orders.Include(o => o.Items).Include(o => o.User)
            .FirstOrDefaultAsync(o => o.Id == id);

    public Task<List<Order>> GetByUserAsync(int userId) =>
        _db.Orders.AsNoTracking().Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

    public async Task<PagedResult<Order>> GetPagedAsync(OrderStatus? status, int page, int pageSize)
    {
        var query = _db.Orders.AsNoTracking().Include(o => o.User).Include(o => o.Items).AsQueryable();
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(o => o.CreatedAt)
                               .Skip((page - 1) * pageSize)
                               .Take(pageSize)
                               .ToListAsync();

        return new PagedResult<Order> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }

    public Task<List<Order>> GetRecentAsync(int count) =>
        _db.Orders.AsNoTracking().Include(o => o.User)
            .OrderByDescending(o => o.CreatedAt)
            .Take(count)
            .ToListAsync();

    public Task<int> CountAsync(OrderStatus? status = null) =>
        status.HasValue
            ? _db.Orders.CountAsync(o => o.Status == status.Value)
            : _db.Orders.CountAsync();

    public Task<int> CountNewByUserAsync(int userId) =>
        _db.Orders.CountAsync(o => o.UserId == userId && o.Status == OrderStatus.New);

    public Task<decimal> GetRevenueAsync() =>
        _db.Orders.Where(o => o.Status != OrderStatus.Cancelled).SumAsync(o => o.Total);

    public void Add(Order order) => _db.Orders.Add(order);
}

/// <summary>Репозиторий пользователей на EF Core.</summary>
public class EfUserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public EfUserRepository(AppDbContext db) => _db = db;

    public Task<User?> GetByIdAsync(int id) =>
        _db.Users.FirstOrDefaultAsync(u => u.Id == id);

    public Task<User?> GetByEmailAsync(string email) =>
        _db.Users.FirstOrDefaultAsync(u => u.Email == email);

    public Task<bool> EmailExistsAsync(string email) =>
        _db.Users.AnyAsync(u => u.Email == email);

    public Task<List<User>> GetAllAsync() =>
        _db.Users.AsNoTracking().OrderByDescending(u => u.CreatedAt).ToListAsync();

    public Task<int> CountAsync() => _db.Users.CountAsync();

    public void Add(User user) => _db.Users.Add(user);
}

/// <summary>Единица работы: сохраняет все изменения контекста одной транзакцией.</summary>
public class EfUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public EfUnitOfWork(AppDbContext db) => _db = db;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Несохранённые изменения забываем, иначе следующий запрос к базе вернёт устаревшие остатки
            _db.ChangeTracker.Clear();
            throw new ConcurrencyException(Tr("Данные были изменены другим пользователем. Повторите действие."), ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
        {
            // Два одинаковых запроса пришли одновременно: второй отклонил уникальный индекс
            _db.ChangeTracker.Clear();
            throw new DuplicateException(Tr("Такая запись уже существует."), ex);
        }
    }
}
