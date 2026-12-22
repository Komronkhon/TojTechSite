using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using TojTech.Web.Common;
using TojTech.Web.Data;
using TojTech.Web.Localization;
using Microsoft.Extensions.Localization;
using TojTech.Web.Models;
using TojTech.Web.Repositories;
using TojTech.Web.Security;
using TojTech.Web.Services;
using TojTech.Web.Services.Email;

var builder = WebApplication.CreateBuilder(args);

// ---------- 1. MVC, языки сайта и настройки магазина ----------
// Переводы (ru / en / tg) лежат в Localization/*.json; подписи полей и сообщения проверки
// из атрибутов [Display], [Required] и т. п. переводятся через тот же словарь
Translator.Load(Path.Combine(AppContext.BaseDirectory, "Localization"));
builder.Services.AddSingleton<IStringLocalizerFactory, TranslatorStringLocalizerFactory>();
builder.Services.AddControllersWithViews(options =>
    {
        // Сообщения о неверных числах и пустых значениях — на языке сайта, а не на английском
        options.ModelMetadataDetailsProviders.Add(new RequiredMessageProvider());
        var messages = options.ModelBindingMessageProvider;
        messages.SetValueMustNotBeNullAccessor(_ => Translator.Tr("Заполните это поле"));
        messages.SetMissingBindRequiredValueAccessor(_ => Translator.Tr("Заполните это поле"));
        messages.SetValueMustBeANumberAccessor(_ => Translator.Tr("Введите число"));
        messages.SetAttemptedValueIsInvalidAccessor((_, _) => Translator.Tr("Недопустимое значение"));
        messages.SetValueIsInvalidAccessor(_ => Translator.Tr("Недопустимое значение"));
        messages.SetUnknownValueIsInvalidAccessor(_ => Translator.Tr("Недопустимое значение"));
    })
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (type, factory) => factory.Create(type));
builder.Services.Configure<ShopSettings>(builder.Configuration.GetSection(ShopSettings.SectionName));

// ---------- Защита: лимиты запросов, подбор пароля, размер запроса ----------
builder.ConfigureLimits();
builder.Services.AddSiteSecurity(builder.Configuration);
builder.Services.AddAntiforgery(options =>
{
    options.SuppressXFrameOptionsHeader = true; // заголовок ставит UseSecurityHeaders
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// ---------- 2. Доступ к данным: EF Core + PostgreSQL, репозитории, Unit of Work ----------
builder.Services.AddDataAccess(builder.Configuration);

// ---------- 3. Сервисы бизнес-логики ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddSingleton<FormTokens>();

// ---------- Почта магазина: письмо покупателю после оформления заказа ----------
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection(EmailSettings.SectionName));
builder.Services.AddSingleton<EmailQueue>();
builder.Services.AddSingleton<OrderEmails>();
builder.Services.AddHostedService<EmailBackgroundService>();
builder.Services.AddHttpClient<BrevoEmailSender>(client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddTransient<SmtpEmailSender>();
builder.Services.AddTransient<FileEmailSender>();
builder.Services.AddTransient<IEmailSender>(services =>
    (services.GetRequiredService<Microsoft.Extensions.Options.IOptions<EmailSettings>>().Value.Provider ?? "").Trim().ToLowerInvariant() switch
    {
        "brevo" => services.GetRequiredService<BrevoEmailSender>(),
        "smtp" => services.GetRequiredService<SmtpEmailSender>(),
        _ => services.GetRequiredService<FileEmailSender>()
    });
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IDirectoryService, DirectoryService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddSingleton<IImageStorage, LocalImageStorage>();

// ---------- 4. Сессия (для корзины) ----------
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(2);
    options.Cookie.Name = "TojTech.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// ---------- 5. Аутентификация по cookie и роли ----------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "TojTech.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/account/login";
        options.AccessDeniedPath = "/account/access-denied";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);

        // Гость отправил форму (например, «В корзину»): после входа возвращаем его на страницу,
        // с которой она отправлена, — адрес самой формы открыть в браузере нельзя
        options.Events.OnRedirectToLogin = context =>
        {
            var request = context.Request;
            if (HttpMethods.IsPost(request.Method))
            {
                var back = request.HasFormContentType ? request.Form["returnUrl"].ToString() : "";
                if (!back.StartsWith('/') || back.StartsWith("//") || back.StartsWith("/\\"))
                    back = "/";
                context.Response.Redirect($"{options.LoginPath}?returnUrl={Uri.EscapeDataString(back)}");
            }
            else
            {
                context.Response.Redirect(context.RedirectUri);
            }
            return Task.CompletedTask;
        };

        // При каждом запросе проверяем, что пользователь существует, не заблокирован и не менял пароль
        options.Events.OnValidatePrincipal = async context =>
        {
            var idValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
            var user = int.TryParse(idValue, out var id) ? await users.GetByIdAsync(id) : null;
            if (user is null || user.IsBlocked ||
                context.Principal!.FindFirstValue(AccountService.StampClaim) != AccountService.GetStamp(user))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();

// ---------- 6. Ключи защиты cookie сохраняются на диск, чтобы вход не сбрасывался при перезапуске ----------
var keysFolder = builder.Configuration["DataProtection:KeysFolder"];
if (!string.IsNullOrWhiteSpace(keysFolder))
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(keysFolder))
        .SetApplicationName("TojTech");
}

// ---------- 7. Работа за обратным прокси (Caddy / Nginx) ----------
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

// ---------- Конвейер обработки запроса (middleware) ----------
app.UseForwardedHeaders();
app.UseSecurityHeaders();

// Русская культура, но с точкой в дробных числах — так браузер отправляет значения полей type="number"
var russian = (CultureInfo)new CultureInfo("ru-RU").Clone();
russian.NumberFormat.NumberDecimalSeparator = ".";
russian.NumberFormat.CurrencyDecimalSeparator = ".";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(russian),
    SupportedCultures = new[] { russian },
    SupportedUICultures = new[] { russian }
});

// Язык интерфейса: ?lang=en в адресе или выбор, сохранённый в cookie (по умолчанию — русский)
app.Use((context, next) =>
{
    var requested = context.Request.Query["lang"].ToString();
    Translator.Lang = !string.IsNullOrEmpty(requested)
        ? requested
        : context.Request.Cookies[Translator.CookieName] ?? Translator.DefaultLanguage;
    return next(context);
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/status/{0}");
// Статические файлы (CSS, JS, картинки) браузер кэширует на 7 дней;
// asp-append-version добавляет к ссылке хэш файла, поэтому новая версия загрузится сразу
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
        context.Context.Response.Headers.CacheControl = "public,max-age=604800"
});
app.UseRouting();
app.UseRateLimiter();
app.UseInputGuard();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Создание структуры БД и начальных данных
await app.InitializeDatabaseAsync();

app.Run();
