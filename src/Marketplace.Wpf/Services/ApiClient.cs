using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Marketplace.Shared.Dtos;

namespace Marketplace.Wpf.Services;

/// <summary>Ошибка, понятная пользователю (текст из API или о недоступности сервера).</summary>
public class ApiClientException : Exception
{
    public HttpStatusCode? StatusCode { get; }

    public ApiClientException(string message, HttpStatusCode? statusCode = null) : base(message) =>
        StatusCode = statusCode;
}

/// <summary>
/// Единая точка общения с API. Подставляет JWT-токен текущего пользователя
/// и превращает ошибки HTTP в ApiClientException с нормальным текстом.
/// </summary>
public class ApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly Session _session;

    public ApiClient(string baseUrl, Session session)
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(15) };
        _session = session;
    }

    public Task<T> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);
    public Task<T> PostAsync<T>(string url, object? body = null) => SendAsync<T>(HttpMethod.Post, url, body);
    public Task<T> PutAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Put, url, body);
    public Task<T> PatchAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Patch, url, body);
    public Task<T> DeleteAsync<T>(string url) => SendAsync<T>(HttpMethod.Delete, url, null);

    public async Task PostAsync(string url, object? body = null)
    {
        using var _ = await SendRawAsync(HttpMethod.Post, url, body);
    }

    public async Task DeleteAsync(string url)
    {
        using var _ = await SendRawAsync(HttpMethod.Delete, url, null);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body)
    {
        using var response = await SendRawAsync(method, url, body);
        var result = await response.Content.ReadFromJsonAsync<T>(Json);
        return result ?? throw new ApiClientException("Сервер вернул пустой ответ.");
    }

    private async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        if (_session.Token is { } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiClientException("Сервер API недоступен. Проверьте, что запущен проект Marketplace.Api.");
        }
        catch (TaskCanceledException)
        {
            throw new ApiClientException("Сервер не ответил вовремя.");
        }

        if (response.IsSuccessStatusCode)
            return response;

        var message = await ReadErrorAsync(response);
        response.Dispose();
        throw new ApiClientException(message, response.StatusCode);
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // Если API прислал свой текст (например, «Неверный логин или пароль») — покажем его
            var text = await TryReadErrorTextAsync(response);
            return text ?? "Нужно войти в аккаунт (или сессия истекла).";
        }
        if (response.StatusCode == HttpStatusCode.Forbidden)
            return "Недостаточно прав для этого действия.";

        return await TryReadErrorTextAsync(response) ?? $"Ошибка сервера: {(int)response.StatusCode}.";
    }

    private static async Task<string?> TryReadErrorTextAsync(HttpResponseMessage response)
    {
        try
        {
            var raw = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(raw)) return null;

            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;

            // Наш формат: { "error": "..." }
            if (root.TryGetProperty("error", out var error))
                return error.GetString();

            // Стандартная ошибка валидации ASP.NET: { "title": "...", "errors": { "Field": ["..."] } }
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var lines = errors.EnumerateObject()
                    .SelectMany(p => p.Value.EnumerateArray().Select(v => v.GetString()))
                    .Where(s => !string.IsNullOrEmpty(s));
                return "Проверьте введённые данные:\n" + string.Join("\n", lines);
            }

            if (root.TryGetProperty("title", out var title))
                return title.GetString();
        }
        catch (JsonException)
        {
            // не JSON — вернём null
        }
        return null;
    }
}
