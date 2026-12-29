namespace PauseAndPlay;

public enum VoiceCommand
{
    Pause,
    Resume,
    VolumeUp,
    VolumeDown,
    VolumeMax,
    VolumeMedium,
    Mute,
    Unmute,
}

/// <summary>Um comando e, para aumentar ou diminuir o volume, de quantos pontos.</summary>
public sealed record VoiceRequest(VoiceCommand Command, int Amount = 0)
{
    public static implicit operator VoiceRequest(VoiceCommand command) => new(command);

    public override string ToString() => Amount == 0 ? Command.ToString() : $"{Command} {Amount}";
}
