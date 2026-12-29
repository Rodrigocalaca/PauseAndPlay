namespace PauseAndPlay;

/// <summary>O volume geral do Windows.</summary>
public interface IVolumeDevice
{
    /// <summary>De 0 a 100.</summary>
    int Level { get; set; }
    bool Muted { get; set; }
}

public sealed record VolumeState(int Level, bool Muted);

public sealed class VolumeController(IVolumeDevice device)
{
    public const int MediumLevel = 50;

    public static bool Handles(VoiceCommand command) => command is not (VoiceCommand.Pause or VoiceCommand.Resume);

    public VolumeState Execute(VoiceRequest request)
    {
        switch (request.Command)
        {
            case VoiceCommand.VolumeUp:
                SetAudible(Math.Min(100, device.Level + request.Amount));
                break;
            case VoiceCommand.VolumeDown:
                // Não tira do mudo: quem pede menos volume não espera que o som volte.
                device.Level = Math.Max(0, device.Level - request.Amount);
                break;
            case VoiceCommand.VolumeMax:
                SetAudible(100);
                break;
            case VoiceCommand.VolumeMedium:
                SetAudible(MediumLevel);
                break;
            case VoiceCommand.Mute:
                device.Muted = true;
                break;
            case VoiceCommand.Unmute:
                device.Muted = false;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(request), request.Command, "Não é um comando de volume.");
        }

        return new VolumeState(device.Level, device.Muted);
    }

    private void SetAudible(int level)
    {
        device.Level = level;
        device.Muted = false;
    }
}
