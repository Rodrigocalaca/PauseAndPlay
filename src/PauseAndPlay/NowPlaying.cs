namespace PauseAndPlay;

public sealed record MediaInfo(string Title, string Artist);

/// <summary>O conteúdo exibido na janela.</summary>
public sealed record NowPlaying(string Title, string Details)
{
    public static readonly NowPlaying Nothing = new("Nada tocando", "Abra um vídeo para ele aparecer aqui");

    public static async Task<NowPlaying> ReadAsync(IMediaPlatform platform)
    {
        var sessions = await platform.GetSessionsAsync();
        var session = sessions.FirstOrDefault(s => s.State == PlaybackState.Playing)
            ?? sessions.FirstOrDefault(s => s.State == PlaybackState.Paused);
        if (session is null)
        {
            return Nothing;
        }

        var state = session.State == PlaybackState.Playing ? "Tocando" : "Pausado";
        var info = await session.GetInfoAsync();
        var title = string.IsNullOrWhiteSpace(info.Title) ? "Título não informado pelo player" : info.Title.Trim();
        string[] details = [state, FriendlyAppName(session.AppId), info.Artist.Trim()];
        return new NowPlaying(title, string.Join(" · ", details.Where(d => d.Length > 0)));
    }

    /// <summary>Vazio quando o identificador não diz nada para uma pessoa.</summary>
    public static string FriendlyAppName(string appId)
    {
        (string Key, string Name)[] known =
        [
            ("chrome", "Chrome"), ("edge", "Edge"), ("firefox", "Firefox"), ("308046B0AF4A39CB", "Firefox"),
            ("brave", "Brave"), ("opera", "Opera"), ("netflix", "Netflix"), ("spotify", "Spotify"),
            ("vlc", "VLC"), ("zune", "Media Player"),
        ];
        foreach (var (key, name) in known)
        {
            if (appId.Contains(key, StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }
        }

        return appId.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? appId[..^4] : "";
    }
}
