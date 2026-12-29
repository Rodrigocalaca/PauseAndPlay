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

    [Theory]
    [InlineData(VoiceCommand.VolumeUp, 20, 60, false, "Aumentar volume +20", "volume em 60%")]
    [InlineData(VoiceCommand.VolumeDown, 10, 40, true, "Diminuir volume -10", "volume em 40%, no mudo")]
    [InlineData(VoiceCommand.VolumeMax, 0, 100, false, "Volume máximo", "volume em 100%")]
    [InlineData(VoiceCommand.VolumeMedium, 0, 50, false, "Volume médio", "volume em 50%")]
    [InlineData(VoiceCommand.Mute, 0, 50, true, "Mutar", "volume em 50%, no mudo")]
    [InlineData(VoiceCommand.Unmute, 0, 50, false, "Desmutar", "volume em 50%")]
    public void Descreve_o_volume(VoiceCommand command, int amount, int level, bool muted, string title, string result) =>
        Assert.Equal(new LastCommand(title, $"21:05:09 · por voz · {result}"), LastCommand.FromVolume(
            new VoiceRequest(command, amount), true, new VolumeState(level, muted), new DateTime(2026, 1, 2, 21, 5, 9)));

    [Fact]
    public void Informa_quando_nao_ha_saida_de_audio() =>
        Assert.EndsWith("não foi possível mudar o volume",
            LastCommand.FromVolume(VoiceCommand.Mute, true, null, DateTime.Now).Details);
}
