using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using TojTech.Web.Common;
using TojTech.Web.Models;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Services.Email;

/// <summary>Письма о заказах. Текст собирается на языке, на котором покупатель оформлял заказ.</summary>
public class OrderEmails
{
    private readonly EmailQueue _queue;
    private readonly EmailSettings _email;
    private readonly ShopSettings _shop;

    public OrderEmails(EmailQueue queue, IOptions<EmailSettings> email, IOptions<ShopSettings> shop)
    {
        _queue = queue;
        _email = email.Value;
        _shop = shop.Value;
    }

    /// <summary>Ставит в очередь письмо «Заказ оформлен» со списком купленных товаров.</summary>
    public void SendOrderPlaced(Order order, string toEmail, string orderUrl)
    {
        if (!_email.Enabled || string.IsNullOrWhiteSpace(toEmail))
            return;

        static string H(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);
        var date = order.CreatedAt.ToLocalTj().ToString("dd.MM.yyyy HH:mm");
        var subject = Tr("Заказ {0} оформлен — {1}", order.Number, _shop.Name);

        var rows = new StringBuilder();
        var text = new StringBuilder();
        text.AppendLine(Tr("Здравствуйте, {0}!", order.CustomerName)).AppendLine()
            .AppendLine(Tr("Спасибо за покупку в {0}. Ваш заказ {1} от {2} принят.", _shop.Name, order.Number, date)).AppendLine();

        foreach (var item in order.Items)
        {
            var name = TrContent(item.ProductName);
            rows.Append($"""
                <tr>
                  <td style="padding:8px;border-bottom:1px solid #e5e7eb">{H(name)}</td>
                  <td style="padding:8px;border-bottom:1px solid #e5e7eb;text-align:center">{item.Quantity}</td>
                  <td style="padding:8px;border-bottom:1px solid #e5e7eb;text-align:right;white-space:nowrap">{H(item.UnitPrice.ToSomoni())}</td>
                  <td style="padding:8px;border-bottom:1px solid #e5e7eb;text-align:right;white-space:nowrap">{H(item.LineTotal.ToSomoni())}</td>
                </tr>
                """);
            text.AppendLine($"- {name} × {item.Quantity} = {item.LineTotal.ToSomoni()}");
        }

        var delivery = order.DeliveryCost == 0 ? Tr("бесплатно") : order.DeliveryCost.ToSomoni();
        var address = Tr("г. {0}", TrContent(order.City)) + ", " + order.Address;
        text.AppendLine()
            .AppendLine($"{Tr("Товары")}: {order.ItemsTotal.ToSomoni()}")
            .AppendLine($"{Tr("Доставка")}: {delivery}")
            .AppendLine($"{Tr("К оплате")}: {order.Total.ToSomoni()} ({order.PaymentMethod.GetDisplayName()})")
            .AppendLine($"{Tr("Адрес доставки")}: {address}")
            .AppendLine($"{Tr("Телефон")}: {order.Phone}")
            .AppendLine()
            .AppendLine(Tr("Мы позвоним вам для подтверждения заказа."))
            .AppendLine(orderUrl)
            .AppendLine()
            .AppendLine($"{_shop.Name}, {_shop.Phone}, {_shop.Email}");

        var html = $"""
            <!DOCTYPE html>
            <html><body style="margin:0;background:#f5f7fb;font-family:Segoe UI,Arial,sans-serif;color:#1f2a44">
            <div style="max-width:620px;margin:0 auto;padding:24px">
              <div style="font-size:24px;font-weight:bold;color:#4f63ff;margin-bottom:16px">{H(_shop.Name)}</div>
              <div style="background:#fff;border-radius:14px;padding:24px">
                <h1 style="font-size:20px;margin:0 0 12px">{H(Tr("Заказ {0} оформлен", order.Number))}</h1>
                <p>{H(Tr("Здравствуйте, {0}!", order.CustomerName))}</p>
                <p>{H(Tr("Спасибо за покупку в {0}. Ваш заказ {1} от {2} принят.", _shop.Name, order.Number, date))}</p>
                <table style="width:100%;border-collapse:collapse;font-size:14px;margin:16px 0">
                  <tr style="background:#f5f7fb">
                    <th style="padding:8px;text-align:left">{H(Tr("Товар"))}</th>
                    <th style="padding:8px">{H(Tr("Кол-во"))}</th>
                    <th style="padding:8px;text-align:right">{H(Tr("Цена"))}</th>
                    <th style="padding:8px;text-align:right">{H(Tr("Сумма"))}</th>
                  </tr>
                  {rows}
                  <tr><td colspan="3" style="padding:6px 8px;text-align:right">{H(Tr("Товары"))}</td><td style="padding:6px 8px;text-align:right;white-space:nowrap">{H(order.ItemsTotal.ToSomoni())}</td></tr>
                  <tr><td colspan="3" style="padding:6px 8px;text-align:right">{H(Tr("Доставка"))}</td><td style="padding:6px 8px;text-align:right;white-space:nowrap">{H(delivery)}</td></tr>
                  <tr><td colspan="3" style="padding:6px 8px;text-align:right;font-weight:bold">{H(Tr("К оплате"))}</td><td style="padding:6px 8px;text-align:right;font-weight:bold;white-space:nowrap">{H(order.Total.ToSomoni())}</td></tr>
                </table>
                <p style="margin:4px 0"><b>{H(Tr("Оплата"))}:</b> {H(order.PaymentMethod.GetDisplayName())}</p>
                <p style="margin:4px 0"><b>{H(Tr("Адрес доставки"))}:</b> {H(address)}</p>
                <p style="margin:4px 0"><b>{H(Tr("Телефон"))}:</b> {H(order.Phone)}</p>
                <p style="margin:16px 0">{H(Tr("Мы позвоним вам для подтверждения заказа."))}</p>
                <a href="{H(orderUrl)}" style="display:inline-block;background:#4f63ff;color:#fff;text-decoration:none;padding:10px 18px;border-radius:8px">{H(Tr("Подробнее о заказе"))}</a>
              </div>
              <p style="font-size:12px;color:#6b7280;margin-top:16px">{H(_shop.Name)} · {H(_shop.Phone)} · {H(_shop.Email)}<br>{H(Tr("Письмо отправлено автоматически, отвечать на него не нужно."))}</p>
            </div>
            </body></html>
            """;

        _queue.Enqueue(new EmailMessage(toEmail, order.CustomerName, subject, html, text.ToString()));
    }
}
