# TojTech — интернет-магазин техники

Веб-приложение на **ASP.NET Core MVC (.NET 10)** + **Entity Framework Core** + **PostgreSQL 16**.
Покупатели могут искать товары, добавлять их в корзину и оформлять заказы, а администратор — управлять каталогом и заказами.

## Возможности

| Модуль | Что умеет |
|---|---|
| Каталог | категории, бренды, поиск, фильтр по цене/бренду/наличию, сортировка, постраничный вывод, карточка товара с характеристиками и похожими товарами |
| Корзина и заказы | корзина в сессии (после входа), проверка остатков, расчёт доставки, оформление заказа, письмо покупателю со списком товаров, «Мои заказы», отмена нового заказа |
| Учётные записи | регистрация, вход по cookie, роли «Покупатель» и «Администратор», хеширование паролей PBKDF2, блокировка |
| Админ-панель | сводка (выручка, заказы, остатки), товары с загрузкой изображений, категории, бренды, обработка заказов по статусам, пользователи |

## Структура

```
TojTech/
├── TojTech.sln
├── Dockerfile, docker-compose.yml, .env.example
├── deploy/            Caddyfile (HTTPS), backup.sh (резервные копии БД)
├── database/          schema.sql (структура БД), queries.sql (отчёты)
└── src/TojTech.Web/
    ├── Models/        сущности: Product, Category, Brand, User, Order, OrderItem
    ├── Data/          AppDbContext, репозитории EF Core, начальные данные
    ├── Repositories/  интерфейсы репозиториев и Unit of Work
    ├── Services/      бизнес-логика: каталог, корзина, заказы, аккаунты, админка
    ├── Controllers/   контроллеры магазина
    ├── Areas/Admin/   контроллеры и представления админ-панели
    ├── ViewModels/    модели представлений и форм
    ├── Views/         Razor-представления
    └── wwwroot/       CSS, JS, Bootstrap 5, изображения
```

## Запуск на своём компьютере (Windows, Visual Studio 2022)

1. Установите **.NET 10 SDK** и **PostgreSQL 16** (вместе с pgAdmin).
2. В pgAdmin создайте пользователя и базу (или выполните в SQL Shell):
   ```sql
   CREATE USER tojtech WITH PASSWORD 'tojtech_dev_password';
   CREATE DATABASE tojtech OWNER tojtech;
   ```
   Если пароль другой — поправьте `ConnectionStrings:Default` в `src/TojTech.Web/appsettings.json`.
3. Откройте `TojTech.sln` и нажмите **F5** (или в терминале: `dotnet run --project src/TojTech.Web`).
4. При первом запуске приложение само создаст таблицы, заполнит каталог (30 товаров) и создаст администратора:
   - логин: `admin@tojtech.tj`
   - пароль: `Admin123!` (**обязательно смените** в `appsettings.json` / переменных окружения перед публикацией)
5. Сайт: http://localhost:5080, админ-панель: http://localhost:5080/Admin

> Вместо установки PostgreSQL можно запустить только базу в Docker: `docker compose up -d db`
> (предварительно создайте файл `.env` из `.env.example` с `POSTGRES_PASSWORD=tojtech_dev_password`).

### Миграции (необязательно)

Структура БД создаётся автоматически. Если хотите вести историю изменений через миграции:
```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project src/TojTech.Web
```
После этого приложение при запуске будет применять миграции вместо автоматического создания.

## Бесплатная публикация (для сдачи проекта)

Пошаговая инструкция для бесплатных Render + Neon — в файле [DEPLOY_RENDER.md](DEPLOY_RENDER.md).

## Публикация в интернете (VPS + домен)

1. **Домен.** Купите домен (например, в зоне `.tj` у местного регистратора или `.com` у любого регистратора).
2. **Сервер.** Арендуйте VPS с Ubuntu 22.04/24.04 (достаточно 1–2 ГБ ОЗУ).
3. **DNS.** В панели регистратора создайте A-записи `@` и `www`, указывающие на IP-адрес сервера.
4. **Docker.** На сервере:
   ```bash
   curl -fsSL https://get.docker.com | sh
   ```
5. **Код.** Скопируйте проект на сервер (`git clone` из своего GitHub или через SFTP) в `/opt/tojtech`.
6. **Настройки.**
   ```bash
   cd /opt/tojtech
   cp .env.example .env
   nano .env        # укажите DOMAIN, POSTGRES_PASSWORD, ADMIN_PASSWORD
   ```
7. **Запуск.**
   ```bash
   docker compose up -d --build
   ```
   Caddy сам получит бесплатный SSL-сертификат — через минуту сайт будет открываться по `https://ваш-домен`.
8. **Обновление** после изменений в коде: `git pull && docker compose up -d --build`.
9. **Резервные копии:** `./deploy/backup.sh` (можно поставить в `crontab` на каждую ночь).

Полезные команды: `docker compose logs -f web` — журнал приложения, `docker compose ps` — состояние контейнеров.
