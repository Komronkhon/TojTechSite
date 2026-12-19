using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Services;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Controllers;

/// <summary>Корзина. Только для вошедших пользователей.</summary>
[Authorize]
[Route("cart")]
public class CartController : Controller
{
    private readonly ICartService _cart;

    public CartController(ICartService cart) => _cart = cart;

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _cart.GetCartAsync());

    [HttpPost("add"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        var error = await _cart.AddAsync(productId, quantity);
        if (error is null)
            TempData["Success"] = Tr("Товар добавлен в корзину.");
        else
            TempData["Error"] = error;

        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    [HttpPost("update"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        var error = await _cart.UpdateAsync(productId, quantity);
        if (error is not null)
            TempData["Error"] = error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("remove"), ValidateAntiForgeryToken]
    public IActionResult Remove(int productId)
    {
        _cart.Remove(productId);
        TempData["Success"] = Tr("Товар удалён из корзины.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("clear"), ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        _cart.Clear();
        return RedirectToAction(nameof(Index));
    }
}
