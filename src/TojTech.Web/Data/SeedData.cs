using TojTech.Web.Models;

namespace TojTech.Web.Data;

/// <summary>
/// Начальное наполнение магазина: категории, бренды и демонстрационные товары.
/// Объекты связываются через навигационные свойства, поэтому их можно
/// добавить в базу одним вызовом — идентификаторы назначит PostgreSQL.
/// </summary>
public static class SeedData
{
    public record Catalog(List<Category> Categories, List<Brand> Brands, List<Product> Products,
        Dictionary<string, (decimal Price, decimal? OldPrice)> OriginalPrices);

    /// <summary>Путь к фотографии товара из начального каталога (файл назван по артикулу).</summary>
    public static string PhotoUrl(string sku) => $"/images/products/{sku.ToLowerInvariant()}.jpg";

    /// <summary>Цены начального каталога снижены на 20 % (декабрь 2026).</summary>
    public const decimal PriceFactor = 0.8m;

    /// <summary>Новая цена: −20 % с округлением вниз до целых сомони (14 999 → 11 999).</summary>
    public static decimal Reduce(decimal price) => decimal.Floor(price * PriceFactor);

    /// <summary>Прежние цены товаров по артикулу — по ним обновляются уже заполненные базы.</summary>
    public static IReadOnlyDictionary<string, (decimal Price, decimal? OldPrice)> OriginalPrices =>
        Create().OriginalPrices;

    public static Catalog Create()
    {
        var categories = new Dictionary<string, Category>
        {
            ["smartphones"] = new() { Name = "Смартфоны", Slug = "smartphones", Icon = "bi-phone", Description = "Смартфоны ведущих брендов с официальной гарантией" },
            ["laptops"] = new() { Name = "Ноутбуки", Slug = "laptops", Icon = "bi-laptop", Description = "Ноутбуки для учёбы, работы и игр" },
            ["tv"] = new() { Name = "Телевизоры", Slug = "tv", Icon = "bi-tv", Description = "Smart TV, 4K и OLED телевизоры" },
            ["tablets"] = new() { Name = "Планшеты", Slug = "tablets", Icon = "bi-tablet", Description = "Планшеты для учёбы и развлечений" },
            ["audio"] = new() { Name = "Наушники и аудио", Slug = "audio", Icon = "bi-headphones", Description = "Наушники, колонки и аудиотехника" },
            ["watches"] = new() { Name = "Умные часы", Slug = "watches", Icon = "bi-smartwatch", Description = "Смарт-часы и фитнес-браслеты" },
            ["appliances"] = new() { Name = "Бытовая техника", Slug = "appliances", Icon = "bi-house-gear", Description = "Крупная и мелкая бытовая техника для дома" }
        };

        var brands = new Dictionary<string, Brand>
        {
            ["Apple"] = new() { Name = "Apple", Country = "США" },
            ["Samsung"] = new() { Name = "Samsung", Country = "Южная Корея" },
            ["Xiaomi"] = new() { Name = "Xiaomi", Country = "Китай" },
            ["Huawei"] = new() { Name = "Huawei", Country = "Китай" },
            ["Lenovo"] = new() { Name = "Lenovo", Country = "Китай" },
            ["ASUS"] = new() { Name = "ASUS", Country = "Тайвань" },
            ["HP"] = new() { Name = "HP", Country = "США" },
            ["LG"] = new() { Name = "LG", Country = "Южная Корея" },
            ["Sony"] = new() { Name = "Sony", Country = "Япония" },
            ["JBL"] = new() { Name = "JBL", Country = "США" },
            ["Artel"] = new() { Name = "Artel", Country = "Узбекистан" }
        };

        var products = new List<Product>();
        var originalPrices = new Dictionary<string, (decimal, decimal?)>();
        var created = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);

        void Add(string category, string brand, string name, string sku, decimal price, decimal? oldPrice,
                 int stock, bool featured, string description, string specs)
        {
            originalPrices[sku] = (price, oldPrice);
            products.Add(new Product
            {
                Category = categories[category],
                Brand = brands[brand],
                Name = name,
                Sku = sku,
                Price = Reduce(price),
                OldPrice = oldPrice is null ? null : Reduce(oldPrice.Value),
                Stock = stock,
                IsFeatured = featured,
                IsActive = true,
                ImageUrl = PhotoUrl(sku),
                Description = description,
                Specifications = specs,
                CreatedAt = created.AddHours(products.Count)
            });
        }

        // ---------- Смартфоны ----------
        Add("smartphones", "Apple", "Apple iPhone 16 Pro 256 ГБ", "APL-IP16P-256", 14999, 15999, 8, true,
            "Флагманский смартфон Apple с титановым корпусом, процессором A18 Pro и системой из трёх камер.",
            "Экран: 6,3\" Super Retina XDR, 120 Гц\nПроцессор: Apple A18 Pro\nПамять: 256 ГБ\nКамера: 48 + 48 + 12 Мп\nАккумулятор: до 27 ч видео\nОС: iOS 18");
        Add("smartphones", "Apple", "Apple iPhone 16 128 ГБ", "APL-IP16-128", 10499, null, 12, false,
            "iPhone 16 с кнопкой «Камера», процессором A18 и ярким дисплеем.",
            "Экран: 6,1\" Super Retina XDR\nПроцессор: Apple A18\nПамять: 128 ГБ\nКамера: 48 + 12 Мп\nОС: iOS 18");
        Add("smartphones", "Samsung", "Samsung Galaxy S25 Ultra 12/256 ГБ", "SMG-S25U-256", 14299, null, 5, true,
            "Флагман Samsung со стилусом S Pen, камерой 200 Мп и функциями Galaxy AI.",
            "Экран: 6,9\" Dynamic AMOLED 2X, 120 Гц\nПроцессор: Snapdragon 8 Elite\nОЗУ: 12 ГБ\nПамять: 256 ГБ\nКамера: 200 + 50 + 50 + 10 Мп\nАккумулятор: 5000 мА·ч");
        Add("smartphones", "Samsung", "Samsung Galaxy A56 8/256 ГБ", "SMG-A56-256", 4299, 4699, 20, false,
            "Сбалансированный смартфон среднего класса с AMOLED-экраном и защитой IP67.",
            "Экран: 6,7\" Super AMOLED, 120 Гц\nОЗУ: 8 ГБ\nПамять: 256 ГБ\nКамера: 50 + 12 + 5 Мп\nАккумулятор: 5000 мА·ч");
        Add("smartphones", "Xiaomi", "Xiaomi Redmi Note 14 Pro 8/256 ГБ", "XMI-RN14P-256", 3199, null, 25, true,
            "Популярный смартфон с камерой 200 Мп и быстрой зарядкой 45 Вт.",
            "Экран: 6,67\" AMOLED, 120 Гц\nОЗУ: 8 ГБ\nПамять: 256 ГБ\nКамера: 200 + 8 + 2 Мп\nАккумулятор: 5500 мА·ч");
        Add("smartphones", "Xiaomi", "Xiaomi 15 12/256 ГБ", "XMI-15-256", 8999, null, 3, false,
            "Компактный флагман с оптикой Leica и процессором Snapdragon 8 Elite.",
            "Экран: 6,36\" AMOLED, 120 Гц\nОЗУ: 12 ГБ\nПамять: 256 ГБ\nКамера: 50 + 50 + 50 Мп (Leica)\nАккумулятор: 5240 мА·ч");
        Add("smartphones", "Huawei", "Huawei nova 13 8/256 ГБ", "HUW-NOVA13-256", 2999, 3399, 0, false,
            "Стильный смартфон с фронтальной камерой 60 Мп для селфи.",
            "Экран: 6,7\" OLED, 120 Гц\nОЗУ: 8 ГБ\nПамять: 256 ГБ\nКамера: 50 + 8 Мп\nАккумулятор: 5000 мА·ч");

        // ---------- Ноутбуки ----------
        Add("laptops", "Apple", "Apple MacBook Air 13\" M4 16/256 ГБ", "APL-MBA13-M4", 12999, null, 6, true,
            "Тонкий и лёгкий ноутбук на чипе Apple M4 с автономностью до 18 часов.",
            "Экран: 13,6\" Liquid Retina\nПроцессор: Apple M4\nОЗУ: 16 ГБ\nНакопитель: SSD 256 ГБ\nВес: 1,24 кг\nОС: macOS");
        Add("laptops", "Lenovo", "Lenovo IdeaPad Slim 5 14\"", "LNV-IPS5-14", 8499, null, 9, false,
            "Универсальный ноутбук для учёбы и офиса в алюминиевом корпусе.",
            "Экран: 14\" OLED 1920×1200\nПроцессор: AMD Ryzen 7 8845HS\nОЗУ: 16 ГБ\nНакопитель: SSD 512 ГБ\nОС: Windows 11");
        Add("laptops", "ASUS", "ASUS TUF Gaming F15 RTX 4060", "ASU-TUF15-4060", 11299, 12499, 4, true,
            "Игровой ноутбук с видеокартой GeForce RTX 4060 и экраном 144 Гц.",
            "Экран: 15,6\" IPS, 144 Гц\nПроцессор: Intel Core i7-13620H\nВидеокарта: NVIDIA GeForce RTX 4060 8 ГБ\nОЗУ: 16 ГБ\nНакопитель: SSD 1 ТБ");
        Add("laptops", "HP", "HP Pavilion 15", "HP-PAV15-I5", 6799, null, 11, false,
            "Надёжный ноутбук для повседневных задач и учёбы.",
            "Экран: 15,6\" IPS Full HD\nПроцессор: Intel Core i5-1335U\nОЗУ: 8 ГБ\nНакопитель: SSD 512 ГБ\nОС: Windows 11");
        Add("laptops", "Huawei", "Huawei MateBook D 16", "HUW-MBD16", 7299, null, 7, false,
            "Ноутбук с большим 16-дюймовым экраном и металлическим корпусом.",
            "Экран: 16\" IPS 1920×1200\nПроцессор: Intel Core i5-12450H\nОЗУ: 16 ГБ\nНакопитель: SSD 512 ГБ");

        // ---------- Телевизоры ----------
        Add("tv", "Samsung", "Samsung 55\" Crystal UHD 4K", "SMG-TV55-CU", 5499, 5999, 10, true,
            "4K-телевизор с процессором Crystal 4K и платформой Smart TV Tizen.",
            "Диагональ: 55\"\nРазрешение: 3840×2160 (4K)\nSmart TV: Tizen\nHDR: HDR10+");
        Add("tv", "LG", "LG 65\" OLED evo C4", "LG-OLED65-C4", 17999, null, 2, false,
            "OLED-телевизор с идеальным чёрным цветом и частотой 144 Гц для игр.",
            "Диагональ: 65\"\nМатрица: OLED evo\nРазрешение: 4K\nЧастота: 144 Гц\nSmart TV: webOS");
        Add("tv", "Xiaomi", "Xiaomi TV A Pro 50\"", "XMI-TV50-AP", 3599, null, 14, false,
            "Доступный 4K-телевизор с Google TV и тонкими рамками.",
            "Диагональ: 50\"\nРазрешение: 4K\nSmart TV: Google TV\nЗвук: 2 × 10 Вт");
        Add("tv", "Artel", "Artel 43\" Smart TV", "ART-TV43-S", 2299, null, 18, false,
            "Телевизор Full HD с Android TV — оптимальный выбор для кухни или спальни.",
            "Диагональ: 43\"\nРазрешение: 1920×1080\nSmart TV: Android TV");

        // ---------- Планшеты ----------
        Add("tablets", "Apple", "Apple iPad Air 11\" M3 128 ГБ", "APL-IPADA11-M3", 8499, null, 6, false,
            "Мощный и лёгкий планшет с чипом M3 и поддержкой Apple Pencil Pro.",
            "Экран: 11\" Liquid Retina\nПроцессор: Apple M3\nПамять: 128 ГБ\nОС: iPadOS");
        Add("tablets", "Samsung", "Samsung Galaxy Tab S10 FE", "SMG-TABS10FE", 4999, null, 8, false,
            "Планшет со стилусом S Pen в комплекте и защитой IP68.",
            "Экран: 10,9\" 90 Гц\nОЗУ: 8 ГБ\nПамять: 128 ГБ\nАккумулятор: 8000 мА·ч");
        Add("tablets", "Xiaomi", "Xiaomi Pad 7 8/256 ГБ", "XMI-PAD7-256", 3499, 3899, 10, false,
            "Планшет с экраном 3,2K и частотой 144 Гц.",
            "Экран: 11,2\" 3,2K, 144 Гц\nОЗУ: 8 ГБ\nПамять: 256 ГБ\nАккумулятор: 8850 мА·ч");

        // ---------- Аудио ----------
        Add("audio", "Apple", "Apple AirPods Pro 2 (USB-C)", "APL-APP2-C", 2699, null, 15, true,
            "Беспроводные наушники с активным шумоподавлением и адаптивным звуком.",
            "Тип: TWS, внутриканальные\nШумоподавление: активное\nАвтономность: до 30 ч с кейсом\nРазъём: USB-C");
        Add("audio", "Sony", "Sony WH-1000XM5", "SNY-WH1000XM5", 3799, 4299, 5, false,
            "Полноразмерные наушники с лучшим в классе шумоподавлением.",
            "Тип: полноразмерные\nШумоподавление: активное\nАвтономность: до 30 ч\nПодключение: Bluetooth 5.2");
        Add("audio", "JBL", "JBL Charge 5", "JBL-CHARGE5", 1599, null, 22, false,
            "Портативная колонка с защитой IP67 и функцией Powerbank.",
            "Мощность: 40 Вт\nЗащита: IP67\nАвтономность: до 20 ч");
        Add("audio", "Samsung", "Samsung Galaxy Buds3 Pro", "SMG-BUDS3P", 2299, null, 9, false,
            "Наушники с интеллектуальным шумоподавлением и Hi-Fi звуком.",
            "Тип: TWS\nШумоподавление: активное\nАвтономность: до 26 ч с кейсом");

        // ---------- Умные часы ----------
        Add("watches", "Apple", "Apple Watch Series 10 42 мм", "APL-AWS10-42", 5199, null, 7, false,
            "Самые тонкие Apple Watch с большим экраном и датчиком сна.",
            "Экран: 42 мм, OLED\nЗащита: WR50\nДатчики: ЭКГ, пульс, SpO2");
        Add("watches", "Samsung", "Samsung Galaxy Watch7 44 мм", "SMG-GW7-44", 2999, 3299, 6, false,
            "Смарт-часы с анализом сна, тренировок и Galaxy AI.",
            "Экран: 44 мм, Super AMOLED\nОС: Wear OS\nЗащита: 5 ATM, IP68");
        Add("watches", "Xiaomi", "Xiaomi Smart Band 9", "XMI-BAND9", 449, null, 40, false,
            "Фитнес-браслет с AMOLED-экраном и автономностью до 21 дня.",
            "Экран: 1,62\" AMOLED\nАвтономность: до 21 дня\nЗащита: 5 ATM");

        // ---------- Бытовая техника ----------
        Add("appliances", "Artel", "Холодильник Artel HD 455 RWENS", "ART-FR455", 5299, null, 4, false,
            "Двухкамерный холодильник с системой No Frost, объём 350 л.",
            "Объём: 350 л\nСистема: No Frost\nКласс энергопотребления: A+");
        Add("appliances", "LG", "Стиральная машина LG F2V5HS0W 8 кг", "LG-WM8-F2V5", 5899, 6399, 3, false,
            "Стиральная машина с прямым приводом и паровой обработкой.",
            "Загрузка: 8 кг\nОтжим: 1200 об/мин\nПривод: прямой (Inverter Direct Drive)");
        Add("appliances", "Samsung", "Микроволновая печь Samsung MS23K3513AW", "SMG-MW23", 1199, null, 13, false,
            "Микроволновка объёмом 23 л с керамической эмалью внутри.",
            "Объём: 23 л\nМощность: 800 Вт\nУправление: сенсорное");
        Add("appliances", "Xiaomi", "Робот-пылесос Xiaomi Robot Vacuum S10", "XMI-RVS10", 2399, null, 0, false,
            "Робот-пылесос с влажной уборкой и лазерной навигацией.",
            "Навигация: LDS (лазерная)\nВсасывание: 4000 Па\nУборка: сухая и влажная");

        return new Catalog(categories.Values.ToList(), brands.Values.ToList(), products, originalPrices);
    }
}
