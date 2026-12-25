using OnionMedia.Core.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.Services.Store;
using Windows.System;

namespace OnionMedia.Services;

sealed class SoftwareUpdateService : ISoftwareUpdateService
{
	private StoreContext context;

	public bool SupportsInternalUpdating => false;

	public async Task<SoftwareUpdateInfo?> CheckForUpdateAsync()
	{
#if DEBUG
		return null;
#endif
		context ??= StoreContext.GetDefault();

		// Get the updates that are available.
		var updates = await context.GetAppAndOptionalStorePackageUpdatesAsync();

		return updates?.Count > 0 ? new SoftwareUpdateInfo(null) : null;
	}

	public async Task StartUpdateProcessAsync(IProgress<int>? progress = null, CancellationToken cancellationToken = default)
	{
		await Launcher.LaunchUriAsync(new("ms-windows-store://pdp/?productid=9n252njjqb65"));
	}

	public void ApplyDownloadedUpdateAndRestart()
	{
		//Store manages application updates
	}
}
