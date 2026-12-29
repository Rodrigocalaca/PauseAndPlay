using System.Runtime.InteropServices;

namespace PauseAndPlay;

/// <summary>Recebe áudio PCM 16 kHz/16 bits/mono em blocos e devolve os comandos reconhecidos.</summary>
public sealed class SpeechCommandRecognizer : IDisposable
{
    public const int SampleRate = 16000;

    // Com a série tocando raramente há silêncio, então não dá para esperar o fim da frase:
    // o comando vale quando aparece neste número de resultados parciais seguidos.
    private const int StablePartials = 3;

    // "Aumentar volume" espera mais, senão dispararia antes de a pessoa dizer "mais vinte".
    private const int StablePartialsIfMayContinue = 15;
    private const double CooldownSeconds = 1.5;

    private nint _recognizer;
    private CommandMatch? _candidate;
    private int _candidateCount;
    private double _elapsed;
    private double _ignoreUntil;

    public SpeechCommandRecognizer(VoiceModel model)
    {
        _recognizer = VoskNative.RecognizerNew(model.Handle, SampleRate, CommandInterpreter.BuildGrammar());
        if (_recognizer == 0)
        {
            throw new InvalidOperationException("Não foi possível iniciar o reconhecimento de voz.");
        }

        VoskNative.SetWords(_recognizer, 1);
    }

    public VoiceRequest? Accept(byte[] pcm, int count)
    {
        _elapsed += count / 2.0 / SampleRate;

        if (VoskNative.AcceptWaveform(_recognizer, pcm, count) == 1)
        {
            return Confirm(Text(VoskNative.Result(_recognizer)));
        }

        var partial = CommandInterpreter.MatchText(CommandInterpreter.ParsePartial(Text(VoskNative.PartialResult(_recognizer))));
        _candidateCount = partial is not null && partial == _candidate ? _candidateCount + 1 : 1;
        _candidate = partial;

        var needed = partial is { MayContinue: true } ? StablePartialsIfMayContinue : StablePartials;
        return partial is not null && _candidateCount >= needed
            ? Confirm(Text(VoskNative.FinalResult(_recognizer)))
            : null;
    }

    public void Dispose()
    {
        if (_recognizer != 0)
        {
            VoskNative.RecognizerFree(_recognizer);
            _recognizer = 0;
        }
    }

    private static string Text(nint utf8) => Marshal.PtrToStringUTF8(utf8) ?? "{}";

    private VoiceRequest? Confirm(string resultJson)
    {
        _candidate = null;
        _candidateCount = 0;

        var command = CommandInterpreter.Find(CommandInterpreter.ParseResult(resultJson));
        if (command is null || _elapsed < _ignoreUntil)
        {
            return null;
        }

        _ignoreUntil = _elapsed + CooldownSeconds;
        return command;
    }
}
