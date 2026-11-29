using SkyLyrics.Core.Playback;

namespace SkyLyrics.Application.Playback;

public enum PlaybackSessionChangeKind
{
    Connected = 0,
    Disconnected = 1,
    TrackChanged = 2,
    PlaybackChanged = 3,
    TimelineChanged = 4
}

public sealed class PlaybackSessionChangedEventArgs(
    PlaybackSnapshot? snapshot,
    PlaybackSessionChangeKind changeKind) : EventArgs
{
    public PlaybackSnapshot? Snapshot { get; } = snapshot;

    public PlaybackSessionChangeKind ChangeKind { get; } = changeKind;
}

public interface IPlaybackSessionSource
{
    PlaybackSnapshot? Current { get; }

    event EventHandler<PlaybackSessionChangedEventArgs>? SnapshotChanged;
}

public sealed record PlaybackSessionDescriptor(
    string SourceAppUserModelId,
    string DisplayName,
    bool IsPlaying);

/// <summary>
/// Optional extension for playback sources that can expose and select live Windows media sessions.
/// </summary>
public interface ISelectablePlaybackSessionSource : IPlaybackSessionSource
{
    IReadOnlyList<PlaybackSessionDescriptor> AvailableSessions { get; }

    event EventHandler? AvailableSessionsChanged;
}

/// <summary>
/// Optional playback transport controls exposed by a media-session adapter.
/// Commands always target the selected live session and never capture or inspect audio.
/// </summary>
public interface IPlaybackSessionController
{
    Task<bool> TrySeekAsync(TimeSpan position, CancellationToken cancellationToken = default);
    Task<bool> TryPlayAsync(CancellationToken cancellationToken = default);
    Task<bool> TryPauseAsync(CancellationToken cancellationToken = default);
}
