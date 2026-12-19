namespace TojTech.Web.ViewModels;

/// <summary>Фотография товара: файл, автор, лицензия и страница-источник на Wikimedia Commons.</summary>
public record PhotoCredit(string File, string Author, string License, string Source);
