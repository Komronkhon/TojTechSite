using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TojTech.Web.Common;
using TojTech.Web.Localization;
using TojTech.Web.Models;
using TojTech.Web.Repositories;

namespace TojTech.Web.Data;

/// <summary>Регистрация слоя доступа к данным (EF Core + PostgreSQL) и первичная инициализация БД.</summary>
public static class DataAccessExtensions
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Не задана строка подключения ConnectionStrings:Default.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure(5)));

        services.AddScoped<IProductRepository, EfProductRepository>();
        services.AddScoped<ICategoryRepository, EfCategoryRepository>();
        services.AddScoped<IBrandRepository, EfBrandRepository>();
        services.AddScoped<IOrderRepository, EfOrderRepository>();
        services.AddScoped<IUserRepository, EfUserRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        return services;
    }

    /// <summary>
    /// В базах, заполненных раньше, у товаров стоят заглушки категорий (*.svg).
    /// Если для артикула есть настоящая фотография — подставляем её.
    /// Изображения, загруженные администратором, не трогаем.
    /// </summary>
    private static async Task ReplacePlaceholderImagesAsync(AppDbContext db, string webRoot, ILogger logger)
    {
        var products = await db.Products
            .Where(p => p.ImageUrl == null || p.ImageUrl.StartsWith("/images/products/") && p.ImageUrl.EndsWith(".svg"))
            .ToListAsync();

        var updated = 0;
        foreach (var product in products)
        {
            var url = SeedData.PhotoUrl(product.Sku);
            if (File.Exists(Path.Combine(webRoot, url.TrimStart('/'))))
            {
                product.ImageUrl = url;
                updated++;
            }
        }

        if (updated > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Заглушки заменены фотографиями у {Count} товаров", updated);
        }
    }

    /// <summary>
    /// Снижение цен начального каталога на 20 %: меняются только товары, у которых
    /// ещё стоит прежняя цена, поэтому повторный запуск ничего не меняет,
    /// а цены, исправленные администратором вручную, не трогаются.
    /// </summary>
    private static async Task ApplyPriceReductionAsync(AppDbContext db, ILogger logger)
    {
        var original = SeedData.OriginalPrices;
        var skus = original.Keys.ToList();
        var products = await db.Products.Where(p => skus.Contains(p.Sku)).ToListAsync();

        var updated = 0;
        foreach (var product in products)
        {
            var (price, oldPrice) = original[product.Sku];
            if (product.Price != price) continue;
            product.Price = SeedData.Reduce(price);
            if (oldPrice is not null && product.OldPrice == oldPrice)
                product.OldPrice = SeedData.Reduce(oldPrice.Value);
            updated++;
        }

        if (updated > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Цены снижены на 20 % у {Count} товаров", updated);
        }
    }

    /// <summary>
    /// Заполняет английские и таджикские названия товаров, для которых есть перевод в словаре,
    /// чтобы администратор видел их в форме товара и мог поправить.
    /// </summary>
    private static async Task FillTranslatedNamesAsync(AppDbContext db, ILogger logger)
    {
        var products = await db.Products.Where(p => p.NameEn == null || p.NameTg == null).ToListAsync();
        var filled = 0;
        foreach (var product in products)
        {
            if (product.NameEn is null && Translated(product.Name, "en") is { } en) { product.NameEn = en; filled++; }
            if (product.NameTg is null && Translated(product.Name, "tg") is { } tg) { product.NameTg = tg; filled++; }
        }
        Translator.Lang = Translator.DefaultLanguage;

        if (filled > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Заполнено переводов названий товаров: {Count}", filled);
        }
    }

    private static string? Translated(string name, string lang)
    {
        Translator.Lang = lang;
        var text = Translator.TrContent(name);
        return text != name ? text : null;
    }

    /// <summary>
    /// Создаёт структуру БД (через миграции, если они добавлены в проект,
    /// иначе по модели) и заполняет справочники и учётную запись администратора.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AppDbContext>();
        var logger = services.GetRequiredService<ILogger<AppDbContext>>();
        var config = services.GetRequiredService<IConfiguration>();
        var hasher = services.GetRequiredService<IPasswordHasher<User>>();

        // База в Docker может стартовать на несколько секунд позже приложения
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (db.Database.GetMigrations().Any())
                    await db.Database.MigrateAsync();
                else
                    await db.Database.EnsureCreatedAsync();
                break;
            }
            catch (Exception ex) when (attempt < 10)
            {
                logger.LogWarning(ex, "База данных недоступна, попытка {Attempt} из 10", attempt);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }

        // Колонки для названий на английском и таджикском (базы, созданные до их появления)
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE \"Products\" ADD COLUMN IF NOT EXISTS \"NameEn\" character varying(200) NULL; " +
            "ALTER TABLE \"Products\" ADD COLUMN IF NOT EXISTS \"NameTg\" character varying(200) NULL;");

        // Телефоны, сохранённые в прежнем виде (+992 92 123 45 67), приводим к +992(92)123-45-67
        foreach (var table in new[] { "Users", "Orders" })
        {
            var sql = $"UPDATE \"{table}\" SET \"Phone\" = regexp_replace(\"Phone\", " +
                      "'^[+]992 ([0-9][0-9]) ([0-9][0-9][0-9]) ([0-9][0-9]) ([0-9][0-9])$', '+992(\\1)\\2-\\3-\\4') " +
                      "WHERE \"Phone\" LIKE '+992 %'";
            await db.Database.ExecuteSqlRawAsync(sql);
        }

        if (!await db.Categories.AnyAsync())
        {
            var catalog = SeedData.Create();
            db.Categories.AddRange(catalog.Categories);
            db.Brands.AddRange(catalog.Brands);
            db.Products.AddRange(catalog.Products);
            await db.SaveChangesAsync();
            logger.LogInformation("Каталог заполнен: {Count} товаров", catalog.Products.Count);
        }

        await ReplacePlaceholderImagesAsync(db, app.Environment.WebRootPath, logger);
        await ApplyPriceReductionAsync(db, logger);
        await FillTranslatedNamesAsync(db, logger);

        if (!await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
        {
            // Стандартный пароль лежит в открытом репозитории: на рабочем сайте он недопустим
            var adminPassword = config["Admin:Password"];
            if (!app.Environment.IsDevelopment() && InputRules.IsWeakPassword(adminPassword))
                throw new InvalidOperationException(
                    "Задайте надёжный пароль администратора в переменной Admin__Password (не меньше 8 символов, не из списка частых).");

            var admin = new User
            {
                FullName = "Администратор TojTech",
                Email = (config["Admin:Email"] ?? "admin@tojtech.tj").ToLowerInvariant(),
                Role = UserRole.Admin
            };
            admin.PasswordHash = hasher.HashPassword(admin, adminPassword ?? "Admin123!");
            db.Users.Add(admin);
            await db.SaveChangesAsync();
            logger.LogInformation("Создан администратор {Email}", admin.Email);
        }
    }
}
