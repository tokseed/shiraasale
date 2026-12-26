# tokseed

Независимый маркетплейс новых вещей и вещей с историей. Покупатели могут искать и фильтровать объявления. Продавцы публикуют вещи, добавляют фото и отмечают проданные объявления. Администратор управляет категориями в личном кабинете.

## Системные требования

- **.NET SDK 11.0.101**, зафиксированный в [global.json](global.json). [Официальная загрузка .NET 11](https://dotnet.microsoft.com/en-us/download/dotnet/11.0)
- **Node.js 24.14.1** и npm 11.11.0 для воспроизводимой сборки интерфейса. В package.json указан минимум Node.js 24.14.
- SQLite поставляется с зависимостями приложения.
- Доступ к NuGet и npm для первичного восстановления зависимостей.

## Локальный запуск

Из корня проекта в первом терминале:

```bash
dotnet restore Tokseed.slnx
dotnet tool restore
dotnet ef database update --project backend/Tokseed.Api
ASPNETCORE_ENVIRONMENT=Development dotnet run --project backend/Tokseed.Api --urls http://127.0.0.1:5187
```

В PowerShell задайте `$env:ASPNETCORE_ENVIRONMENT = 'Development'` перед запуском. Backend также применяет ожидающие миграции при старте. В Development пустой каталог заполняется пятью категориями и четырьмя товарами. Повторный запуск с заполненной базой сохраняет существующие данные.

Во втором терминале:

```bash
cd frontend
npm ci
npm run dev
```

Откройте **http://localhost:5173**. Vite проксирует запросы к API на **http://127.0.0.1:5187**. Swagger UI доступен по **http://127.0.0.1:5187/swagger**, документ OpenAPI — по **http://127.0.0.1:5187/openapi/v1.json**.

### Окружение

| Переменная | Назначение |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | Development включает демонстрационные товары и Swagger UI. |
| `ConnectionStrings__Catalog` | Строка SQLite. По умолчанию `Data Source=tokseed.db;Foreign Keys=True`. Для сервера задайте абсолютный путь в постоянном каталоге. |
| `TOKSEED_API_TARGET` | Адрес backend для прокси Vite. При необходимости задайте в frontend/.env.local. |
| `Admin__Email`, `Admin__Password` | Учётные данные первого администратора. Укажите оба значения до регистрации пользователя с таким адресом. |

Передавайте пароль администратора через хранилище секретов или окружение. Требуются 10 символов, строчная и прописная буквы и цифра. В Production нужны HTTPS, один origin для интерфейса и API, постоянный файл SQLite и постоянное хранилище ключей ASP.NET Core Data Protection.

### Миграции и размещение

```bash
dotnet tool restore
dotnet ef migrations list --project backend/Tokseed.Api
dotnet ef database update --project backend/Tokseed.Api
npm --prefix frontend ci
npm --prefix frontend run build
mkdir -p backend/Tokseed.Api/wwwroot
cp -R frontend/dist/. backend/Tokseed.Api/wwwroot/
dotnet publish backend/Tokseed.Api -c Release
```

При смене модели создайте следующую миграцию командой `dotnet ef migrations add Имя --project backend/Tokseed.Api --output-dir Migrations`. Для размещения с несколькими экземплярами выполняйте миграции отдельным шагом перед запуском.

## Архитектура

- **Backend.** ASP.NET Core Web API, EF Core, SQLite, LINQ, ASP.NET Core Identity. Контроллеры описывают HTTP-контракт. Интерфейсы и сервисы реализуют операции каталога, слой Data хранит контекст и хранилище Identity. Ошибки сериализуются в ProblemDetails.
- **Цена.** API и модель используют decimal. SQLite хранит евроценты как INTEGER. Сортировка и фильтры выполняются в SQL. Максимум 9 999 999 999,99 €.
- **Связи.** У категории может быть несколько товаров. Внешний ключ запрещает удаление занятой категории. Фотография принадлежит объявлению и удаляется вместе с ним.
- **Identity.** Identity управляет хешированием паролей и сессиями. Cookie сессии имеют HttpOnly, в Production также Secure. Запись защищена antiforgery-токенами. Попытки входа и регистрации ограничены по IP.
- **Frontend.** React, строгий TypeScript, Vite, CSS, навигация через HTML History API. Фильтры и пагинация сохраняются в URL. Интерфейс получает данные через REST API.

## API

| Метод | Путь | Результат |
|---|---|---|
| GET | /api/categories | Список, 200 |
| GET | /api/categories/{id} | Категория, 200 |
| POST | /api/categories | Создание, 201 и Location, администратор |
| PUT | /api/categories/{id} | Обновление, 204, администратор |
| DELETE | /api/categories/{id} | Удаление, 204, администратор |
| GET | /api/products | Каталог, 200 |
| GET | /api/products/{id} | Товар, 200 |
| POST | /api/products | Создание, 201 и Location, требуется вход |
| PUT | /api/products/{id} | Обновление, 204, владелец |
| DELETE | /api/products/{id} | Удаление, 204, владелец |
| GET | /api/products/mine | Мои объявления, 200, требуется вход |
| GET | /api/products/{id}/seller | Отображаемое имя продавца, 200 |
| GET | /api/products/{id}/photo | Фото JPEG, 200 |
| POST | /api/products/{id}/photo | Загрузка поля file в multipart/form-data, 204, владелец |
| GET | /api/auth/csrf | Antiforgery token, 200 |
| POST | /api/auth/register | Регистрация и вход, 201 |
| POST | /api/auth/login | Вход, 200 |
| GET | /api/auth/me | Текущая сессия, 200 |
| POST | /api/auth/logout | Выход, 204 |

400 соответствует ошибке валидации, 401 — отсутствующей сессии, 403 — недостаточным правам, 404 — отсутствующему ресурсу, 409 — конфликту. Неожиданные ошибки возвращают обезличенный 500. Лимит входа и регистрации возвращает 429.

Комбинируемые параметры каталога: search, categoryId, condition=New|Used, minPrice, maxPrice, sort=price_asc|price_desc, page, pageSize. Без параметров пагинации сервер возвращает полный список. Если указан page или pageSize, второй параметр по умолчанию равен 1 или 24 соответственно. X-Total-Count содержит число записей до пагинации.

```bash
curl -i 'http://127.0.0.1:5187/api/products'
curl -i 'http://127.0.0.1:5187/api/products?condition=Used&minPrice=20&sort=price_asc&page=1&pageSize=8'
curl -i 'http://127.0.0.1:5187/api/categories/1'
```

Для записи используйте сессию и заголовок X-CSRF-TOKEN. После входа получите новый токен для текущего пользователя. Пример требует curl и jq.

```bash
api=http://127.0.0.1:5187/api
jar=$(mktemp)
csrf=$(curl -fsS -c "$jar" "$api/auth/csrf" | jq -r .token)
curl -i -b "$jar" -c "$jar" -H "X-CSRF-TOKEN: $csrf" -H 'Content-Type: application/json' \
  -d '{"name":"Продавец","email":"seller@example.test","password":"ExamplePass123","confirmPassword":"ExamplePass123"}' "$api/auth/register"
csrf=$(curl -fsS -b "$jar" -c "$jar" "$api/auth/csrf" | jq -r .token)
curl -i -b "$jar" -H "X-CSRF-TOKEN: $csrf" -H 'Content-Type: application/json' \
  -d '{"name":"Сумка","description":"Хлопок","price":25.95,"categoryId":1,"condition":"Used","status":"Active"}' "$api/products"
rm "$jar"
```

Допустимы JPEG, PNG и WebP до 5 МиБ и 16 мегапикселей. Сервер декодирует изображение, удаляет метаданные и сохраняет его как JPEG. [Лицензия ImageSharp](https://sixlabors.com/pricing/)

## Проверки

```bash
dotnet build Tokseed.slnx
dotnet test Tokseed.slnx
npm --prefix frontend ci
npm --prefix frontend run build
```

Интеграционные тесты используют отдельный временный файл SQLite и ASP.NET WebApplicationFactory. Они проверяют контракт CRUD, валидацию, ограничение удаления, сочетания фильтров, порядок цен, пагинацию и сохранение данных.

В среде разработки чистый локальный клон прошёл npm ci и production-сборку Vite. Для backend проверены совместимая offline-сборка на .NET 10.0.301, 46 запросов через ASP.NET-конвейер внутри процесса и чтение после повторного открытия SQLite. Целевая сборка .NET 11, xUnit, Swagger UI, обработка загруженных фото и браузерные сценарии требуют отдельного прогона. Статус проверок перечислен в [TASKS.md](TASKS.md).

## Авторская графика

Утверждённый макет находится в [images/concept/homepage.png](images/concept/homepage.png). Исходные и подготовленные рисунки перечислены в [images/README.md](images/README.md). Vite копирует нужные файлы в dist/assets из символических ссылок в frontend/public/assets. Для рабочей копии Git под Windows включите поддержку символических ссылок. Заставка открывается один раз за сеанс вкладки, а CSS учитывает prefers-reduced-motion. Оригинальное сердце открывает окно входа или кабинет.

## Ограничения и развитие

Текущая версия поддерживает одно фото на объявление, одну валюту и один локальный файл базы. Покупка начинается с запроса продавцу. Платежи, доставка, чат и отдельное подтверждение email при регистрации остаются за пределами релиза. Для роста каталога можно добавить полнотекстовый поиск, объектное хранилище фотографий и выделенную реляционную базу.

## Обновление интерфейса и аккаунта

Авторские файлы подключаются из [frontend/src/artwork](frontend/src/artwork/README.md).
Избранное сохраняется на сервере. Запросы на покупку доступны владельцу объявления в кабинете и содержат email покупателя после его согласия.
Обычный каталог доступен без аккаунта. Для отладки используйте GET http://127.0.0.1:5187/api/products напрямую, затем GET http://localhost:5173/api/products через Vite. При другом порте задайте TOKSEED_API_TARGET в frontend/.env.local.

Для восстановления пароля настройте SMTP с STARTTLS. Задайте SMTP-настройки через серверное окружение.

- Smtp__Host, Smtp__Port (по умолчанию 587), Smtp__From.
- Smtp__Username и Smtp__Password, если провайдер требует авторизацию.
- Smtp__PublicUrl — публичный HTTPS-адрес этого сайта.
- Настройте постоянное хранилище ASP.NET Core Data Protection. Ссылка сброса действует один час.

Для ручного запуска браузерной регрессии на отдельной Development-базе установите Playwright в frontend и запустите backend и Vite. Тест создаёт тестовые аккаунты. Скриншоты записываются при заданном TOKSEED_SCREENSHOTS.

```bash
cd frontend
npm install --no-save --package-lock=false playwright
npx playwright install chromium
TOKSEED_SCREENSHOTS=/tmp/tokseed-screens node ui-regression.mjs
```

## Приёмка по заданию 1

Backend запускается отдельно от frontend. Для проверки всех 10 маршрутов CRUD через HTTP используйте временную SQLite и тестового администратора. Пример для Bash/Zsh, из корня проекта:

```bash
export ASPNETCORE_ENVIRONMENT=Development
audit_dir=$(mktemp -d)
export ConnectionStrings__Catalog="Data Source=$audit_dir/catalog.db;Foreign Keys=True"
export Admin__Email=reviewer@example.test
read -r -s 'Admin__Password?Временный пароль администратора: ' # Zsh
export Admin__Password
dotnet run --project backend/Tokseed.Api --urls http://127.0.0.1:5187 &
api_pid=$!
# Когда в журнале появится Now listening, выполните:
python3 scripts/check_catalog.py
kill "$api_pid"
unset Admin__Password Admin__Email ConnectionStrings__Catalog
```

В Bash вместо строки с `read` используйте `read -r -s -p 'Временный пароль администратора: ' Admin__Password`. Для скрипта нужен Python 3, дополнительные пакеты не требуются. Он проверяет списки, чтение по ID, создание с Location, обновление, удаление, валидацию и ответы 404/409. Скрипт создаёт и удаляет собственные тестовые записи. Если backend работает на другом адресе, задайте `TOKSEED_API_URL`.
