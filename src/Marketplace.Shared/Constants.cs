namespace Marketplace.Shared;

/// <summary>Названия ролей (совпадают с таблицей Roles).</summary>
public static class RoleNames
{
    public const string User = "User";
    public const string Admin = "Admin";
}

/// <summary>Id ролей в таблице Roles.</summary>
public static class RoleIds
{
    public const int User = 1;
    public const int Admin = 2;
}

/// <summary>Id статусов заказа в таблице OrderStatuses.</summary>
public static class OrderStatusIds
{
    public const int Created = 1;      // Оформлен
    public const int Processing = 2;   // В обработке
    public const int Shipped = 3;      // Передан в доставку
    public const int ReadyForPickup = 4; // Готов к выдаче
    public const int Received = 5;     // Получен
    public const int Cancelled = 6;    // Отменён
}

/// <summary>Id способов получения в таблице DeliveryMethods.</summary>
public static class DeliveryMethodIds
{
    public const int Courier = 1;  // Доставка по адресу
    public const int Pickup = 2;   // Самовывоз из ПВЗ
}

/// <summary>Бизнес-правила, общие для API и клиента.</summary>
public static class BusinessRules
{
    /// <summary>С этой суммы доступна доставка по адресу. Меньше — только ПВЗ.</summary>
    public const decimal CourierDeliveryMinAmount = 600m;

    public static bool IsCourierAllowed(decimal orderTotal) => orderTotal >= CourierDeliveryMinAmount;
}
