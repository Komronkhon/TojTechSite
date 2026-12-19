using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Common;
using TojTech.Web.Services;
using TojTech.Web.ViewModels;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Controllers;

/// <summary>Оформление заказа и личный кабинет «Мои заказы». Только для вошедших пользователей.</summary>
[Authorize]
[Route("orders")]
public class OrderController : Controller
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    private readonly IAccountService _accounts;

    public OrderController(ICartService cart, IOrderService orders, IAccountService accounts)
    {
        _cart = cart;
        _orders = orders;
        _accounts = accounts;
    }

    [HttpGet("checkout")]
    public async Task<IActionResult> Checkout()
    {
        var cart = await _cart.GetCartAsync();
        if (cart.IsEmpty)
        {
            TempData["Error"] = Tr("Корзина пуста — добавьте товары, чтобы оформить заказ.");
            return RedirectToAction("Index", "Cart");
        }

        var user = await _accounts.GetByIdAsync(User.GetUserId());
        var model = new CheckoutViewModel
        {
            CustomerName = user?.FullName ?? string.Empty,
            Phone = user?.Phone ?? string.Empty,
            Cart = cart
        };
        return View(model);
    }

    [HttpPost("checkout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Cart = await _cart.GetCartAsync();
            return View(model);
        }

        var result = await _orders.PlaceOrderAsync(User.GetUserId(), model, _cart.GetLines());
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
            model.Cart = await _cart.GetCartAsync();
            return View(model);
        }

        _cart.Clear();
        return RedirectToAction(nameof(Success), new { id = result.Value!.Id });
    }

    [HttpGet("success/{id:int}")]
    public async Task<IActionResult> Success(int id)
    {
        var order = await _orders.GetUserOrderAsync(User.GetUserId(), id);
        return order is null ? NotFound() : View(order);
    }

    [HttpGet("")]
    public async Task<IActionResult> My() => View(await _orders.GetUserOrdersAsync(User.GetUserId()));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _orders.GetUserOrderAsync(User.GetUserId(), id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost("{id:int}/cancel"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _orders.CancelByCustomerAsync(User.GetUserId(), id);
        if (result.Succeeded)
            TempData["Success"] = Tr("Заказ отменён.");
        else
            TempData["Error"] = string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }
}
