using System.Text.RegularExpressions;
using Marketplace.Api.Data;
using Marketplace.Api.Infrastructure;
using Marketplace.Api.Security;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
}

public class AuthService : IAuthService
{
    private static readonly Regex LoginRegex = new(@"^[A-Za-z0-9_.\-]{3,50}$", RegexOptions.Compiled);

    private readonly MarketplaceDbContext _db;
    private readonly JwtTokenService _tokens;

    public AuthService(MarketplaceDbContext db, JwtTokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var login = request.Login.Trim();

        if (!LoginRegex.IsMatch(login))
            throw ApiException.BadRequest("Логин: от 3 до 50 символов, латиница, цифры, точка, дефис или подчёркивание.");
        if (request.Password.Length < 6)
            throw ApiException.BadRequest("Пароль должен быть не короче 6 символов.");
        if (request.Password != request.ConfirmPassword)
            throw ApiException.BadRequest("Пароли не совпадают.");
        if (await _db.Users.AnyAsync(u => u.Login == login))
            throw ApiException.Conflict("Пользователь с таким логином уже существует.");

        var user = new User
        {
            Login = login,
            PasswordHash = PasswordHasher.Hash(request.Password),
            RoleId = RoleIds.User,
            CreatedAt = DateTime.Now
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return new AuthResponse
        {
            Token = _tokens.CreateToken(user.Id, user.Login, RoleNames.User),
            UserId = user.Id,
            Login = user.Login,
            Role = RoleNames.User
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var login = request.Login.Trim();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Login == login);

        // Одинаковое сообщение, чтобы не подсказывать, какие логины существуют
        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            throw ApiException.Unauthorized("Неверный логин или пароль.");

        return new AuthResponse
        {
            Token = _tokens.CreateToken(user.Id, user.Login, user.Role.Name),
            UserId = user.Id,
            Login = user.Login,
            Role = user.Role.Name
        };
    }
}
