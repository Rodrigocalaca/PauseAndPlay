namespace PauseAndPlay;

public enum PlaybackState
{
    Playing,
    Paused,
    Other,
}

public interface IMediaSession
{
    string AppId { get; }
    PlaybackState State { get; }
    Task<MediaInfo> GetInfoAsync();
    Task<bool> PauseAsync();
    Task<bool> PlayAsync();
}

public interface IMediaPlatform
{
    /// <summary>Sessões de mídia abertas; a que o Windows considera atual vem primeiro.</summary>
    Task<IReadOnlyList<IMediaSession>> GetSessionsAsync();

    /// <summary>Simula a tecla play/pause, para players que não registram sessão no Windows.</summary>
    void PressPlayPauseKey();
}

public enum PlaybackOutcome
{
    Done,
    NothingToDo,
    KeySent,
    Failed,
}

public sealed class PlaybackController(IMediaPlatform platform)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private HashSet<string> _pausedByUs = [];

    public async Task<PlaybackOutcome> ExecuteAsync(VoiceCommand command)
    {
        await _gate.WaitAsync();
        try
        {
            var sessions = await platform.GetSessionsAsync();
            if (sessions.Count == 0)
            {
                platform.PressPlayPauseKey();
                return PlaybackOutcome.KeySent;
            }

            return command == VoiceCommand.Pause ? await PauseAsync(sessions) : await ResumeAsync(sessions);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<PlaybackOutcome> PauseAsync(IReadOnlyList<IMediaSession> sessions)
    {
        var playing = sessions.Where(s => s.State == PlaybackState.Playing).ToList();
        if (playing.Count == 0)
        {
            return PlaybackOutcome.NothingToDo;
        }

        var paused = new HashSet<string>();
        foreach (var session in playing)
        {
            if (await session.PauseAsync())
            {
                paused.Add(session.AppId);
            }
        }

        if (paused.Count == 0)
        {
            return PlaybackOutcome.Failed;
        }

        _pausedByUs = paused;
        return PlaybackOutcome.Done;
    }

    private async Task<PlaybackOutcome> ResumeAsync(IReadOnlyList<IMediaSession> sessions)
    {
        // Já há algo tocando: continuar outra sessão misturaria dois áudios.
        if (sessions.Any(s => s.State == PlaybackState.Playing))
        {
            return PlaybackOutcome.NothingToDo;
        }

        var paused = sessions.Where(s => s.State == PlaybackState.Paused).ToList();
        var target = paused.FirstOrDefault(s => _pausedByUs.Contains(s.AppId)) ?? paused.FirstOrDefault();
        if (target is null)
        {
            return PlaybackOutcome.NothingToDo;
        }

        return await target.PlayAsync() ? PlaybackOutcome.Done : PlaybackOutcome.Failed;
    }
}
