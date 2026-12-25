using System;
using System.Threading;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;

namespace OnionMedia.Core.Services;

public class VeloSoftwareUpdateService : ISoftwareUpdateService
{
    private const string RepositoryUrl =
        "https://github.com/onionware-github/OnionMedia";

    private readonly Lazy<UpdateManager> _updateManager;

    private UpdateInfo? _availableUpdate;

    private UpdateManager UpdateManager => _updateManager.Value;

    public bool SupportsInternalUpdating => true;

    public VeloSoftwareUpdateService()
    {
        _updateManager = new(() =>
            new UpdateManager(
                new GithubSource(
                    RepositoryUrl,
                    accessToken: null,
                    prerelease: false)));
    }

    public async Task<SoftwareUpdateInfo?> CheckForUpdateAsync()
    {
#if DEBUG
        return null;
#endif
        _availableUpdate = await UpdateManager.CheckForUpdatesAsync();
        return _availableUpdate is null
            ? null
            : new SoftwareUpdateInfo(_availableUpdate.TargetFullRelease.Version.ToString());
    }

    public async Task StartUpdateProcessAsync(
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (_availableUpdate == null)
        {
            throw new InvalidOperationException(
                "No update is available. Call CheckForUpdateAsync first.");
        }

        await UpdateManager.DownloadUpdatesAsync(
            _availableUpdate,
            percentage => progress?.Report(percentage),
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
    }

    public void ApplyDownloadedUpdateAndRestart()
    {
        if (_availableUpdate == null)
        {
            throw new InvalidOperationException(
                "No update is available. Call CheckForUpdateAsync first.");
        }

        UpdateManager.ApplyUpdatesAndRestart(
            _availableUpdate.TargetFullRelease);
    }
}