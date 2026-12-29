namespace PauseAndPlay.Tests;

public class CommandInterpreterTests
{
    [Theory]
    [InlineData("zé di pausar", VoiceCommand.Pause)]
    [InlineData("zé de pausar", VoiceCommand.Pause)]
    [InlineData("zé di continuar", VoiceCommand.Resume)]
    [InlineData("[unk] eu zé de continuar [unk]", VoiceCommand.Resume)]
    [InlineData("zé di pausar zé di continuar", VoiceCommand.Resume)]
    public void Reconhece_comando_precedido_de_zed(string text, VoiceCommand expected) =>
        Assert.Equal(expected, CommandInterpreter.FindInText(text));

    [Theory]
    [InlineData("")]
    [InlineData("pausar")]
    [InlineData("continuar")]
    [InlineData("zé di")]
    [InlineData("zé pausar")]
    [InlineData("di pausar")]
    [InlineData("te ver pausar")]
    [InlineData("zé di que pausar")]
    [InlineData("pausar zé di")]
    public void Ignora_texto_sem_o_comando_completo(string text) =>
        Assert.Null(CommandInterpreter.FindInText(text));

    [Theory]
    [InlineData(0.9, 0.9, 0.1, true)]
    [InlineData(0.9, 0.5, 0.1, false)]
    [InlineData(0.5, 0.9, 0.1, false)]
    [InlineData(0.9, 0.9, 2.0, false)]
    public void Exige_confianca_e_proximidade(double wake, double command, double gap, bool accepted)
    {
        RecognizedWord[] words =
        [
            new("zé", wake, 0, 0.2),
            new("di", 0.45, 0.2, 0.4),
            new("pausar", command, 0.4 + gap, 1 + gap),
        ];

        Assert.Equal(accepted ? VoiceCommand.Pause : null, CommandInterpreter.Find(words));
    }

    [Theory]
    [InlineData("zé di aumentar volume", VoiceCommand.VolumeUp, 10)]
    [InlineData("zé di aumentar o volume", VoiceCommand.VolumeUp, 10)]
    [InlineData("zé de aumentar volume mais vinte", VoiceCommand.VolumeUp, 20)]
    [InlineData("zé di aumentar volume trinta", VoiceCommand.VolumeUp, 30)]
    [InlineData("zé di aumentar volume em cinco [unk]", VoiceCommand.VolumeUp, 5)]
    [InlineData("zé di aumentar volume mais vinte e cinco", VoiceCommand.VolumeUp, 25)]
    [InlineData("zé di aumentar volume mais vinte cinco", VoiceCommand.VolumeUp, 25)]
    [InlineData("zé di aumentar volume vinte e", VoiceCommand.VolumeUp, 20)]
    [InlineData("zé di aumentar volume [unk]", VoiceCommand.VolumeUp, 10)]
    [InlineData("zé di diminuir volume", VoiceCommand.VolumeDown, 10)]
    [InlineData("zé di diminuir o volume menos quinze", VoiceCommand.VolumeDown, 15)]
    [InlineData("zé di diminuir volume mais cem", VoiceCommand.VolumeDown, 100)]
    [InlineData("zé di volume máximo", VoiceCommand.VolumeMax, 0)]
    [InlineData("zé di volume no médio", VoiceCommand.VolumeMedium, 0)]
    [InlineData("zé di lutar", VoiceCommand.Mute, 0)]
    [InlineData("zé di silenciar", VoiceCommand.Mute, 0)]
    [InlineData("zé di dês lutar", VoiceCommand.Unmute, 0)]
    [InlineData("zé di ativar o som", VoiceCommand.Unmute, 0)]
    public void Reconhece_comandos_de_volume(string text, VoiceCommand command, int amount) =>
        Assert.Equal(new VoiceRequest(command, amount), CommandInterpreter.FindInText(text));

    [Theory]
    [InlineData("aumentar volume mais vinte")]
    [InlineData("zé aumentar volume")]
    [InlineData("zé di volume")]
    [InlineData("zé di aumentar")]
    [InlineData("zé di aumentar volume mais")]
    [InlineData("zé di aumentar volume mais continuar")]
    [InlineData("lutar")]
    [InlineData("zé lutar")]
    [InlineData("zé de mudar")]
    public void Ignora_volume_incompleto_ou_sem_zed(string text) =>
        Assert.Null(CommandInterpreter.FindInText(text));

    [Theory]
    [InlineData(0.5, 0.1, null)] // número duvidoso: não chuta a quantidade
    [InlineData(0.9, 0.1, 20)]
    [InlineData(0.9, 2.0, 10)] // número dito bem depois é outra fala
    public void Numero_exige_confianca_e_proximidade(double confidence, double gap, int? amount)
    {
        RecognizedWord[] words =
        [
            new("zé", 0.9, 0, 0.2),
            new("di", 0.45, 0.2, 0.4),
            new("aumentar", 0.9, 0.4, 1),
            new("volume", 0.9, 1, 1.5),
            new("vinte", confidence, 1.5 + gap, 2 + gap),
        ];

        Assert.Equal(amount, CommandInterpreter.Find(words)?.Amount);
    }

    [Fact]
    public void Le_resultado_do_vosk()
    {
        var words = CommandInterpreter.ParseResult(
            """{"result":[{"conf":0.97,"end":0.5,"start":0.3,"word":"vê"}],"text":"vê"}""");

        Assert.Equal([new RecognizedWord("vê", 0.97, 0.3, 0.5)], words);
        Assert.Empty(CommandInterpreter.ParseResult("""{"text":""}"""));
    }

    [Fact]
    public void Gramatica_mantem_acentos_porque_o_vosk_nao_decodifica_escapes()
    {
        Assert.Contains("zé di pausar", CommandInterpreter.BuildGrammar());
        Assert.DoesNotContain("\\u", CommandInterpreter.BuildGrammar());
    }
}
