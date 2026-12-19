# Публикация TojTech на бесплатном хостинге (Render + Neon)

Бесплатный хостинг для PHP-сайтов (например, Beget) не запускает ASP.NET Core и PostgreSQL.
Поэтому используются два бесплатных сервиса: **Render** — запускает приложение из Dockerfile,
**Neon** — даёт базу данных PostgreSQL. Банковская карта не нужна.

## 1. Код на GitHub
1. Создайте на https://github.com новый репозиторий, например `TojTech` (Public).
2. Загрузите в него содержимое папки проекта (папки `src`, `database`, `deploy`, файлы `Dockerfile`, `TojTech.sln` и т.д.):
   ```bash
   git init
   git add .
   git commit -m "TojTech"
   git branch -M main
   git remote add origin https://github.com/<ваш-логин>/TojTech.git
   git push -u origin main
   ```

## 2. База данных Neon
1. Зарегистрируйтесь на https://neon.com (можно через GitHub).
2. Create project → имя `tojtech`, регион — ближайший (например, Frankfurt).
3. На странице Connect выберите показ параметров подключения и запишите: **Host**, **Database** (обычно `neondb`), **User**, **Password**.

## 3. Приложение на Render
1. Зарегистрируйтесь на https://render.com через GitHub.
2. **New → Web Service** → выберите репозиторий `TojTech`. Render сам найдёт `Dockerfile`.
3. Name: `tojtech` (адрес будет `https://tojtech.onrender.com`, если имя свободно), Instance Type: **Free**.
4. В разделе **Environment Variables** добавьте:

   | Key | Value |
   |---|---|
   | `PORT` | `8080` |
   | `ConnectionStrings__Default` | `Host=<Host>;Database=<Database>;Username=<User>;Password=<Password>;SSL Mode=Require` |
   | `Admin__Email` | `admin@tojtech.tj` |
   | `Admin__Password` | придумайте надёжный пароль |

5. **Create Web Service**. Сборка занимает 5–10 минут. При первом запуске приложение само создаст таблицы в Neon и заполнит каталог.
6. Откройте выданный адрес — это ссылка для преподавателя. Админ-панель: `<адрес>/Admin`.

## Что важно знать
- Без посещений 15 минут бесплатный сервис Render «засыпает»; первое открытие после этого занимает до минуты. Перед проверкой откройте сайт заранее.
- Файловая система Render временная: картинки, загруженные через админку, пропадут при следующем обновлении. Стандартные картинки каталога входят в проект и не пропадают.
- Каждый `git push` в ветку `main` автоматически обновляет сайт.
- Если сборка упала — откройте вкладку **Logs** в Render и пришлите текст ошибки.
