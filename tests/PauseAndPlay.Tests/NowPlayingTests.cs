namespace PauseAndPlay.Tests;

public class NowPlayingTests
{
    private readonly FakePlatform _platform = new();

    [Fact]
    public async Task Prefere_o_que_esta_tocando()
    {
        _platform.Add("Spotify.exe", PlaybackState.Paused).Info = new("Música", "Banda");
        _platform.Add("firefox.exe", PlaybackState.Playing).Info = new("Episódio 3", "Canal");

        Assert.Equal(new NowPlaying("Episódio 3", "Tocando · Firefox · Canal"), await NowPlaying.ReadAsync(_platform));
    }

    [Fact]
    public async Task Mostra_o_pausado_quando_nada_toca()
    {
        _platform.Add("Chrome", PlaybackState.Paused).Info = new("Episódio 3", "");

        Assert.Equal(new NowPlaying("Episódio 3", "Pausado · Chrome"), await NowPlaying.ReadAsync(_platform));
    }

    [Fact]
    public async Task Avisa_quando_o_player_nao_informa_o_titulo()
    {
        _platform.Add("MSEdge", PlaybackState.Playing);

        Assert.Equal("Título não informado pelo player", (await NowPlaying.ReadAsync(_platform)).Title);
    }

    [Fact]
    public async Task Sem_midia_mostra_nada_tocando()
    {
        Assert.Equal(NowPlaying.Nothing, await NowPlaying.ReadAsync(_platform));
        _platform.Add("Chrome", PlaybackState.Other);
        Assert.Equal(NowPlaying.Nothing, await NowPlaying.ReadAsync(_platform));
    }

    [Theory]
    [InlineData("308046B0AF4A39CB", "Firefox")]
    [InlineData("mpv.exe", "mpv")]
    [InlineData("A1B2C3D4", "")]
    public void Nome_do_app(string appId, string expected) =>
        Assert.Equal(expected, NowPlaying.FriendlyAppName(appId));
}
