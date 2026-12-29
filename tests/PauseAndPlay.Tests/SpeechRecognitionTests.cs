using NAudio.Wave;

namespace PauseAndPlay.Tests;

public sealed class ModelFixture : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "PauseAndPlay.Tests-João-" + Guid.NewGuid().ToString("N"));

    public ModelFixture()
    {
        Directory.CreateDirectory(_dir);
        Model = new VoiceModel(ModelStore.EnsureExtracted(_dir));
    }

    public VoiceModel Model { get; }

    public void Dispose()
    {
        Model.Dispose();
        Directory.Delete(_dir, recursive: true);
    }
}

/// <summary>Áudio real (voz sintetizada) passando pelo modelo embutido, em blocos como no microfone.</summary>
public class SpeechRecognitionTests(ModelFixture fixture) : IClassFixture<ModelFixture>
{
    [Theory]
    [InlineData("maria-zed-pausar", VoiceCommand.Pause)]
    [InlineData("maria-zed-continuar", VoiceCommand.Resume)]
    [InlineData("daniel-zed-pausar", VoiceCommand.Pause)]
    [InlineData("daniel-zed-continuar", VoiceCommand.Resume)]
    public void Reconhece_comando_uma_unica_vez(string file, VoiceCommand expected) =>
        Assert.Equal([expected], WavFile.Recognize(fixture.Model, Fixture(file)));

    [Theory]
    [InlineData("aumentar-volume", VoiceCommand.VolumeUp, 10)]
    [InlineData("aumentar-volume-mais-vinte", VoiceCommand.VolumeUp, 20)]
    [InlineData("aumentar-volume-mais-vinte-e-cinco", VoiceCommand.VolumeUp, 25)]
    [InlineData("diminuir-volume", VoiceCommand.VolumeDown, 10)]
    [InlineData("diminuir-volume-menos-vinte", VoiceCommand.VolumeDown, 20)]
    [InlineData("volume-maximo", VoiceCommand.VolumeMax, 0)]
    [InlineData("volume-medio", VoiceCommand.VolumeMedium, 0)]
    [InlineData("mutar", VoiceCommand.Mute, 0)]
    [InlineData("desmutar", VoiceCommand.Unmute, 0)]
    public void Reconhece_comando_de_volume_uma_unica_vez(string file, VoiceCommand command, int amount) =>
        Assert.All(["maria", "daniel"], voice => Assert.Equal(
            [new VoiceRequest(command, amount)], WavFile.Recognize(fixture.Model, Fixture($"{voice}-zed-{file}"))));

    [Fact]
    public void Com_dialogo_ao_fundo_espera_o_numero_antes_de_aumentar() =>
        Assert.Equal([new VoiceRequest(VoiceCommand.VolumeUp, 20)], WavFile.Recognize(
            fixture.Model, Mix("daniel-conversa", "maria-zed-aumentar-volume-mais-vinte", backgroundGain: 0.1)));

    [Fact]
    public void Modelo_conhece_todas_as_palavras_da_gramatica()
    {
        var words = CommandInterpreter.Phrases.SelectMany(p => p.Split(' ')).Distinct();
        Assert.All(words, w => Assert.True(fixture.Model.Knows(w), w));
    }

    [Theory]
    [InlineData("maria-conversa")]
    [InlineData("daniel-conversa")]
    [InlineData("maria-conversa-volume")]
    [InlineData("daniel-conversa-volume")]
    [InlineData("maria-conversa-mudar")]
    [InlineData("daniel-conversa-mudar")]
    public void Dialogo_comum_nao_dispara_comando(string file) =>
        Assert.Empty(WavFile.Recognize(fixture.Model, Fixture(file)));

    [Theory]
    [InlineData("daniel-conversa", "maria-zed-pausar", VoiceCommand.Pause)]
    [InlineData("maria-conversa", "daniel-zed-pausar", VoiceCommand.Pause)]
    public void Reconhece_com_dialogo_mais_baixo_ao_fundo(string background, string voice, VoiceCommand expected) =>
        Assert.Equal([expected], WavFile.Recognize(fixture.Model, Mix(background, voice, backgroundGain: 0.1)));

    [Fact]
    public void Pausar_e_depois_continuar_na_mesma_escuta()
    {
        var pcm = Read("maria-zed-pausar").Concat(new byte[64000]).Concat(Read("maria-zed-continuar")).ToArray();
        Assert.Equal([VoiceCommand.Pause, VoiceCommand.Resume], WavFile.Recognize(fixture.Model, pcm));
    }

    internal static byte[] Mix(string background, string voice, double backgroundGain, int offsetSeconds = 2)
    {
        var mixed = Read(background);
        var speech = Read(voice);
        for (var i = 0; i + 1 < mixed.Length; i += 2)
        {
            var sample = BitConverter.ToInt16(mixed, i) * backgroundGain;
            var j = i - offsetSeconds * 32000;
            if (j >= 0 && j + 1 < speech.Length)
            {
                sample += BitConverter.ToInt16(speech, j);
            }

            BitConverter.TryWriteBytes(mixed.AsSpan(i), (short)Math.Clamp(sample, short.MinValue, short.MaxValue));
        }

        return mixed;
    }

    private static string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name + ".wav");

    private static byte[] Read(string name)
    {
        using var reader = new WaveFileReader(Fixture(name));
        var pcm = new byte[reader.Length];
        reader.ReadExactly(pcm);
        return pcm;
    }
}
