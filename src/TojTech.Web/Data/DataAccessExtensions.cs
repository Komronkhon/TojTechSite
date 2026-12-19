using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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

        if (!await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
        {
            var admin = new User
            {
                FullName = "Администратор TojTech",
                Email = (config["Admin:Email"] ?? "admin@tojtech.tj").ToLowerInvariant(),
                Role = UserRole.Admin
            };
            admin.PasswordHash = hasher.HashPassword(admin, config["Admin:Password"] ?? "Admin123!");
            db.Users.Add(admin);
            await db.SaveChangesAsync();
            logger.LogInformation("Создан администратор {Email}", admin.Email);
        }
    }
}
