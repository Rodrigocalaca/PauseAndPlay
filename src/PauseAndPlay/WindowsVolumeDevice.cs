using NAudio.CoreAudioApi;

namespace PauseAndPlay;

/// <summary>Procura a saída de áudio padrão a cada uso, porque ela muda ao ligar uma TV ou um fone.</summary>
public sealed class WindowsVolumeDevice : IVolumeDevice
{
    public int Level
    {
        get => Use(volume => (int)Math.Round(volume.MasterVolumeLevelScalar * 100));
        set => Use(volume => volume.MasterVolumeLevelScalar = value / 100f);
    }

    public bool Muted
    {
        get => Use(volume => volume.Mute);
        set => Use(volume => volume.Mute = value);
    }

    private static T Use<T>(Func<AudioEndpointVolume, T> action)
    {
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        return action(device.AudioEndpointVolume);
    }
}
