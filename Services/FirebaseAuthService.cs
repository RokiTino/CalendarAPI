using System.Text.Json;
using System.Text;

namespace CalendarApi.Services;

public interface IFirebaseAuthService
{
    Task<(string? Token, string? Uid, string? Email)> RegisterAsync(string email, string password, string firstName, string lastName);
    Task<(string? Token, string? Uid, string? Email)> LoginAsync(string email, string password);
}

public class FirebaseAuthService : IFirebaseAuthService
{
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public FirebaseAuthService(IConfiguration configuration, HttpClient httpClient)
    {
        _configuration = configuration;
        _httpClient = httpClient;
        _apiKey = configuration["Firebase:ApiKey"] ?? throw new InvalidOperationException("Firebase ApiKey not configured");
    }

    public async Task<(string? Token, string? Uid, string? Email)> RegisterAsync(
        string email, string password, string firstName, string lastName)
    {
        try
        {
            var url = $"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={_apiKey}";
            var request = new { email, password, returnSecureToken = true };
            var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync(url, content);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException("Firebase registration failed");

            var json = await response.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(json);
            var token = doc.RootElement.GetProperty("idToken").GetString();
            var uid = doc.RootElement.GetProperty("localId").GetString();

            return (token, uid, email);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Firebase registration failed: {ex.Message}", ex);
        }
    }

    public async Task<(string? Token, string? Uid, string? Email)> LoginAsync(string email, string password)
    {
        try
        {
            var url = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={_apiKey}";
            var request = new { email, password, returnSecureToken = true };
            var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync(url, content);
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException($"Firebase login failed: {response.StatusCode} - {errorContent}");
            }

            var json = await response.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(json);
            var token = doc.RootElement.GetProperty("idToken").GetString();
            var uid = doc.RootElement.GetProperty("localId").GetString();

            return (token, uid, email);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Firebase login failed: {ex.Message}", ex);
        }
    }
}
