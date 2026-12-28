namespace PauseAndPlay;

public sealed record LastCommand(string Title, string Details)
{
    public static readonly LastCommand None = new("Nenhum ainda", "Diga \"Zed, pausar\" ou \"Zed, continuar\"");

    public static LastCommand From(VoiceCommand command, bool byVoice, PlaybackOutcome outcome, DateTime time)
    {
        var result = outcome switch
        {
            PlaybackOutcome.Done => "feito",
            PlaybackOutcome.NothingToDo when command == VoiceCommand.Pause => "não havia nada tocando",
            PlaybackOutcome.NothingToDo => "não havia nada pausado",
            PlaybackOutcome.KeySent => "tecla de mídia enviada",
            _ => "o player não aceitou",
        };
        return new LastCommand(
            command == VoiceCommand.Pause ? "Pausar" : "Continuar",
            $"{time:HH:mm:ss} · {(byVoice ? "por voz" : "pelo botão")} · {result}");
    }
}
