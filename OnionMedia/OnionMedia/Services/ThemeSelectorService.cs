using System;
using System.Threading.Tasks;

using Microsoft.UI.Xaml;

using OnionMedia.Contracts.Services;
using OnionMedia.Core.Services;
using OnionMedia.Helpers;

namespace OnionMedia.Services
{
    public class ThemeSelectorService : IThemeSelectorService
    {
        private const string SettingsKey = "AppBackgroundRequestedTheme";
        private readonly ISettingsService settingsService;

        public ThemeSelectorService(ISettingsService settingsService)
        {
            this.settingsService = settingsService;
        }

        public ElementTheme Theme { get; set; } = ElementTheme.Default;

        public async Task InitializeAsync()
        {
            Theme = await LoadThemeFromSettingsAsync();
            await Task.CompletedTask;
        }

        public async Task SetThemeAsync(ElementTheme theme)
        {
            Theme = theme;

            await SetRequestedThemeAsync();
            await SaveThemeInSettingsAsync(Theme);
        }

        public async Task SetRequestedThemeAsync()
        {
            if (App.MainWindow.Content is FrameworkElement rootElement)
            {
                rootElement.RequestedTheme = Theme;
            }

            await Task.CompletedTask;
        }

        private async Task<ElementTheme> LoadThemeFromSettingsAsync()
        {
            ElementTheme cacheTheme = ElementTheme.Default;
            string themeName = settingsService.GetSetting(SettingsKey) as string;

            if (!string.IsNullOrEmpty(themeName))
            {
                Enum.TryParse(themeName, out cacheTheme);
            }

            return cacheTheme;
        }

        private async Task SaveThemeInSettingsAsync(ElementTheme theme)
        {
            settingsService.SetSetting(SettingsKey, theme.ToString());
            await Task.CompletedTask;
        }
    }
}
