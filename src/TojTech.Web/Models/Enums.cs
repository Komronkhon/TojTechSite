using System.ComponentModel.DataAnnotations;

namespace TojTech.Web.Models;

/// <summary>Роль пользователя в системе.</summary>
public enum UserRole
{
    [Display(Name = "Покупатель")] Customer = 0,
    [Display(Name = "Администратор")] Admin = 1
}

/// <summary>Статус заказа на пути от оформления до доставки.</summary>
public enum OrderStatus
{
    [Display(Name = "Новый")] New = 0,
    [Display(Name = "Подтверждён")] Confirmed = 1,
    [Display(Name = "Отправлен")] Shipped = 2,
    [Display(Name = "Доставлен")] Delivered = 3,
    [Display(Name = "Отменён")] Cancelled = 4
}

/// <summary>Способ оплаты заказа.</summary>
public enum PaymentMethod
{
    [Display(Name = "Наличными при получении")] CashOnDelivery = 0,
    [Display(Name = "Картой при получении")] CardOnDelivery = 1,
    [Display(Name = "Электронный кошелёк")] EWallet = 2
}
