using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Services;

namespace TojTech.Web.Controllers;

/// <summary>Значок корзины с количеством товаров в шапке сайта.</summary>
public class CartSummaryViewComponent : ViewComponent
{
    private readonly ICartService _cart;

    public CartSummaryViewComponent(ICartService cart) => _cart = cart;

    public IViewComponentResult Invoke() => View(_cart.GetTotalQuantity());
}
