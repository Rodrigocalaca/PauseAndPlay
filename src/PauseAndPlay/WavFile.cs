using NAudio.Wave;

namespace PauseAndPlay;

public static class WavFile
{
    /// <summary>Passa um WAV 16 kHz/16 bits/mono pelo reconhecedor em blocos, como faz o microfone.</summary>
    public static IReadOnlyList<VoiceCommand> Recognize(VoiceModel model, string path)
    {
        using var reader = new WaveFileReader(path);
        if (reader.WaveFormat is not { SampleRate: SpeechCommandRecognizer.SampleRate, BitsPerSample: 16, Channels: 1 })
        {
            throw new InvalidDataException("O WAV precisa ser 16 kHz, 16 bits, mono.");
        }

        var pcm = new byte[reader.Length];
        reader.ReadExactly(pcm);
        return Recognize(model, pcm);
    }

    public static IReadOnlyList<VoiceCommand> Recognize(VoiceModel model, byte[] pcm)
    {
        const int chunkSize = SpeechCommandRecognizer.SampleRate / 10 * 2;
        using var recognizer = new SpeechCommandRecognizer(model);
        var commands = new List<VoiceCommand>();
        // Um segundo de silêncio no fim, para dar tempo de a última frase ser confirmada.
        foreach (var chunk in pcm.Concat(new byte[SpeechCommandRecognizer.SampleRate * 2]).Chunk(chunkSize))
        {
            if (recognizer.Accept(chunk, chunk.Length) is { } command)
            {
                commands.Add(command);
            }
        }

        return commands;
    }
}
