using System.Text.Json;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Client.Services.UserPreferences;

public interface IUserPreferencesService
{
    /// <summary>
    /// Saves UserPreferences in local storage.
    /// </summary>
    /// <param name="userPreferences">The userPreferences to save in local storage.</param>
    public Task SaveUserPreferences(UserPreferences userPreferences);

    /// <summary>
    /// Loads UserPreferences from local storage.
    /// </summary>
    /// <returns>UserPreferences object, or null when no settings were found.</returns>
    public Task<UserPreferences?> LoadUserPreferences();
}

public class UserPreferencesService(IJSRuntime jsRuntime) : IUserPreferencesService
{
    private const string Key = "userPreferences";
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task SaveUserPreferences(UserPreferences userPreferences)
    {
        try
        {
            string json = JsonSerializer.Serialize(userPreferences, SerializerOptions);
            await jsRuntime.InvokeVoidAsync("localStorage.setItem", Key, json);
        }
        catch (JSException)
        {
            // Ignore storage access errors in restricted browsing contexts.
        }
        catch (InvalidOperationException)
        {
            // Ignore during static prerendering when JS interop is unavailable.
        }
    }

    public async Task<UserPreferences?> LoadUserPreferences()
    {
        try
        {
            string? json = await jsRuntime.InvokeAsync<string?>("localStorage.getItem", Key);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<UserPreferences>(json, SerializerOptions);
        }
        catch (JSException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
