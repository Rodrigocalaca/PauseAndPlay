namespace PauseAndPlay;

public sealed record LastCommand(string Title, string Details)
{
    public static readonly LastCommand None = new("Nenhum ainda", "Diga \"Zed, pausar\" ou \"Zed, continuar\"");

    public static LastCommand From(VoiceRequest request, bool byVoice, PlaybackOutcome outcome, DateTime time) =>
        Create(request, byVoice, time, outcome switch
        {
            PlaybackOutcome.Done => "feito",
            PlaybackOutcome.NothingToDo when request.Command == VoiceCommand.Pause => "não havia nada tocando",
            PlaybackOutcome.NothingToDo => "não havia nada pausado",
            PlaybackOutcome.KeySent => "tecla de mídia enviada",
            _ => "o player não aceitou",
        });

    /// <param name="state">Nulo quando não foi possível mudar o volume.</param>
    public static LastCommand FromVolume(VoiceRequest request, bool byVoice, VolumeState? state, DateTime time) =>
        Create(request, byVoice, time, state switch
        {
            null => "não foi possível mudar o volume",
            { Muted: true } => $"volume em {state.Level}%, no mudo",
            _ => $"volume em {state.Level}%",
        });

    private static LastCommand Create(VoiceRequest request, bool byVoice, DateTime time, string result) =>
        new(TitleOf(request), $"{time:HH:mm:ss} · {(byVoice ? "por voz" : "pelo botão")} · {result}");

    private static string TitleOf(VoiceRequest request) => request.Command switch
    {
        VoiceCommand.Pause => "Pausar",
        VoiceCommand.Resume => "Continuar",
        VoiceCommand.VolumeUp => $"Aumentar volume +{request.Amount}",
        VoiceCommand.VolumeDown => $"Diminuir volume -{request.Amount}",
        VoiceCommand.VolumeMax => "Volume máximo",
        VoiceCommand.VolumeMedium => "Volume médio",
        VoiceCommand.Mute => "Mutar",
        VoiceCommand.Unmute => "Desmutar",
        _ => request.ToString(),
    };
}
