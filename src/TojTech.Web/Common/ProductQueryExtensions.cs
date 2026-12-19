using TojTech.Web.Models;

namespace TojTech.Web.Common;

/// <summary>
/// Правила фильтрации и сортировки каталога, записанные один раз.
/// Работают поверх IQueryable, поэтому EF Core переводит их в SQL
/// (WHERE / ORDER BY / OFFSET / LIMIT), и фильтрация идёт на стороне PostgreSQL.
/// </summary>
public static class ProductQueryExtensions
{
    public static IQueryable<Product> ApplyFilter(this IQueryable<Product> query, ProductFilter filter)
    {
        if (!filter.IncludeInactive)
            query = query.Where(p => p.IsActive);

        if (!string.IsNullOrEmpty(filter.Search))
        {
            var term = filter.Search.ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                (p.NameEn != null && p.NameEn.ToLower().Contains(term)) ||
                (p.NameTg != null && p.NameTg.ToLower().Contains(term)) ||
                p.Sku.ToLower().Contains(term) ||
                (p.Brand != null && p.Brand.Name.ToLower().Contains(term)));
        }

        if (!string.IsNullOrEmpty(filter.Category))
            query = query.Where(p => p.Category != null && p.Category.Slug == filter.Category);

        if (filter.BrandIds.Count > 0)
            query = query.Where(p => filter.BrandIds.Contains(p.BrandId));

        if (filter.MinPrice.HasValue)
            query = query.Where(p => p.Price >= filter.MinPrice.Value);

        if (filter.MaxPrice.HasValue)
            query = query.Where(p => p.Price <= filter.MaxPrice.Value);

        if (filter.OnlyInStock)
            query = query.Where(p => p.Stock > 0);

        return query;
    }

    public static IQueryable<Product> ApplySort(this IQueryable<Product> query, ProductSort sort) =>
        sort switch
        {
            ProductSort.PriceAsc => query.OrderBy(p => p.Price).ThenBy(p => p.Id),
            ProductSort.PriceDesc => query.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            ProductSort.NameAsc => query.OrderBy(p => p.Name).ThenBy(p => p.Id),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };

    public static IQueryable<Product> ApplyPage(this IQueryable<Product> query, int page, int pageSize) =>
        query.Skip((page - 1) * pageSize).Take(pageSize);
}
