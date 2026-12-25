/*
 * Copyright (C) 2022 Jaden Phil Nebel (Onionware)
 *
 * This file is part of OnionMedia.
 * OnionMedia is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License as published by the Free Software Foundation, version 3.

 * OnionMedia is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with OnionMedia. If not, see <https://www.gnu.org/licenses/>.
 */

using CommunityToolkit.Mvvm.DependencyInjection;

using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using OnionMedia.Contracts.Services;
using OnionMedia.Core.Models;
using OnionMedia.Core;
using OnionMedia.ViewModels;

using Windows.System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using OnionMedia.Core.Enums;
using OnionMedia.Core.Services;
using OnionMedia.Core.ViewModels;
using Microsoft.UI;
using System.Threading.Tasks;
using Windows.Services.Store;
using System.Collections.Generic;
using System;
using CommunityToolkit.Mvvm.Input;
using Windows.Foundation;
using System.Linq;
using System.Diagnostics;
using System.ComponentModel;

namespace OnionMedia.Views
{
	// TODO WTS: Change the icons and titles for all NavigationViewItems in ShellPage.xaml.
	[Microsoft.UI.Xaml.Data.Bindable]
	public sealed partial class ShellPage : Page, INotifyPropertyChanged
	{
		private readonly KeyboardAccelerator _altLeftKeyboardAccelerator = BuildKeyboardAccelerator(VirtualKey.Left, VirtualKeyModifiers.Menu);
		private readonly KeyboardAccelerator _backKeyboardAccelerator = BuildKeyboardAccelerator(VirtualKey.GoBack);
		private readonly bool navigateToDownloadPage = AppSettings.Instance.DownloaderPageIsOpen;

		private double pageWidth;
		private double pageHeight;
		private bool updateAvailable;
		private bool updateDownloading;
		private bool updateDownloaded;
		private bool updateFailed;
		private int updateProgress;
		private string? updateVersion;
		private string? currentVersion;

		public event PropertyChangedEventHandler PropertyChanged;

		public double PageWidth
		{
			get => pageWidth;
			private set => SetProperty(ref pageWidth, value, nameof(PageWidth));
		}

		public double PageHeight
		{
			get => pageHeight;
			private set => SetProperty(ref pageHeight, value, nameof(PageHeight));
		}

		public bool UpdateAvailable
		{
			get => updateAvailable;
			private set
			{
				var hasChanged = updateAvailable != value;
				SetProperty(ref updateAvailable, value, nameof(UpdateAvailable));
				if (hasChanged)
				{
					PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UpdateVersionText)));
					PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UpdateVersionVisibility)));
				}
				InstallUpdatesCommand?.NotifyCanExecuteChanged();
			}
		}

		public bool UpdateDownloading
		{
			get => updateDownloading;
			private set => SetUpdateState(ref updateDownloading, value, nameof(UpdateDownloading));
		}

		public bool UpdateDownloaded
		{
			get => updateDownloaded;
			private set => SetUpdateState(ref updateDownloaded, value, nameof(UpdateDownloaded));
		}

		public bool UpdateFailed
		{
			get => updateFailed;
			private set => SetUpdateState(ref updateFailed, value, nameof(UpdateFailed));
		}

		public int UpdateProgress
		{
			get => updateProgress;
			private set => SetUpdateState(ref updateProgress, value, nameof(UpdateProgress));
		}

		public Visibility UpdateProgressVisibility => UpdateDownloading ? Visibility.Visible : Visibility.Collapsed;

		public Visibility UpdateStatusVisibility => string.IsNullOrEmpty(UpdateStatusText) ? Visibility.Collapsed : Visibility.Visible;

		public string UpdateVersionText
		{
			get
			{
				return string.IsNullOrWhiteSpace(currentVersion) || string.IsNullOrWhiteSpace(updateVersion)
					? string.Empty
					: $"{currentVersion} → {updateVersion}";
			}
		}

		public Visibility UpdateVersionVisibility => string.IsNullOrEmpty(UpdateVersionText) ? Visibility.Collapsed : Visibility.Visible;

		public string UpdateFlyoutTitle => Localize(UpdateFailed ? "updateFlyout.FailedTitle" : UpdateDownloaded ? "updateFlyout.ReadyTitle" : "updateFlyout.Title");

		public string UpdateFlyoutSubtitle => Localize(
			UpdateFailed ? "updateFlyout.FailedSubtitle" :
			UpdateDownloaded ? "updateFlyout.ReadySubtitle" :
			UpdateDownloading ? "updateFlyout.DownloadingSubtitle" :
			UpdateService.SupportsInternalUpdating ? "updateFlyout.Subtitle" : "updateFlyout.StoreSubtitle");

		public string UpdateActionButtonContent => Localize(
			UpdateDownloading ? "updateFlyout.DownloadingButton" :
			UpdateDownloaded ? "updateFlyout.RestartButton" :
			UpdateFailed ? "updateFlyout.RetryButton" :
			UpdateService.SupportsInternalUpdating ? "updateFlyout.DownloadButton" : "updateFlyout.ActionButtonContent");

		public string UpdateStatusText
		{
			get
			{
				var resourceName =
					UpdateDownloading ? "updateFlyout.DownloadingStatus" :
					UpdateDownloaded ? "updateFlyout.ReadyStatus" :
					UpdateFailed ? "updateFlyout.FailedStatus" : string.Empty;
				return string.IsNullOrEmpty(resourceName) ? string.Empty : Localize(resourceName);
			}
		}

		public string UpdateProgressText => $"{UpdateProgress}%";

		private void SetProperty<T>(ref T field, T value, string propertyName)
		{
			if (Equals(field, value)) return;
			field = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}

		private void SetUpdateState<T>(ref T field, T value, string propertyName)
		{
			if (Equals(field, value)) return;
			field = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
			NotifyUpdateFlyoutPropertiesChanged();
		}

		private void NotifyUpdateFlyoutPropertiesChanged()
		{
			foreach (var propertyName in new[]
			{
				nameof(UpdateProgressVisibility), nameof(UpdateStatusVisibility), nameof(UpdateFlyoutTitle),
				nameof(UpdateFlyoutSubtitle), nameof(UpdateActionButtonContent), nameof(UpdateStatusText),
				nameof(UpdateVersionText), nameof(UpdateVersionVisibility),
				nameof(UpdateProgressText)
			})
			{
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
			}

			InstallUpdatesCommand?.NotifyCanExecuteChanged();
		}

		public ShellViewModel ViewModel { get; }
		private MediaViewModel MediaViewModel { get; }
		private YouTubeDownloaderViewModel DownloaderViewModel { get; }
		private IPCPower PcPowerService { get; }
		private ISoftwareUpdateService UpdateService { get; }
		private IStringResourceService StringResources { get; }

		private PCPowerOption desiredPowerOption;
		private bool executeOnError;

		public ShellPage(ShellViewModel viewModel, MediaViewModel mediaViewModel, YouTubeDownloaderViewModel downloaderViewModel, IPCPower pcPowerService, ISoftwareUpdateService updateService, IStringResourceService stringResources, IVersionService versionService)
		{
			ViewModel = viewModel;
			UpdateService = updateService;
			StringResources = stringResources;
			var version = versionService.GetCurrentVersion();
			currentVersion = $"{version.Major}.{version.Minor}.{version.Build}.{version.Revision}";
			InitializeComponent();
			ViewModel.NavigationService.Frame = shellFrame;
			ViewModel.NavigationViewService.Initialize(navigationView);
			PcPowerService = pcPowerService;
			MediaViewModel = mediaViewModel;
			DownloaderViewModel = downloaderViewModel;
			MediaViewModel.ConversionDone += ReactToProcessFinish;
			DownloaderViewModel.DownloadDone += ReactToProcessFinish;
			ActualThemeChanged += (_, _) => SetPowerIcon();
			if (AppSettings.Instance.CheckForUpdates)
				_ = CheckForUpdatesAsync();
		}

		private async Task CheckForUpdatesAsync()
		{
			try
			{
				var updateInfo = await UpdateService.CheckForUpdateAsync();
				if (updateVersion != updateInfo?.Version)
				{
					updateVersion = updateInfo?.Version;
					PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UpdateVersionText)));
					PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UpdateVersionVisibility)));
				}
				UpdateAvailable = updateInfo is not null;
				ViewModel.UpdateTipIsOpen = UpdateAvailable;
			}
			catch { Debug.WriteLine("Check for update failed."); }
		}

		[RelayCommand(CanExecute = nameof(CanInstallUpdates))]
		private async Task InstallUpdatesAsync()
		{
			if (UpdateDownloaded)
			{
				try
				{
					UpdateService.ApplyDownloadedUpdateAndRestart();
				}
				catch (Exception exception)
				{
					Debug.WriteLine($"Applying update failed: {exception}");
					UpdateDownloaded = false;
					UpdateFailed = true;
				}
				return;
			}

			if (!UpdateService.SupportsInternalUpdating)
			{
				await UpdateService.StartUpdateProcessAsync();
				return;
			}

			UpdateFailed = false;
			UpdateProgress = 0;
			UpdateDownloading = true;
			try
			{
				await UpdateService.StartUpdateProcessAsync(new Progress<int>(value => UpdateProgress = Math.Clamp(value, 0, 100)));

				UpdateProgress = 100;
				UpdateDownloaded = true;
			}
			catch (Exception exception)
			{
				Debug.WriteLine($"Update download failed: {exception}");
				UpdateFailed = true;
			}
			finally
			{
				UpdateDownloading = false;
			}
		}

		private bool CanInstallUpdates() =>
			!UpdateDownloading && UpdateAvailable;

		private string Localize(string resourceName) => StringResources.GetLocalized(resourceName.Replace('.', '/'));

		private void OnLoaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
		{
			// Keyboard accelerators are added here to avoid showing 'Alt + left' tooltip on the page.
			// More info on tracking issue https://github.com/Microsoft/microsoft-ui-xaml/issues/8
			KeyboardAccelerators.Add(_altLeftKeyboardAccelerator);
			KeyboardAccelerators.Add(_backKeyboardAccelerator);
			ConfigureTitleBar();

			if (AppSettings.Instance.StartPageType is StartPageType.DownloaderPage || (AppSettings.Instance.StartPageType is StartPageType.LastOpened && navigateToDownloadPage))
				shellFrame.Navigate(typeof(YouTubeDownloaderPage), null, new SuppressNavigationTransitionInfo());
		}

		private void ConfigureTitleBar()
		{
			AppTitleBar.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
			App.MainWindow.ExtendsContentIntoTitleBar = true;
			App.MainWindow.SetTitleBar(AppTitleBar);
		}

		private static KeyboardAccelerator BuildKeyboardAccelerator(VirtualKey key, VirtualKeyModifiers? modifiers = null)
		{
			var keyboardAccelerator = new KeyboardAccelerator() { Key = key };
			if (modifiers.HasValue)
			{
				keyboardAccelerator.Modifiers = modifiers.Value;
			}

			keyboardAccelerator.Invoked += OnKeyboardAcceleratorInvoked;
			return keyboardAccelerator;
		}

		private static void OnKeyboardAcceleratorInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
		{
			var navigationService = Ioc.Default.GetService<INavigationService>();
			var result = navigationService.GoBack();
			args.Handled = result;
		}

		private void Page_SizeChanged(object sender, Microsoft.UI.Xaml.SizeChangedEventArgs e)
		{
			PageWidth = e.NewSize.Width;
			PageHeight = e.NewSize.Height;
		}

		private void ShutdownBtn_OnClick(object sender, RoutedEventArgs e)
		{
			shutdownFlyout.PreferredPlacement = navigationView.DisplayMode is NavigationViewDisplayMode.Minimal ? TeachingTipPlacementMode.TopRight : TeachingTipPlacementMode.BottomLeft;
			ViewModel.ShutdownTipIsOpen = true;
			actionSelector.IsDropDownOpen = true;
			actionSelector.IsDropDownOpen = false;
		}

		private void ShutdownFlyout_OnCloseButtonClick(TeachingTip sender, object args)
		{
			ViewModel.SelectedPowerOption = desiredPowerOption;
			ViewModel.ExecuteOnError = executeOnError;
			ViewModel.ShutdownTipIsOpen = false;
		}

		private void ShutdownFlyout_OnActionButtonClick(TeachingTip sender, object args)
		{
			desiredPowerOption = ViewModel.SelectedPowerOption;
			executeOnError = ViewModel.ExecuteOnError;
			ViewModel.ShutdownTipIsOpen = false;
			SetPowerIcon();
		}

		private void NavigationView_OnDisplayModeChanged(NavigationView sender, NavigationViewDisplayModeChangedEventArgs args)
		{
			ViewModel.ShowHeaderPowerButton = sender.DisplayMode is NavigationViewDisplayMode.Minimal;
		}

		private void ReactToProcessFinish(object sender, bool errors)
		{
			if (desiredPowerOption is PCPowerOption.None ||
				(errors && !executeOnError) ||
				(sender is MediaViewModel && DownloaderViewModel.DownloadFileCommand.IsRunning) ||
				(sender is YouTubeDownloaderViewModel && MediaViewModel.StartConversionCommand.IsRunning))
			{
				return;
			}

			switch (desiredPowerOption)
			{
				case PCPowerOption.Shutdown:
					PcPowerService.Shutdown();
					return;

				case PCPowerOption.Hibernate:
					PcPowerService.Hibernate();
					return;

				case PCPowerOption.Sleep:
					PcPowerService.Standby();
					return;
			}
		}

		private void SetPowerIcon()
		{
			switch (desiredPowerOption)
			{
				case PCPowerOption.Shutdown:
					shutdownIcon.Glyph = "\uE7E8";
					shutdownIcon.Foreground = new SolidColorBrush(Colors.OrangeRed);
					return;

				case PCPowerOption.Hibernate:
					shutdownIcon.Glyph = "\uE823";
					shutdownIcon.Foreground = new SolidColorBrush(Colors.DarkOrange);
					return;

				case PCPowerOption.Sleep:
					shutdownIcon.Glyph = "\uE708";
					shutdownIcon.Foreground = new SolidColorBrush(Colors.DarkOrange);
					return;

				case PCPowerOption.None:
					shutdownIcon.Glyph = "\uE7E8";
					shutdownIcon.Foreground = (Brush)Application.Current.Resources["ApplicationForegroundThemeBrush"];
					return;
			}
		}

		private void UpdateBtn_OnClick(object sender, TappedRoutedEventArgs e)
		{
			ViewModel.UpdateTipIsOpen = true;
		}

		private void updateFlyout_CloseButtonClick(TeachingTip sender, object args)
		{
			ViewModel.UpdateTipIsOpen = false;
		}
	}
}
