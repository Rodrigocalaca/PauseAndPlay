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
