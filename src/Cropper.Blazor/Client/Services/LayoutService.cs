using Cropper.Blazor.Client.Enums;
using Cropper.Blazor.Client.Services.UserPreferences;
using MudBlazor;

namespace Cropper.Blazor.Client.Services;

public class LayoutService
{
    private readonly IUserPreferencesService _userPreferencesService;
    private UserPreferences.UserPreferences UserPreferences = null!;
    private bool SystemDarkMode;
    public event EventHandler MajorUpdateOccured = null!;

    public DarkLightMode CurrentDarkLightMode { get; private set; }

    public bool IsDarkMode { get; private set; }

    public bool ObserveSystemThemeChange { get; private set; }

    public MudTheme CurrentTheme { get; private set; } = null!;

    public LayoutService(IUserPreferencesService userPreferencesService) =>
        _userPreferencesService = userPreferencesService;

    /// <summary>
    /// Updates the dark mode state based on user preference and, optionally, the system's dark mode setting.
    /// </summary>
    /// <param name="systemMode">The current system dark mode setting. If <c>null</c>, the existing known system mode is used.</param>
    public void UpdateDarkModeState(bool? systemMode = null)
    {
        if (systemMode.HasValue)
        {
            SystemDarkMode = systemMode.Value;
        }

        IsDarkMode = CurrentDarkLightMode switch
        {
            DarkLightMode.Dark => true,
            DarkLightMode.Light => false,
            _ => SystemDarkMode,
        };
    }

    public async Task ApplyUserPreferencesAsync()
    {
        var loadedPreferences = await _userPreferencesService.LoadUserPreferences();

        if (loadedPreferences is null)
        {
            UserPreferences = new()
            {
                DarkLightTheme = DarkLightMode.System,
            };
            await _userPreferencesService.SaveUserPreferences(UserPreferences);
        }
        else
        {
            UserPreferences = loadedPreferences;
            CurrentDarkLightMode = UserPreferences.DarkLightTheme;
            UpdateDarkModeState();
        }
    }

    /// <summary>
    /// Handles changes in the system's dark mode setting.
    /// </summary>
    /// <param name="isSystemDarkMode"><c>true</c> if the system is in dark mode, otherwise <c>false</c>.</param>
    public Task OnSystemModeChangedAsync(bool isSystemDarkMode)
    {
        SystemDarkMode = isSystemDarkMode;
        UpdateDarkModeState();
        OnMajorUpdateOccurred();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Cycles through the available dark/light mode options (System, Light, Dark) and saves the new preference.
    /// </summary>
    public async Task CycleDarkLightModeAsync()
    {
        CurrentDarkLightMode = CurrentDarkLightMode switch
        {
            DarkLightMode.System => DarkLightMode.Light,
            DarkLightMode.Light => DarkLightMode.Dark,
            DarkLightMode.Dark => DarkLightMode.System,
            _ => DarkLightMode.System, // Default case, should not happen.
        };

        ObserveSystemThemeChange = CurrentDarkLightMode == DarkLightMode.System;
        UpdateDarkModeState();

        UserPreferences.DarkLightTheme = CurrentDarkLightMode;
        await _userPreferencesService.SaveUserPreferences(UserPreferences);
        OnMajorUpdateOccurred();
    }

    public void SetBaseTheme(MudTheme theme)
    {
        CurrentTheme = theme;
        OnMajorUpdateOccurred();
    }

    public BasePage GetDocsBasePage(string uri)
    {
        string path = new Uri(uri).AbsolutePath;

        if (path.Contains("/demo", StringComparison.OrdinalIgnoreCase))
        {
            return BasePage.Demo;
        }
        else if (path.Contains("/examples", StringComparison.OrdinalIgnoreCase))
        {
            return BasePage.Examples;
        }
        else if (path.Contains("/api", StringComparison.OrdinalIgnoreCase))
        {
            return BasePage.Api;
        }
        else if (path.Contains("/migration", StringComparison.OrdinalIgnoreCase))
        {
            return BasePage.Migration;
        }
        else if (path.Contains("/about", StringComparison.OrdinalIgnoreCase))
        {
            return BasePage.About;
        }
        else if (path.Contains("/releases", StringComparison.OrdinalIgnoreCase))
        {
            return BasePage.Releases;
        }
        else if (path.Equals("/", StringComparison.Ordinal))
        {
            return BasePage.Home;
        }
        else
        {
            return BasePage.None;
        }
    }

    private void OnMajorUpdateOccurred() => MajorUpdateOccured?.Invoke(this, EventArgs.Empty);
}
