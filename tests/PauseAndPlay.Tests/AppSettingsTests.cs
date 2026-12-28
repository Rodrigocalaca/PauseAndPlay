namespace PauseAndPlay.Tests;

public class AppSettingsTests : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    public void Dispose() => File.Delete(_path);

    [Fact]
    public void Salva_e_carrega_o_microfone()
    {
        new AppSettings { Microphone = "Microfone do sofá" }.Save(_path);
        Assert.Equal("Microfone do sofá", AppSettings.Load(_path).Microphone);
    }

    [Fact]
    public void Arquivo_corrompido_ou_ausente_usa_o_padrao()
    {
        File.WriteAllText(_path, "{ quebrado");
        Assert.Null(AppSettings.Load(_path).Microphone);
        Assert.Null(AppSettings.Load(_path + ".nao-existe").Microphone);
    }
}
