# GMWOG — онлайн-маркетплейс мелочёвки
Выполнили: Ульяненко Никита, Гуцалюк Александр, Худайбердин Марат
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

---

## 2. Архитектура

```
Marketplace.sln
├─ Database/                 SQL-скрипты (схема + тестовые данные)
└─ src/
   ├─ Marketplace.Shared/    DTO + константы (статусы, роли, правило 600 ₽)
   ├─ Marketplace.Api/
   │   ├─ Controllers/       тонкие контроллеры: принимают запрос → вызывают сервис
   │   ├─ Services/          бизнес-логика (заказы, корзина, каталог, отзывы…)
   │   ├─ Data/              сущности EF Core + DbContext
   │   ├─ Security/          хеширование паролей (PBKDF2) и выпуск JWT
   │   └─ Infrastructure/    единая обработка ошибок, получение Id пользователя
   └─ Marketplace.Wpf/
       ├─ Infrastructure/    ViewModelBase, RelayCommand, конвертеры
       ├─ Services/          ApiClient (HTTP + токен), Session, работа с картинками
       ├─ ViewModels/        логика страниц (MVVM), Admin/ — вкладки админки
       ├─ Views/             XAML-страницы, Admin/ — вкладки админки
       └─ Images/            фото товаров (в БД хранится только имя файла)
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

**Ограничения целостности в БД:**
- `CHECK (StockQuantity >= 0)` — остатки не уходят в минус;
- `CHECK` на заказе: доставка ⇒ есть адрес и нет ПВЗ; самовывоз ⇒ есть ПВЗ и нет адреса;
- `CHECK (Rating BETWEEN 1 AND 5)`, `UNIQUE (ProductId, UserId)` в отзывах;
- товары и ПВЗ **не удаляются** (на них ссылаются заказы): товар выключается флагом `IsAvailable`, ПВЗ — `IsActive`.

---

## 4. Бизнес-правила и где они в коде

| Правило | Где |
|---|---|
| Пароль хранится только как хеш PBKDF2-SHA256 + соль | `Api/Security/Security.cs` |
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

| Участник | Зона ответственности | Ветки |
|---|---|---|
| **Студент 1 — БД и безопасность** | схема 3НФ, ограничения, представления, тестовые данные; регистрация/вход, хеширование, JWT, роли | `feature/database`, `feature/api-auth` |
| **Студент 2 — бизнес-логика API** | каталог и фильтры, корзина, избранное, отзывы, заказы (правило 600 ₽, списание остатков, цена на момент покупки), админские эндпоинты | `feature/api-catalog`, `feature/api-orders`, `feature/api-admin` |
| **Студент 3 — WPF** | MVVM-инфраструктура, ApiClient, каталог, карточка товара, корзина, избранное, оформление, история, админ-панель | `feature/wpf-core`, `feature/wpf-shop`, `feature/wpf-admin` |

Общий проект `Marketplace.Shared` (DTO) делается первым и согласуется всеми — это «контракт» между API и клиентом.

---

