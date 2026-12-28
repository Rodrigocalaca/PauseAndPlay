using System.Runtime.InteropServices;
using Windows.Media.Control;
using SessionManager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace PauseAndPlay;

public sealed class WindowsMediaPlatform : IMediaPlatform
{
    private const byte VkMediaPlayPause = 0xB3;
    private const uint KeyUp = 0x0002;

    public async Task<IReadOnlyList<IMediaSession>> GetSessionsAsync()
    {
        var manager = await SessionManager.RequestAsync();
        var current = manager.GetCurrentSession()?.SourceAppUserModelId;
        return manager.GetSessions()
            .OrderByDescending(s => s.SourceAppUserModelId == current)
            .Select(IMediaSession (s) => new WindowsMediaSession(s))
            .ToList();
    }

    public void PressPlayPauseKey()
    {
        keybd_event(VkMediaPlayPause, 0, 0, 0);
        keybd_event(VkMediaPlayPause, 0, KeyUp, 0);
    }

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte key, byte scan, uint flags, nuint extraInfo);

    private sealed class WindowsMediaSession(Session session) : IMediaSession
    {
        public string AppId => session.SourceAppUserModelId;

        public PlaybackState State => session.GetPlaybackInfo()?.PlaybackStatus switch
        {
            Status.Playing => PlaybackState.Playing,
            Status.Paused => PlaybackState.Paused,
            _ => PlaybackState.Other,
        };

        public async Task<MediaInfo> GetInfoAsync()
        {
            var properties = await session.TryGetMediaPropertiesAsync();
            return new MediaInfo(properties?.Title ?? "", properties?.Artist ?? "");
        }

        public async Task<bool> PauseAsync() => await session.TryPauseAsync();

        public async Task<bool> PlayAsync() => await session.TryPlayAsync();
    }
}
