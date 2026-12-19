using Microsoft.Extensions.Options;
using TojTech.Web.Common;
using TojTech.Web.Models;
using TojTech.Web.Repositories;
using TojTech.Web.ViewModels;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Services;

/// <summary>
/// Бизнес-логика заказов. Главное правило: заказ создаётся и остатки на складе
/// уменьшаются в ОДНОЙ транзакции (один вызов SaveChangesAsync). Либо всё, либо ничего.
/// </summary>
public class OrderService : IOrderService
{
    private const int AdminPageSize = 15;

    private readonly IOrderRepository _orders;
    private readonly IProductRepository _products;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ShopSettings _settings;
    private readonly ILogger<OrderService> _logger;

    public OrderService(IOrderRepository orders, IProductRepository products, IUnitOfWork unitOfWork,
                        IOptions<ShopSettings> settings, ILogger<OrderService> logger)
    {
        _orders = orders;
        _products = products;
        _unitOfWork = unitOfWork;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<ServiceResult<Order>> PlaceOrderAsync(int userId, CheckoutViewModel form, IReadOnlyList<CartLine> lines)
    {
        // 1. Корзина не должна быть пустой
        var validLines = lines.Where(l => l.Quantity > 0).ToList();
        if (validLines.Count == 0)
            return ServiceResult<Order>.Failure(Tr("Корзина пуста."));

        // 2. Загружаем товары из БД одним запросом
        var products = (await _products.GetByIdsAsync(validLines.Select(l => l.ProductId).ToList()))
            .ToDictionary(p => p.Id);

        // 3. Проверяем каждую позицию: товар существует, активен, хватает остатка
        var errors = new List<string>();
        foreach (var line in validLines)
        {
            if (!products.TryGetValue(line.ProductId, out var product) || !product.IsActive)
                errors.Add(Tr("Один из товаров больше не продаётся."));
            else if (line.Quantity > _settings.MaxQuantityPerItem)
                errors.Add(Tr("«{0}»: не более {1} шт. в одном заказе.", product.DisplayName, _settings.MaxQuantityPerItem));
            else if (product.Stock < line.Quantity)
                errors.Add(Tr("«{0}»: на складе осталось только {1} шт.", product.DisplayName, product.Stock));
        }
        if (errors.Count > 0)
            return ServiceResult<Order>.Failure(errors.ToArray());

        // Защита от накрутки: много неподтверждённых заказов занимают весь склад
        if (await _orders.CountNewByUserAsync(userId) >= _settings.MaxNewOrdersPerUser)
            return ServiceResult<Order>.Failure(
                Tr("У вас уже {0} неподтверждённых заказов. Дождитесь звонка магазина или отмените лишние.", _settings.MaxNewOrdersPerUser));

        // Цена могла измениться, пока покупатель заполнял форму: показываем новую сумму и просим подтвердить
        var itemsTotal = validLines.Sum(l => products[l.ProductId].Price * l.Quantity);
        var total = itemsTotal + _settings.CalculateDelivery(itemsTotal);
        if (form.ExpectedTotal != total)
            return ServiceResult<Order>.Failure(
                Tr("Сумма заказа изменилась: теперь {0}. Проверьте заказ и подтвердите ещё раз.", total.ToSomoni()));

        // 4. Формируем заказ; цену и название копируем в строку заказа
        var order = new Order
        {
            UserId = userId,
            CustomerName = form.CustomerName.Trim(),
            Phone = InputRules.NormalizePhone(form.Phone),
            City = form.City.Trim(),
            Address = form.Address.Trim(),
            Comment = string.IsNullOrWhiteSpace(form.Comment) ? null : form.Comment.Trim(),
            PaymentMethod = form.PaymentMethod,
            Status = OrderStatus.New,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var line in validLines)
        {
            var product = products[line.ProductId];
            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = line.Quantity
            });

            // 5. Списываем остаток
            product.Stock -= line.Quantity;
        }

        order.DeliveryCost = _settings.CalculateDelivery(order.ItemsTotal);
        order.Total = order.ItemsTotal + order.DeliveryCost;

        // 6. Сохраняем всё одной транзакцией
        _orders.Add(order);
        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (ConcurrencyException)
        {
            return ServiceResult<Order>.Failure(
                Tr("Пока вы оформляли заказ, остаток товара изменился. Проверьте корзину и попробуйте ещё раз."));
        }

        _logger.LogInformation("Создан заказ {Number} на сумму {Total} (пользователь {UserId})",
            order.Number, order.Total, userId);
        return ServiceResult<Order>.Success(order);
    }

    public Task<List<Order>> GetUserOrdersAsync(int userId) => _orders.GetByUserAsync(userId);

    public async Task<Order?> GetUserOrderAsync(int userId, int orderId)
    {
        var order = await _orders.GetByIdAsync(orderId);
        // Покупатель видит только свои заказы
        return order?.UserId == userId ? order : null;
    }

    public async Task<ServiceResult> CancelByCustomerAsync(int userId, int orderId)
    {
        var order = await GetUserOrderAsync(userId, orderId);
        if (order is null)
            return ServiceResult.Failure(Tr("Заказ не найден."));
        if (!OrderWorkflow.CustomerCanCancel(order.Status))
            return ServiceResult.Failure(Tr("Заказ уже подтверждён — для отмены свяжитесь с магазином."));

        return await ApplyStatusAsync(order, OrderStatus.Cancelled);
    }

    public async Task<AdminOrdersViewModel> GetAdminListAsync(OrderStatus? status, int page)
    {
        page = Math.Clamp(page, 1, ProductFilter.MaxPage);
        var counts = new Dictionary<OrderStatus, int>();
        foreach (var s in Enum.GetValues<OrderStatus>())
            counts[s] = await _orders.CountAsync(s);

        return new AdminOrdersViewModel
        {
            Result = await _orders.GetPagedAsync(status, page, AdminPageSize),
            Status = status,
            StatusCounts = counts
        };
    }

    public async Task<AdminOrderDetailsViewModel?> GetAdminDetailsAsync(int orderId)
    {
        var order = await _orders.GetByIdAsync(orderId);
        return order is null
            ? null
            : new AdminOrderDetailsViewModel
            {
                Order = order,
                AllowedStatuses = OrderWorkflow.GetAllowedTransitions(order.Status)
            };
    }

    public async Task<ServiceResult> ChangeStatusAsync(int orderId, OrderStatus newStatus)
    {
        var order = await _orders.GetByIdAsync(orderId);
        if (order is null)
            return ServiceResult.Failure(Tr("Заказ не найден."));
        if (!OrderWorkflow.CanChange(order.Status, newStatus))
            return ServiceResult.Failure(
                Tr("Нельзя перевести заказ из статуса «{0}» в «{1}».", order.Status.GetDisplayName(), newStatus.GetDisplayName()));

        return await ApplyStatusAsync(order, newStatus);
    }

    /// <summary>Меняет статус; при отмене возвращает товары на склад.</summary>
    private async Task<ServiceResult> ApplyStatusAsync(Order order, OrderStatus newStatus)
    {
        if (newStatus == OrderStatus.Cancelled)
        {
            var products = (await _products.GetByIdsAsync(order.Items.Select(i => i.ProductId).ToList()))
                .ToDictionary(p => p.Id);
            foreach (var item in order.Items)
            {
                if (products.TryGetValue(item.ProductId, out var product))
                    product.Stock += item.Quantity;
            }
        }

        var oldStatus = order.Status;
        order.Status = newStatus;

        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (ConcurrencyException ex)
        {
            return ServiceResult.Failure(ex.Message);
        }

        _logger.LogInformation("Заказ {Number}: статус {Old} → {New}", order.Number, oldStatus, newStatus);
        return ServiceResult.Success();
    }
}
