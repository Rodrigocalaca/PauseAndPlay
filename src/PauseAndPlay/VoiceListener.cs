using System.Collections.Concurrent;
using NAudio.Wave;

namespace PauseAndPlay;

/// <summary>Captura o microfone e processa o áudio em uma thread própria.</summary>
public sealed class VoiceListener : IDisposable
{
    private readonly WaveInEvent _waveIn;
    private readonly SpeechCommandRecognizer _recognizer;
    private readonly BlockingCollection<byte[]> _audio = new(boundedCapacity: 50);
    private readonly Thread _worker;
    private volatile bool _disposed;

    public event Action<VoiceCommand>? CommandRecognized;
    public event Action<Exception?>? Stopped;

    public VoiceListener(VoiceModel model, int deviceNumber)
    {
        _recognizer = new SpeechCommandRecognizer(model);
        _waveIn = new WaveInEvent
        {
            DeviceNumber = deviceNumber,
            WaveFormat = new WaveFormat(SpeechCommandRecognizer.SampleRate, 16, 1),
            BufferMilliseconds = 100,
        };
        // Se o PC não acompanhar, descarta áudio em vez de acumular atraso.
        _waveIn.DataAvailable += (_, e) =>
        {
            if (!_disposed)
            {
                _audio.TryAdd(e.Buffer.AsSpan(0, e.BytesRecorded).ToArray());
            }
        };
        _waveIn.RecordingStopped += (_, e) =>
        {
            if (!_disposed)
            {
                Stopped?.Invoke(e.Exception);
            }
        };
        _worker = new Thread(ProcessAudio) { IsBackground = true, Name = "Reconhecimento de voz" };
        _worker.Start();
    }

    /// <summary>-1 é o microfone padrão do Windows.</summary>
    public static IReadOnlyList<(int Number, string Name)> GetMicrophones() =>
        Enumerable.Range(0, WaveInEvent.DeviceCount)
            .Select(i => (i, WaveInEvent.GetCapabilities(i).ProductName))
            .ToList();

    public void Start() => _waveIn.StartRecording();

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _waveIn.Dispose();
        _audio.CompleteAdding();
        _worker.Join();
        _recognizer.Dispose();
    }

    private void ProcessAudio()
    {
        foreach (var chunk in _audio.GetConsumingEnumerable())
        {
            if (!_disposed && _recognizer.Accept(chunk, chunk.Length) is { } command)
            {
                CommandRecognized?.Invoke(command);
            }
        }
    }
}
