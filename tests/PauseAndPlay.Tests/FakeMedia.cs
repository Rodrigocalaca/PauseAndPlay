namespace PauseAndPlay.Tests;

internal sealed class FakePlatform : IMediaPlatform
{
    private readonly List<IMediaSession> _sessions = [];
    public int KeyPresses { get; private set; }

    public FakeSession Add(string appId, PlaybackState state)
    {
        var session = new FakeSession(appId, state);
        _sessions.Add(session);
        return session;
    }

    public Task<IReadOnlyList<IMediaSession>> GetSessionsAsync() =>
        Task.FromResult<IReadOnlyList<IMediaSession>>(_sessions);

    public void PressPlayPauseKey() => KeyPresses++;
}

internal sealed class FakeSession(string appId, PlaybackState state) : IMediaSession
{
    public string AppId => appId;
    public PlaybackState State { get; private set; } = state;
    public bool Refuses { get; set; }
    public MediaInfo Info { get; set; } = new("", "");

    public Task<MediaInfo> GetInfoAsync() => Task.FromResult(Info);

    public Task<bool> PauseAsync() => Change(PlaybackState.Paused);
    public Task<bool> PlayAsync() => Change(PlaybackState.Playing);

    private Task<bool> Change(PlaybackState newState)
    {
        if (!Refuses)
        {
            State = newState;
        }

        return Task.FromResult(!Refuses);
    }
}
