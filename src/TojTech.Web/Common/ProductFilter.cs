namespace TojTech.Web.Common;

/// <summary>Способ сортировки каталога.</summary>
public enum ProductSort
{
    Newest = 0,
    PriceAsc = 1,
    PriceDesc = 2,
    NameAsc = 3
}

/// <summary>Параметры поиска и фильтрации каталога (приходят из строки запроса).</summary>
public class ProductFilter
{
    public const int DefaultPageSize = 12;

    /// <summary>Больше страниц не бывает; граница защищает от переполнения при расчёте OFFSET.</summary>
    public const int MaxPage = 100_000;
    private const int MaxSearchLength = 100;

    public string? Search { get; set; }
    public string? Category { get; set; }
    public List<int> BrandIds { get; set; } = new();
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool OnlyInStock { get; set; }
    public ProductSort Sort { get; set; } = ProductSort.Newest;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = DefaultPageSize;

    /// <summary>Для админ-панели: показывать также скрытые товары.</summary>
    public bool IncludeInactive { get; set; }

    /// <summary>Приводит значения к допустимым границам.</summary>
    public void Normalize()
    {
        Page = Math.Clamp(Page, 1, MaxPage);
        if (PageSize is < 1 or > 100) PageSize = DefaultPageSize;
        if (MinPrice < 0) MinPrice = null;
        if (MaxPrice < 0) MaxPrice = null;
        if (MinPrice.HasValue && MaxPrice.HasValue && MinPrice > MaxPrice)
            (MinPrice, MaxPrice) = (MaxPrice, MinPrice);
        Search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();
        if (Search?.Length > MaxSearchLength) Search = Search[..MaxSearchLength];
        BrandIds = BrandIds.Distinct().Take(100).ToList();
        if (!Enum.IsDefined(Sort)) Sort = ProductSort.Newest;
    }
}
