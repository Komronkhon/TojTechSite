-- =====================================================================
--  TojTech — полезные запросы для отчётов администратора
-- =====================================================================

-- 1. Выручка по месяцам (без отменённых заказов)
SELECT date_trunc('month', "CreatedAt") AS "Месяц",
       count(*)                         AS "Заказов",
       sum("Total")                     AS "Выручка"
FROM "Orders"
WHERE "Status" <> 4
GROUP BY 1
ORDER BY 1;

-- 2. Топ-10 продаваемых товаров
SELECT oi."ProductName"            AS "Товар",
       sum(oi."Quantity")           AS "Продано, шт.",
       sum(oi."Quantity" * oi."UnitPrice") AS "Сумма"
FROM "OrderItems" oi
JOIN "Orders" o ON o."Id" = oi."OrderId"
WHERE o."Status" <> 4
GROUP BY oi."ProductName"
ORDER BY 2 DESC
LIMIT 10;

-- 3. Товары, которые заканчиваются (остаток 3 шт. и меньше)
SELECT p."Sku", p."Name", c."Name" AS "Категория", p."Stock"
FROM "Products" p
JOIN "Categories" c ON c."Id" = p."CategoryId"
WHERE p."IsActive" AND p."Stock" <= 3
ORDER BY p."Stock", p."Name";

-- 4. Количество товаров и средняя цена по категориям
SELECT c."Name" AS "Категория", count(p."Id") AS "Товаров", round(avg(p."Price"), 2) AS "Средняя цена"
FROM "Categories" c
LEFT JOIN "Products" p ON p."CategoryId" = c."Id" AND p."IsActive"
GROUP BY c."Name"
ORDER BY 2 DESC;

-- 5. Лучшие покупатели
SELECT u."FullName", u."Email", count(o."Id") AS "Заказов", sum(o."Total") AS "Сумма покупок"
FROM "Users" u
JOIN "Orders" o ON o."UserId" = u."Id" AND o."Status" <> 4
GROUP BY u."Id", u."FullName", u."Email"
ORDER BY 4 DESC
LIMIT 10;
