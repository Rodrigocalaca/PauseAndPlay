namespace PauseAndPlay.Tests;

public class VolumeControllerTests
{
    [Theory]
    [InlineData(VoiceCommand.VolumeUp, 10, 40, 50)]
    [InlineData(VoiceCommand.VolumeUp, 20, 95, 100)]
    [InlineData(VoiceCommand.VolumeDown, 10, 40, 30)]
    [InlineData(VoiceCommand.VolumeDown, 20, 5, 0)]
    [InlineData(VoiceCommand.VolumeMax, 0, 40, 100)]
    [InlineData(VoiceCommand.VolumeMedium, 0, 90, 50)]
    public void Muda_o_volume_sem_passar_dos_limites(VoiceCommand command, int amount, int before, int after)
    {
        var device = new FakeVolume { Level = before };

        var state = new VolumeController(device).Execute(new VoiceRequest(command, amount));

        Assert.Equal(new VolumeState(after, false), state);
        Assert.Equal(after, device.Level);
    }

    [Theory]
    [InlineData(VoiceCommand.VolumeUp, false)]
    [InlineData(VoiceCommand.VolumeMax, false)]
    [InlineData(VoiceCommand.VolumeMedium, false)]
    [InlineData(VoiceCommand.Unmute, false)]
    [InlineData(VoiceCommand.VolumeDown, true)]
    [InlineData(VoiceCommand.Mute, true)]
    public void So_diminuir_e_mutar_mantem_o_mudo(VoiceCommand command, bool muted)
    {
        var device = new FakeVolume { Level = 40, Muted = true };

        new VolumeController(device).Execute(new VoiceRequest(command, 10));

        Assert.Equal(muted, device.Muted);
    }

    [Fact]
    public void Mutar_e_desmutar_preservam_o_nivel()
    {
        var volume = new VolumeController(new FakeVolume { Level = 40 });

        Assert.Equal(new VolumeState(40, true), volume.Execute(VoiceCommand.Mute));
        Assert.Equal(new VolumeState(40, false), volume.Execute(VoiceCommand.Unmute));
    }

    [Theory]
    [InlineData(VoiceCommand.Pause, false)]
    [InlineData(VoiceCommand.Resume, false)]
    [InlineData(VoiceCommand.VolumeUp, true)]
    [InlineData(VoiceCommand.Mute, true)]
    public void Pausar_e_continuar_nao_sao_comandos_de_volume(VoiceCommand command, bool handled) =>
        Assert.Equal(handled, VolumeController.Handles(command));

    private sealed class FakeVolume : IVolumeDevice
    {
        public int Level { get; set; }
        public bool Muted { get; set; }
    }
}
