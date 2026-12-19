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
using TojTech.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- 1. MVC, языки сайта и настройки магазина ----------
// Переводы (ru / en / tg) лежат в Localization/*.json; подписи полей и сообщения проверки
// из атрибутов [Display], [Required] и т. п. переводятся через тот же словарь
Translator.Load(Path.Combine(AppContext.BaseDirectory, "Localization"));
builder.Services.AddSingleton<IStringLocalizerFactory, TranslatorStringLocalizerFactory>();
builder.Services.AddControllersWithViews()
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (type, factory) => factory.Create(type));
builder.Services.Configure<ShopSettings>(builder.Configuration.GetSection(ShopSettings.SectionName));

// ---------- 2. Доступ к данным: EF Core + PostgreSQL, репозитории, Unit of Work ----------
builder.Services.AddDataAccess(builder.Configuration);

// ---------- 3. Сервисы бизнес-логики ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IOrderService, OrderService>();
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

        // При каждом запросе проверяем, что пользователь всё ещё существует и не заблокирован
        options.Events.OnValidatePrincipal = async context =>
        {
            var idValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
            var user = int.TryParse(idValue, out var id) ? await users.GetByIdAsync(id) : null;
            if (user is null || user.IsBlocked)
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
