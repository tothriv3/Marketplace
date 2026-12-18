namespace Marketplace.Shared.Dtos;

public class RegisterRequest
{
    public string Login { get; set; } = "";
    public string Password { get; set; } = "";
    public string ConfirmPassword { get; set; } = "";
}

public class LoginRequest
{
    public string Login { get; set; } = "";
    public string Password { get; set; } = "";
}

public class AuthResponse
{
    public string Token { get; set; } = "";
    public int UserId { get; set; }
    public string Login { get; set; } = "";
    public string Role { get; set; } = "";
}

public class ErrorResponse
{
    public string Error { get; set; } = "";
}

/// <summary>Элемент простого справочника (статус заказа, способ получения).</summary>
public class LookupDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
