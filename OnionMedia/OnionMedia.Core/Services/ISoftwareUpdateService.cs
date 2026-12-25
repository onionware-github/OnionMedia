namespace OnionMedia.Core.Services;

public sealed record SoftwareUpdateInfo(string? Version);

/// <summary>
/// Provides software update functionality for different distribution channels.
/// </summary>
public interface ISoftwareUpdateService
{
    /// <summary>
    /// Checks whether updates are available.
    /// </summary>
    /// <returns>The available update information, or null if no update is available.</returns>
    Task<SoftwareUpdateInfo?> CheckForUpdateAsync();

    /// <summary>
    /// Downloads an update, or opens the download page for external update managers.
    /// </summary>
    /// <param name="progress">
    /// Reports the current download progress if internal updating is supported.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the update process.
    /// </param>
    Task StartUpdateProcessAsync(
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies a downloaded update and restarts the application.
    /// </summary>
    void ApplyDownloadedUpdateAndRestart();

    /// <summary>
    /// Indicates whether the application handles updates internally
    /// (e.g. Velopack) or relies on an external update manager (e.g. Microsoft Store).
    /// </summary>
    bool SupportsInternalUpdating { get; }
}