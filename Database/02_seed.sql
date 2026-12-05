/* =====================================================================
   Тестовые данные для демонстрации
   Учётные записи:
     admin / admin123  — администратор
     user  / user123   — обычный пользователь
   ===================================================================== */
USE MarketplaceDb;
GO

INSERT INTO dbo.Roles (Id, Name) VALUES (1, N'User'), (2, N'Admin');

INSERT INTO dbo.OrderStatuses (Id, Name) VALUES
(1, N'Оформлен'),
(2, N'В обработке'),
(3, N'Передан в доставку'),
(4, N'Готов к выдаче'),
(5, N'Получен'),
(6, N'Отменён');

INSERT INTO dbo.DeliveryMethods (Id, Name) VALUES
(1, N'Доставка по адресу'),
(2, N'Самовывоз из ПВЗ');

INSERT INTO dbo.Users (Login, PasswordHash, RoleId) VALUES
(N'admin', N'PBKDF2$100000$81mhWHX4VeZxAWXg+0a7RQ==$2eu3XHYiHgoh3U4bbA/7ViIGlxdaNWCJiBNNl5nw8b8=', 2),
(N'user',  N'PBKDF2$100000$WDH/h6EEMABWEkZ0d2ftmQ==$oWMXqHBAz++UzM0/1ofdiwUlA/GeEdcNxfQnshee76o=', 1);

INSERT INTO dbo.Categories (Name, Description) VALUES
(N'Канцелярия',  N'Ручки, тетради, стикеры и прочая офисная мелочёвка'),
(N'Электроника', N'Кабели, зарядки, наушники и гаджеты'),
(N'Для дома',    N'Полезные мелочи для дома и кухни'),
(N'Снеки',       N'Чем похрустеть во время дедлайна'),
(N'Аксессуары',  N'Брелоки, чехлы, сумки');

INSERT INTO dbo.PickupPoints (Name, Address, WorkingHours, IsActive) VALUES
(N'ПВЗ «Арбат»',      N'г. Москва, ул. Арбат, д. 10',               N'09:00–21:00', 1),
(N'ПВЗ «Таганская»',  N'г. Москва, ул. Марксистская, д. 3',         N'10:00–22:00', 1),
(N'ПВЗ «ВДНХ»',       N'г. Москва, пр-т Мира, д. 119',              N'09:00–20:00', 1),
(N'ПВЗ «Старый»',     N'г. Москва, ул. Закрытая, д. 1',             N'—',           0);

INSERT INTO dbo.Products (Name, Description, Price, CategoryId, ImagePath, StockQuantity, PackQuantity, IsAvailable) VALUES
(N'Ручка гелевая чёрная',      N'Гелевая ручка 0,5 мм, пишет мягко, не мажет.',                         45.00,  1, N'pen.png',         120, NULL, 1),
(N'Набор ручек (10 шт.)',       N'Шариковые ручки синего цвета, упаковка.',                              190.00, 1, N'pens_pack.png',    40,  10,   1),
(N'Тетрадь в клетку 48 л.',     N'Тетрадь А5, обложка — мелованный картон.',                             75.00,  1, N'notebook.png',     200, NULL, 1),
(N'Стикеры неоновые',           N'Бумага для заметок 76×76, 5 цветов по 20 листов.',                     120.00, 1, N'stickers.png',     60,  100,  1),
(N'Кабель USB-C 1 м',           N'Кабель для зарядки и передачи данных, оплётка из нейлона.',            390.00, 2, N'cable.png',        35,  NULL, 1),
(N'Беспроводные наушники',      N'Bluetooth 5.3, до 6 часов работы, кейс с зарядкой.',                   2490.00,2, N'headphones.png',   12,  NULL, 1),
(N'Сетевое зарядное 20 Вт',     N'Быстрая зарядка USB-C Power Delivery.',                                890.00, 2, N'charger.png',      0,   NULL, 1),
(N'Кружка «Дедлайн»',           N'Керамическая кружка 350 мл.',                                          450.00, 3, N'mug.png',          25,  NULL, 1),
(N'Губки для посуды',           N'Поролоновые губки с абразивным слоем.',                                99.00,  3, N'sponges.png',      80,  5,    1),
(N'Светильник-ночник',          N'LED-ночник с датчиком движения, питание от батареек.',                 690.00, 3, N'lamp.png',         15,  NULL, 1),
(N'Чипсы со сметаной',          N'Картофельные чипсы, 140 г.',                                           149.00, 4, N'chips.png',        50,  NULL, 1),
(N'Батончики протеиновые',      N'Шоколадный вкус, 20 г белка в каждом.',                                540.00, 4, N'bars.png',         30,  6,    1),
(N'Брелок-открывашка',          N'Металлический брелок с открывалкой.',                                  150.00, 5, N'keychain.png',     70,  NULL, 1),
(N'Шоппер холщовый',            N'Сумка из плотного хлопка, 38×42 см.',                                  590.00, 5, N'bag.png',          20,  NULL, 0);

-- Отзывы (рейтинг товара считается из них)
INSERT INTO dbo.Reviews (ProductId, UserId, Rating, Comment) VALUES
(6, 2, 5, N'Звук отличный, держат заряд как обещано.'),
(1, 2, 4, N'Пишет хорошо, но быстро заканчивается.'),
(8, 2, 5, N'Лучшая кружка для сессии.'),
(11, 1, 3, N'Обычные чипсы.');

-- Пример заказа для истории (цена зафиксирована на момент покупки)
INSERT INTO dbo.Orders (UserId, CreatedAt, StatusId, DeliveryMethodId, DeliveryAddress, PickupPointId)
VALUES (2, DATEADD(DAY, -7, SYSDATETIME()), 5, 2, NULL, 1);
INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice) VALUES
(1, 1, 3, 40.00),     -- тогда ручка стоила 40, сейчас 45 — в заказе осталась старая цена
(1, 3, 2, 75.00);

INSERT INTO dbo.Orders (UserId, CreatedAt, StatusId, DeliveryMethodId, DeliveryAddress, PickupPointId)
VALUES (2, DATEADD(DAY, -2, SYSDATETIME()), 3, 1, N'г. Москва, ул. Ленина, д. 5, кв. 12', NULL);
INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice) VALUES
(2, 6, 1, 2490.00);

INSERT INTO dbo.Favorites (UserId, ProductId) VALUES (2, 10), (2, 12);
INSERT INTO dbo.CartItems (UserId, ProductId, Quantity) VALUES (2, 5, 1);
GO
