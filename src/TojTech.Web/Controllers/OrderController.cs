using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Common;
using TojTech.Web.Security;
using TojTech.Web.Models;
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
    private readonly FormTokens _tokens;

    public OrderController(ICartService cart, IOrderService orders, IAccountService accounts, FormTokens tokens)
    {
        _cart = cart;
        _orders = orders;
        _accounts = accounts;
        _tokens = tokens;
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
            Phone = user?.Phone is { Length: > 0 } phone ? InputRules.NormalizePhone(phone) : string.Empty,
            Cart = cart
        };
        return View(model);
    }

    [HttpPost("checkout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await ShowFormAsync(model);
        }

        var userId = User.GetUserId();
        if (!_tokens.TryUse(userId, model.FormToken))
        {
            TempData["Success"] = Tr("Этот заказ уже оформлен.");
            return RedirectToAction(nameof(My));
        }

        ServiceResult<Order> result;
        try
        {
            result = await _orders.PlaceOrderAsync(userId, model, _cart.GetLines());
        }
        catch
        {
            _tokens.Release(userId, model.FormToken);
            throw;
        }

        if (!result.Succeeded)
        {
            _tokens.Release(userId, model.FormToken);
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
            return await ShowFormAsync(model);
        }

        _cart.Clear();
        return RedirectToAction(nameof(Success), new { id = result.Value!.Id });
    }

    /// <summary>Показывает форму снова с ошибками и актуальной корзиной.</summary>
    private async Task<IActionResult> ShowFormAsync(CheckoutViewModel model)
    {
        model.Cart = await _cart.GetCartAsync();
        if (!model.Cart.IsEmpty)
            return View(nameof(Checkout), model);

        TempData["Error"] = Tr("Корзина пуста — добавьте товары, чтобы оформить заказ.");
        return RedirectToAction("Index", "Cart");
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
