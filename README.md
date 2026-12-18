# GMWOG — онлайн-маркетплейс мелочёвки

Практическая работа №4: **БД (3НФ) + REST API + WPF-клиент**.

| Часть | Технологии |
|---|---|
| База данных | MS SQL Server, скрипты в `Database/` |
| API | ASP.NET Core 8 Web API, EF Core 8, JWT, Swagger |
| Клиент | WPF (.NET 8), MVVM без сторонних библиотек |
| Общие модели | `Marketplace.Shared` — DTO и бизнес-константы, общие для API и WPF |

---

## 1. Как запустить

### Что нужно
- **Visual Studio 2022** (нагрузки «ASP.NET и веб-разработка» и «Разработка классических приложений .NET»)
- **.NET 8 SDK**
- **SQL Server** (Express или Developer) + SSMS

### Шаги
1. **База данных.** В SSMS по очереди выполнить:
   - `Database/01_schema.sql` — создаёт БД `MarketplaceDb`, таблицы, ограничения, представления;
   - `Database/02_seed.sql` — тестовые данные.
2. **Строка подключения.** В `src/Marketplace.Api/appsettings.json` по умолчанию:
   `Server=localhost;Database=MarketplaceDb;Trusted_Connection=True;TrustServerCertificate=True`
   - если у вас SQL Server Express — замените `localhost` на `.\SQLEXPRESS`.
3. **Запуск обоих проектов.** В Visual Studio: ПКМ по решению → «Настроить запускаемые проекты» → «Несколько запускаемых проектов» → `Marketplace.Api` и `Marketplace.Wpf` = «Запуск».
   - API поднимется на `http://localhost:5080`, Swagger: `http://localhost:5080/swagger`.
   - адрес API для клиента задаётся в `src/Marketplace.Wpf/appsettings.json`.
4. **Вход.** Тестовые учётки:

| Роль | Логин | Пароль |
|---|---|---|
| Администратор | `admin` | `admin123` |
| Пользователь | `user` | `user123` |

> Из консоли: `dotnet run --project src/Marketplace.Api` и в другом окне `dotnet run --project src/Marketplace.Wpf`.

### Запуск на macOS (Apple Silicon) и Windows на ARM
SQL Server не ставится на ARM-процессоры, поэтому база запускается в Docker на Маке, а API и WPF — в Windows-виртуалке.

1. Docker Desktop → **Settings → General** → включить «Use Rosetta for x86_64/amd64 emulation on Apple Silicon».
2. Запустить SQL Server:
   ```bash
   docker run -d --name sql-market --platform linux/amd64 \
     -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=Gmwog_Pass2026" \
     -p 1434:1433 -v market-data:/var/opt/mssql --restart unless-stopped \
     mcr.microsoft.com/mssql/server:2022-latest
   ```
3. Создать базу (из папки проекта):
   ```bash
   docker cp Database/01_schema.sql sql-market:/tmp/
   docker cp Database/02_seed.sql sql-market:/tmp/
   docker exec sql-market /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P 'Gmwog_Pass2026' -C -f 65001 -i /tmp/01_schema.sql
   docker exec sql-market /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P 'Gmwog_Pass2026' -C -f 65001 -i /tmp/02_seed.sql
   ```
4. В Windows-ВМ узнать IP Мака (`ipconfig` → основной шлюз, последняя цифра `.1`) и проверить порт: `Test-NetConnection <IP> -Port 1434`.
5. В `src/Marketplace.Api/appsettings.json` указать:
   `Server=<IP>,1434;Database=MarketplaceDb;User Id=sa;Password=Gmwog_Pass2026;TrustServerCertificate=True`
6. Открыть решение в Visual Studio в ВМ и запустить `Marketplace.Api` + `Marketplace.Wpf`.

### Тесты
Модульные тесты (xUnit) лежат в `tests/Marketplace.Tests`: хеширование паролей, правило 600 ₽, вычисляемые поля DTO.
- Visual Studio: **Тест → Обозреватель тестов → Запустить все**;
- консоль: `dotnet test`.

---

## 2. Архитектура

```
Marketplace.sln
├─ Database/                 SQL-скрипты (схема + тестовые данные)
├─ src/
│  ├─ Marketplace.Shared/    DTO + константы (статусы, роли, правило 600 ₽)
│  ├─ Marketplace.Api/
│  │   ├─ Controllers/       тонкие контроллеры: принимают запрос → вызывают сервис
│  │   ├─ Services/          бизнес-логика (заказы, корзина, каталог, отзывы…)
│  │   ├─ Data/              сущности EF Core + DbContext
│  │   ├─ Security/          PasswordHasher (PBKDF2) и JwtTokenService
│  │   └─ Infrastructure/    единая обработка ошибок, получение Id пользователя
│  └─ Marketplace.Wpf/
│      ├─ Infrastructure/    ViewModelBase, RelayCommand, конвертеры
│      ├─ Services/          ApiClient (HTTP + токен), Session, работа с картинками
│      ├─ ViewModels/        логика страниц (MVVM), Admin/ — вкладки админки
│      ├─ Views/             XAML-страницы, Admin/ — вкладки админки
│      └─ Images/            фото товаров (в БД хранится только имя файла)
└─ tests/
   └─ Marketplace.Tests/     модульные тесты (xUnit)
```

**Поток запроса:** WPF View → ViewModel → `ApiClient` (HTTP + JWT) → Controller → Service → EF Core → SQL Server.

**Почему так:**
- **Слои в API** — контроллер не знает про SQL, сервис не знает про HTTP. Логику легко объяснить и проверить.
- **Общий проект Shared** — API и клиент используют одни и те же DTO, поэтому поля не расходятся.
- **MVVM** — в code-behind только `InitializeComponent` (и передача пароля из `PasswordBox`, т.к. его нельзя привязать).
- **Навигация** — страница = ViewModel, нужный View подставляется через `DataTemplate` в `App.xaml`.

---

## 3. База данных (3НФ)

```mermaid
erDiagram
    Roles ||--o{ Users : ""
    Users ||--o{ CartItems : ""
    Users ||--o{ Favorites : ""
    Users ||--o{ Reviews : ""
    Users ||--o{ Orders : ""
    Categories ||--o{ Products : ""
    Products ||--o{ CartItems : ""
    Products ||--o{ Favorites : ""
    Products ||--o{ Reviews : ""
    Products ||--o{ OrderItems : ""
    Orders ||--|{ OrderItems : ""
    OrderStatuses ||--o{ Orders : ""
    DeliveryMethods ||--o{ Orders : ""
    PickupPoints ||--o{ Orders : ""
```

| Таблица | Назначение |
|---|---|
| `Roles` | роли: User, Admin |
| `Users` | логин + **хеш** пароля (`PBKDF2$итерации$соль$хеш`) |
| `Categories` | категории товаров |
| `Products` | цена, описание, фото (имя файла), остаток, штук в упаковке, доступность |
| `CartItems` | корзина (PK = пользователь + товар) |
| `Favorites` | избранное (PK = пользователь + товар) |
| `Reviews` | оценка 1–5 + текст; один отзыв от пользователя на товар |
| `PickupPoints` | ПВЗ, флаг «работает» |
| `OrderStatuses`, `DeliveryMethods` | справочники статусов и способов получения |
| `Orders` | дата, пользователь, статус, способ, адрес **или** ПВЗ |
| `OrderItems` | товар, количество, **цена на момент покупки** |

**Как обосновать 3НФ на защите:**
- **1НФ** — все поля атомарны, нет списков в одной ячейке (категории, статусы, товары заказа — отдельные строки).
- **2НФ** — в таблицах с составным ключом (`CartItems`, `Favorites`, `OrderItems`) каждое поле зависит от всего ключа.
- **3НФ** — нет транзитивных зависимостей: название статуса, роли, категории, адрес ПВЗ лежат в справочниках, а не копируются в заказы и товары.
- **Производные данные не хранятся:** средний рейтинг считается из `Reviews` (`vw_ProductRatings`), сумма заказа — из `OrderItems` (`vw_OrderTotals`).
- `OrderItems.UnitPrice` — **не дубль** `Products.Price`: это отдельный факт «по какой цене купили», он не должен меняться вслед за товаром.

**Ограничения целостности в БД:**
- `CHECK (StockQuantity >= 0)` — остатки не уходят в минус;
- `CHECK` на заказе: доставка ⇒ есть адрес и нет ПВЗ; самовывоз ⇒ есть ПВЗ и нет адреса;
- `CHECK (Rating BETWEEN 1 AND 5)`, `UNIQUE (ProductId, UserId)` в отзывах;
- товары и ПВЗ **не удаляются** (на них ссылаются заказы): товар выключается флагом `IsAvailable`, ПВЗ — `IsActive`.

---

## 4. Бизнес-правила и где они в коде

| Правило | Где |
|---|---|
| Пароль хранится только как хеш PBKDF2-SHA256 + соль | `Api/Security/PasswordHasher.cs` |
| При регистрации пароль вводится дважды | `AuthService.RegisterAsync`, `RegisterViewModel` |
| Гость видит каталог, поиск, фильтры, отзывы | публичные `GET` в контроллерах |
| Нельзя купить недоступный товар или больше остатка | `CartService`, `OrderService.CreateOrderAsync` |
| Списание остатка атомарное (`UPDATE … WHERE Stock >= qty`) | `OrderService.CreateOrderAsync` |
| Доставка по адресу — от 600 ₽, иначе только ПВЗ | `BusinessRules` (Shared), `OrderService.ValidateDeliveryAsync` |
| Цена в заказе фиксируется на момент покупки | `OrderItem.UnitPrice` |
| Отмена заказа возвращает товар на склад | `OrderService.ChangeStatusAsync` |
| Пользователь может отменить заказ в статусе «Оформлен» | `OrderService.CancelByUserAsync` |
| Средний рейтинг считается из всех оценок | `Mapping.ToProductDto` |

---

## 5. API

Swagger: `http://localhost:5080/swagger` → «Authorize» → вставить токен из `/api/auth/login`.

| Метод | Адрес | Кто |
|---|---|---|
| POST | `/api/auth/register`, `/api/auth/login` | все |
| GET | `/api/products?search=&categoryId=&minPrice=&maxPrice=&onlyAvailable=&sort=` | все |
| GET | `/api/products/{id}`, `/api/products/{id}/reviews` | все |
| GET | `/api/categories`, `/api/pickup-points`, `/api/lookups/order-statuses` | все |
| POST | `/api/products/{id}/reviews` | пользователь |
| GET/POST/PUT/DELETE | `/api/cart`, `/api/cart/{productId}` | пользователь |
| GET/POST/DELETE | `/api/favorites/{productId}`, POST `/api/favorites/{id}/move-to-cart` | пользователь |
| POST | `/api/orders/checkout` (вся корзина), `/api/orders/buy-now` (один товар) | пользователь |
| GET | `/api/orders?sort=newest\|oldest`, `/api/orders/{id}` | пользователь |
| POST | `/api/orders/{id}/cancel` | пользователь |
| POST/PUT | `/api/products`, `/api/products/{id}` | админ |
| PATCH | `/api/products/{id}/stock`, `/api/products/{id}/availability` | админ |
| POST/PUT | `/api/categories`, `/api/pickup-points` | админ |
| GET/PATCH | `/api/admin/orders`, `/api/admin/orders/{id}/status` | админ |
| GET/DELETE | `/api/admin/reviews`, `/api/admin/reviews/{id}` | админ |

Ошибки всегда приходят в виде `{ "error": "понятный текст" }`, клиент показывает его в окне.

---

## 6. Распределение задач (3 человека)

| Участник | Зона ответственности | Ветка |
|---|---|---|
| **Студент 1 — БД и безопасность** | схема 3НФ, ограничения, представления, тестовые данные; регистрация/вход, хеширование, JWT, роли | `feature/backend` |
| **Студент 2 — бизнес-логика API** | каталог и фильтры, корзина, избранное, отзывы, заказы (правило 600 ₽, списание остатков, цена на момент покупки), эндпоинты администратора, модульные тесты | `feature/backend` |
| **Студент 3 — WPF** | MVVM-инфраструктура, ApiClient, каталог, карточка товара, корзина, избранное, оформление, история, панель администратора | `feature/wpf` |

Общий проект `Marketplace.Shared` (DTO) делается первым и согласуется всеми — это «контракт» между API и клиентом.

---

## 7. Работа с Git

**Ветки:**
- `main` — только рабочие версии для сдачи;
- `develop` — сюда сливаются готовые части через Pull Request;
- `feature/backend` — база данных и API;
- `feature/wpf` — клиент WPF.

**Порядок:**
```bash
git checkout develop
git pull
git checkout feature/backend
git merge develop                 # подтянуть изменения коллег
# ...работа, небольшие коммиты...
git add .
git commit -m "API: оформление заказа, правило 600 ₽"
git push origin feature/backend
# → Pull Request в develop, ревью другим участником, merge
```

**Pull Request в develop:**
1. `feature/backend` — общие модели, БД, API;
2. `feature/wpf` — клиент покупателя и панель администратора;
3. `feature/backend` — модульные тесты и исправления по их итогам;
4. `feature/wpf` — исправления по итогам отладки, README.

Релиз: Pull Request `develop` → `main`.

---

## 8. Сценарий демонстрации

1. Открыть приложение **гостем** → каталог, поиск «руч», фильтр по категории и цене, открыть товар и отзывы.
2. Нажать «В корзину» → предложит войти → **зарегистрироваться** (пароль дважды).
3. Добавить товар в **избранное**, перенести его в корзину.
4. В корзине поменять количество, удалить лишнее → **оформить на сумму < 600 ₽** → доступен только ПВЗ.
5. «Купить сейчас» наушники (> 600 ₽) → **доставка по адресу**.
6. **История заказов** → сортировка → открыть состав заказа.
7. Оставить **отзыв** → рейтинг товара пересчитался.
8. Войти **админом** → поднять цену ручки → у старого заказа №1 цена осталась 40 ₽.
9. Сменить статус заказа, выключить товар, добавить категорию и ПВЗ, удалить отзыв.
