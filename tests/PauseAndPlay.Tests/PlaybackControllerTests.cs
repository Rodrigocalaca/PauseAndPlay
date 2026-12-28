namespace PauseAndPlay.Tests;

public class PlaybackControllerTests
{
    private readonly FakePlatform _platform = new();
    private readonly PlaybackController _controller;

    public PlaybackControllerTests() => _controller = new PlaybackController(_platform);

    [Fact]
    public async Task Pausar_pausa_o_que_esta_tocando()
    {
        var netflix = _platform.Add("netflix", PlaybackState.Playing);

        Assert.Equal(PlaybackOutcome.Done, await _controller.ExecuteAsync(VoiceCommand.Pause));
        Assert.Equal(PlaybackState.Paused, netflix.State);
    }

    [Fact]
    public async Task Pausar_duas_vezes_nao_da_play()
    {
        var netflix = _platform.Add("netflix", PlaybackState.Playing);

        await _controller.ExecuteAsync(VoiceCommand.Pause);
        Assert.Equal(PlaybackOutcome.NothingToDo, await _controller.ExecuteAsync(VoiceCommand.Pause));
        Assert.Equal(PlaybackState.Paused, netflix.State);
    }

    [Fact]
    public async Task Continuar_volta_o_que_foi_pausado_por_voz_e_nao_outro_app()
    {
        var spotify = _platform.Add("spotify", PlaybackState.Paused);
        var netflix = _platform.Add("netflix", PlaybackState.Playing);

        await _controller.ExecuteAsync(VoiceCommand.Pause);
        await _controller.ExecuteAsync(VoiceCommand.Resume);

        Assert.Equal(PlaybackState.Playing, netflix.State);
        Assert.Equal(PlaybackState.Paused, spotify.State);
    }

    [Fact]
    public async Task Continuar_funciona_quando_foi_pausado_na_mao()
    {
        var netflix = _platform.Add("netflix", PlaybackState.Paused);

        Assert.Equal(PlaybackOutcome.Done, await _controller.ExecuteAsync(VoiceCommand.Resume));
        Assert.Equal(PlaybackState.Playing, netflix.State);
    }

    [Fact]
    public async Task Continuar_com_algo_tocando_nao_mistura_audios()
    {
        _platform.Add("netflix", PlaybackState.Playing);
        var spotify = _platform.Add("spotify", PlaybackState.Paused);

        Assert.Equal(PlaybackOutcome.NothingToDo, await _controller.ExecuteAsync(VoiceCommand.Resume));
        Assert.Equal(PlaybackState.Paused, spotify.State);
    }

    [Fact]
    public async Task Informa_quando_o_player_recusa()
    {
        _platform.Add("netflix", PlaybackState.Playing).Refuses = true;

        Assert.Equal(PlaybackOutcome.Failed, await _controller.ExecuteAsync(VoiceCommand.Pause));
    }

    [Fact]
    public async Task Tecla_de_midia_so_quando_nao_ha_sessao()
    {
        Assert.Equal(PlaybackOutcome.KeySent, await _controller.ExecuteAsync(VoiceCommand.Pause));
        Assert.Equal(1, _platform.KeyPresses);

        _platform.Add("netflix", PlaybackState.Playing);
        await _controller.ExecuteAsync(VoiceCommand.Pause);
        Assert.Equal(1, _platform.KeyPresses);
    }
}
