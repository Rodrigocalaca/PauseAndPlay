using System.Runtime.InteropServices;

namespace PauseAndPlay;

/// <summary>
/// Acesso direto à libvosk. A API C# oficial envia a gramática em ANSI e o Vosk espera UTF-8,
/// então palavras com acento ("zé") seriam ignoradas em silêncio.
/// </summary>
internal static class VoskNative
{
    private const string Library = "libvosk";

    [DllImport(Library, EntryPoint = "vosk_set_log_level")]
    public static extern void SetLogLevel(int level);

    // O caminho vai em ANSI: é o que a biblioteca usa para abrir arquivos no Windows.
    [DllImport(Library, EntryPoint = "vosk_model_new")]
    public static extern nint ModelNew([MarshalAs(UnmanagedType.LPStr)] string path);

    [DllImport(Library, EntryPoint = "vosk_model_free")]
    public static extern void ModelFree(nint model);

    [DllImport(Library, EntryPoint = "vosk_model_find_word")]
    public static extern int ModelFindWord(nint model, [MarshalAs(UnmanagedType.LPUTF8Str)] string word);

    [DllImport(Library, EntryPoint = "vosk_recognizer_new_grm")]
    public static extern nint RecognizerNew(
        nint model, float sampleRate, [MarshalAs(UnmanagedType.LPUTF8Str)] string grammar);

    [DllImport(Library, EntryPoint = "vosk_recognizer_free")]
    public static extern void RecognizerFree(nint recognizer);

    [DllImport(Library, EntryPoint = "vosk_recognizer_set_words")]
    public static extern void SetWords(nint recognizer, int enabled);

    [DllImport(Library, EntryPoint = "vosk_recognizer_accept_waveform")]
    public static extern int AcceptWaveform(nint recognizer, byte[] data, int length);

    [DllImport(Library, EntryPoint = "vosk_recognizer_result")]
    public static extern nint Result(nint recognizer);

    [DllImport(Library, EntryPoint = "vosk_recognizer_partial_result")]
    public static extern nint PartialResult(nint recognizer);

    [DllImport(Library, EntryPoint = "vosk_recognizer_final_result")]
    public static extern nint FinalResult(nint recognizer);
}

/// <summary>Modelo de voz carregado na memória.</summary>
public sealed class VoiceModel : IDisposable
{
    static VoiceModel() => VoskNative.SetLogLevel(-1);

    public VoiceModel(string path)
    {
        Handle = VoskNative.ModelNew(path);
        if (Handle == 0)
        {
            throw new InvalidOperationException($"Não foi possível carregar o modelo de voz em {path}.");
        }
    }

    internal nint Handle { get; private set; }

    public bool Knows(string word) => VoskNative.ModelFindWord(Handle, word) >= 0;

    public void Dispose()
    {
        if (Handle != 0)
        {
            VoskNative.ModelFree(Handle);
            Handle = 0;
        }
    }
}
