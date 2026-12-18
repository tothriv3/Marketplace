using Marketplace.Api.Services;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>Регистрация и вход. Доступно всем.</summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("register")]
    public Task<AuthResponse> Register(RegisterRequest request) => _auth.RegisterAsync(request);

    [HttpPost("login")]
    public Task<AuthResponse> Login(LoginRequest request) => _auth.LoginAsync(request);
}
