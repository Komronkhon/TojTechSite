using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Common;
using TojTech.Web.Models;
using TojTech.Web.Services;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Areas.Admin.Controllers;

/// <summary>Обработка заказов.</summary>
public class OrdersController : AdminControllerBase
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders) => _orders = orders;

    public async Task<IActionResult> Index(OrderStatus? status, int page = 1) =>
        View(await _orders.GetAdminListAsync(status, page));

    public async Task<IActionResult> Details(int id)
    {
        var model = await _orders.GetAdminDetailsAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, OrderStatus status)
    {
        ShowResult(await _orders.ChangeStatusAsync(id, status), Tr("Статус заказа изменён на «{0}».", status.GetDisplayName()));
        return RedirectToAction(nameof(Details), new { id });
    }
}
