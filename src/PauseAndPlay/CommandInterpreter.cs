using System.Text.Encodings.Web;
using System.Text.Json;

namespace PauseAndPlay;

public sealed record RecognizedWord(string Text, double Confidence, double Start, double End);

/// <summary>Decide se o que o Vosk reconheceu é "Zed pausar" ou "Zed continuar".</summary>
public static class CommandInterpreter
{
    public const double MinCommandConfidence = 0.80;
    public const double MinWakeConfidence = 0.70;
    public const double MaxGapSeconds = 1.0;

    // "Zed" não existe no vocabulário do modelo: ele ouve "zé di" ou "zé de".
    // Exigir a segunda sílaba separa "Zed" do nome "Zé".
    private const string WakeStart = "zé";
    private static readonly string[] WakeEnds = ["di", "de"];

    private static readonly Dictionary<string, VoiceCommand> Commands = new()
    {
        ["pausar"] = VoiceCommand.Pause,
        ["continuar"] = VoiceCommand.Resume,
    };

    // Sem estas palavras, o reconhecedor forçaria sons parecidos ("teve que parar") a virar um comando.
    private static readonly string[] Decoys =
    [
        "zé", "zé pausar", "zé continuar", "jedi", "zero", "sede", "cede", "dez", "é", "de", "di",
        "teve", "que", "vou", "eu", "ela", "ele", "não", "a", "o",
        "parar", "para", "parou", "passar", "pensar", "usar", "pausa", "causar", "falar", "pagar",
        "continua", "continuou", "contar", "encontrar", "conseguir",
        "[unk]",
    ];

    private static readonly JsonSerializerOptions KeepAccents =
        new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    internal static IReadOnlyList<string> Phrases { get; } =
        WakeEnds.SelectMany(end => Commands.Keys.Select(c => $"{WakeStart} {end} {c}")).Concat(Decoys).ToList();

    /// <summary>Gramática em JSON. Os acentos vão literais porque o Vosk não decodifica \uXXXX.</summary>
    public static string BuildGrammar() => JsonSerializer.Serialize(Phrases, KeepAccents);

    /// <summary>Verificação barata, sem confiança, para resultados parciais.</summary>
    public static VoiceCommand? FindInText(string text) =>
        Find(text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => new RecognizedWord(w, 1, 0, 0)).ToList());

    public static VoiceCommand? Find(IReadOnlyList<RecognizedWord> words)
    {
        for (var i = words.Count - 1; i >= 2; i--)
        {
            if (Commands.TryGetValue(words[i].Text, out var command)
                && words[i].Confidence >= MinCommandConfidence
                && words[i].Start - words[i - 1].End <= MaxGapSeconds
                // "di" e "de" dividem a confiança entre si, então só a do "zé" é informativa.
                && WakeEnds.Contains(words[i - 1].Text)
                && words[i - 2].Text == WakeStart
                && words[i - 2].Confidence >= MinWakeConfidence)
            {
                return command;
            }
        }

        return null;
    }

    public static IReadOnlyList<RecognizedWord> ParseResult(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("result", out var result))
        {
            return [];
        }

        return result.EnumerateArray().Select(w => new RecognizedWord(
            w.GetProperty("word").GetString()!,
            w.GetProperty("conf").GetDouble(),
            w.GetProperty("start").GetDouble(),
            w.GetProperty("end").GetDouble())).ToList();
    }

    public static string ParsePartial(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("partial", out var partial) ? partial.GetString() ?? "" : "";
    }
}
