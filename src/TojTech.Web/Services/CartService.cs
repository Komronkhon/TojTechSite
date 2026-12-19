using System.Text.Json;
using Microsoft.Extensions.Options;
using TojTech.Web.Common;
using TojTech.Web.Repositories;
using TojTech.Web.ViewModels;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Services;

/// <summary>
/// Корзина хранится в сессии в виде JSON-списка {ProductId, Quantity}.
/// Цены и названия в сессии НЕ хранятся — они всегда берутся из базы,
/// поэтому покупатель видит актуальную цену и не может её подменить.
/// </summary>
public class CartService : ICartService
{
    private const string SessionKeyPrefix = "TojTech.Cart.";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IProductRepository _products;
    private readonly ShopSettings _settings;

    public CartService(IHttpContextAccessor httpContextAccessor, IProductRepository products, IOptions<ShopSettings> settings)
    {
        _httpContextAccessor = httpContextAccessor;
        _products = products;
        _settings = settings.Value;
    }

    private HttpContext Context => _httpContextAccessor.HttpContext
        ?? throw new InvalidOperationException("Корзина недоступна вне HTTP-запроса.");

    private ISession Session => Context.Session;

    /// <summary>У каждого пользователя своя корзина: следующий вошедший в этом браузере её не увидит.</summary>
    private string SessionKey => SessionKeyPrefix + Context.User.GetUserId();

    public IReadOnlyList<CartLine> GetLines()
    {
        // У гостя корзины нет
        if (Context.User.Identity?.IsAuthenticated != true)
            return new List<CartLine>();

        var json = Session.GetString(SessionKey);
        if (string.IsNullOrEmpty(json))
            return new List<CartLine>();

        try
        {
            return JsonSerializer.Deserialize<List<CartLine>>(json) ?? new List<CartLine>();
        }
        catch (JsonException)
        {
            return new List<CartLine>();
        }
    }

    private void Save(List<CartLine> lines) =>
        Session.SetString(SessionKey, JsonSerializer.Serialize(lines));

    public int GetTotalQuantity() => GetLines().Sum(l => l.Quantity);

    public int GetQuantity(int productId) =>
        GetLines().FirstOrDefault(l => l.ProductId == productId)?.Quantity ?? 0;

    /// <summary>Добавляет товар. Возвращает текст ошибки или null при успехе.</summary>
    public async Task<string?> AddAsync(int productId, int quantity)
    {
        // Верхняя граница нужна и от переполнения: 1 + 2 147 483 647 даёт отрицательное число
        var requested = Math.Max(quantity, 1);
        quantity = Math.Min(requested, _settings.MaxQuantityPerItem);

        var product = await _products.GetByIdAsync(productId);
        if (product is null || !product.IsActive)
            return Tr("Товар не найден.");
        if (product.Stock <= 0)
            return Tr("Товара нет в наличии.");

        var lines = GetLines().ToList();
        var line = lines.FirstOrDefault(l => l.ProductId == productId);
        var current = line?.Quantity ?? 0;
        var limit = Math.Min(product.Stock, _settings.MaxQuantityPerItem);

        if (current >= limit)
            return Tr("Нельзя добавить больше {0} шт. этого товара.", limit);

        var newQuantity = Math.Min(current + quantity, limit);
        if (line is null)
            lines.Add(new CartLine { ProductId = productId, Quantity = newQuantity });
        else
            line.Quantity = newQuantity;

        Save(lines);
        // Добавлено меньше, чем просили, — об этом нужно сказать
        var added = newQuantity - current;
        return added < requested ? Tr("Добавлено только {0} шт.: больше {1} шт. этого товара заказать нельзя.", added, limit) : null;
    }

    /// <summary>Меняет количество. Возвращает пояснение, если оно уменьшено до остатка, иначе null.</summary>
    public async Task<string?> UpdateAsync(int productId, int quantity)
    {
        string? message = null;
        var lines = GetLines().ToList();
        var line = lines.FirstOrDefault(l => l.ProductId == productId);
        if (line is null)
            return null;

        if (quantity <= 0)
        {
            lines.Remove(line);
        }
        else
        {
            var product = await _products.GetByIdAsync(productId);
            var limit = product is null ? 0 : Math.Min(product.Stock, _settings.MaxQuantityPerItem);
            if (limit <= 0)
                lines.Remove(line);
            else
            {
                if (quantity > limit)
                    message = Tr("Нельзя добавить больше {0} шт. этого товара.", limit);
                line.Quantity = Math.Min(quantity, limit);
            }
        }

        Save(lines);
        return message;
    }

    public void Remove(int productId)
    {
        var lines = GetLines().Where(l => l.ProductId != productId).ToList();
        Save(lines);
    }

    public void Clear() => Session.Remove(SessionKey);

    /// <summary>
    /// Собирает корзину для показа: подгружает товары из БД, убирает пропавшие,
    /// уменьшает количество до остатка на складе и считает итоги.
    /// </summary>
    public async Task<CartViewModel> GetCartAsync()
    {
        var lines = GetLines().ToList();
        var warnings = new List<string>();
        var items = new List<CartItemViewModel>();
        var changed = false;

        if (lines.Count > 0)
        {
            var products = (await _products.GetByIdsAsync(lines.Select(l => l.ProductId).ToList()))
                .ToDictionary(p => p.Id);

            foreach (var line in lines.ToList())
            {
                if (!products.TryGetValue(line.ProductId, out var product) || !product.IsActive || product.Stock <= 0)
                {
                    warnings.Add(product is null || !product.IsActive
                        ? Tr("Один из товаров больше не продаётся и удалён из корзины.")
                        : Tr("«{0}» закончился и удалён из корзины.", product.DisplayName));
                    lines.Remove(line);
                    changed = true;
                    continue;
                }

                var limit = Math.Min(product.Stock, _settings.MaxQuantityPerItem);
                if (line.Quantity > limit)
                {
                    warnings.Add(Tr("Количество «{0}» уменьшено до {1} шт. (остаток на складе).", product.DisplayName, limit));
                    line.Quantity = limit;
                    changed = true;
                }

                items.Add(new CartItemViewModel
                {
                    ProductId = product.Id,
                    Name = product.DisplayName,
                    ImageUrl = product.ImageUrl,
                    UnitPrice = product.Price,
                    Quantity = line.Quantity,
                    Stock = product.Stock
                });
            }
        }

        if (changed)
            Save(lines);

        var itemsTotal = items.Sum(i => i.LineTotal);
        return new CartViewModel
        {
            Items = items,
            Warnings = warnings,
            ItemsTotal = itemsTotal,
            DeliveryCost = _settings.CalculateDelivery(itemsTotal),
            FreeDeliveryFrom = _settings.FreeDeliveryFrom
        };
    }
}
