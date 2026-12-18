using System.IO;
using System.Text.Json;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;

namespace Marketplace.Wpf.Services;

/// <summary>Текущий пользователь. Гость — когда Current == null.</summary>
public class Session
{
    public AuthResponse? Current { get; private set; }

    public string? Token => Current?.Token;
    public bool IsAuthenticated => Current is not null;
    public bool IsAdmin => Current?.Role == RoleNames.Admin;

    public event Action? Changed;

    public void SignIn(AuthResponse auth)
    {
        Current = auth;
        Changed?.Invoke();
    }

    public void SignOut()
    {
        Current = null;
        Changed?.Invoke();
    }
}

/// <summary>Работа с картинками товаров: они лежат в папке Images рядом с exe.</summary>
public static class ImageStorage
{
    public const string Placeholder = "no_image.png";

    public static string Folder => Path.Combine(AppContext.BaseDirectory, "Images");

    public static string GetFullPath(string? fileName) =>
        Path.Combine(Folder, string.IsNullOrWhiteSpace(fileName) ? Placeholder : Path.GetFileName(fileName));

    /// <summary>
    /// Копирует выбранную админом картинку в папку Images и возвращает имя файла для БД.
    /// Чтобы картинка попала в репозиторий, её нужно также положить в папку Images проекта.
    /// </summary>
    public static string Import(string sourcePath)
    {
        Directory.CreateDirectory(Folder);
        var name = Path.GetFileName(sourcePath);
        var target = Path.Combine(Folder, name);

        if (File.Exists(target) && !SameFile(sourcePath, target))
        {
            name = $"{Path.GetFileNameWithoutExtension(sourcePath)}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(sourcePath)}";
            target = Path.Combine(Folder, name);
        }

        if (!SameFile(sourcePath, target))
            File.Copy(sourcePath, target, overwrite: true);
        return name;
    }

    private static bool SameFile(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
}

/// <summary>Настройки клиента из appsettings.json.</summary>
public static class AppConfig
{
    public static string ApiBaseUrl { get; } = Load();

    private static string Load()
    {
        const string fallback = "http://localhost:5080/";
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(path)) return fallback;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            return doc.RootElement.TryGetProperty("ApiBaseUrl", out var url) && url.GetString() is { Length: > 0 } s
                ? s
                : fallback;
        }
        catch
        {
            return fallback;
        }
    }
}
