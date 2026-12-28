namespace PauseAndPlay.Tests;

public class LastCommandTests
{
    [Theory]
    [InlineData(VoiceCommand.Pause, true, PlaybackOutcome.Done, "Pausar", "21:05:09 · por voz · feito")]
    [InlineData(VoiceCommand.Resume, false, PlaybackOutcome.Done, "Continuar", "21:05:09 · pelo botão · feito")]
    [InlineData(VoiceCommand.Pause, true, PlaybackOutcome.NothingToDo, "Pausar", "21:05:09 · por voz · não havia nada tocando")]
    [InlineData(VoiceCommand.Resume, true, PlaybackOutcome.Failed, "Continuar", "21:05:09 · por voz · o player não aceitou")]
    public void Descreve_o_comando(VoiceCommand command, bool byVoice, PlaybackOutcome outcome, string title, string details) =>
        Assert.Equal(new LastCommand(title, details),
            LastCommand.From(command, byVoice, outcome, new DateTime(2026, 1, 2, 21, 5, 9)));
}
