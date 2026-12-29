using System.Text.Encodings.Web;
using System.Text.Json;

namespace PauseAndPlay;

public sealed record RecognizedWord(string Text, double Confidence, double Start, double End);

/// <summary>Um comando encontrado e as palavras que o formam.</summary>
internal sealed record CommandMatch(VoiceRequest Request, string Spoken)
{
    /// <summary>"Aumentar volume" já é um comando, mas a pessoa ainda pode estar dizendo "mais vinte".</summary>
    public bool MayContinue => Request.Command is VoiceCommand.VolumeUp or VoiceCommand.VolumeDown;
}

/// <summary>Decide se o que o Vosk reconheceu é "Zed" seguido de um comando.</summary>
public static class CommandInterpreter
{
    public const double MinCommandConfidence = 0.80;
    public const double MinSoundAlikeConfidence = 0.50;
    public const double MinWakeConfidence = 0.70;
    public const double MaxGapSeconds = 1.0;
    public const int DefaultVolumeStep = 10;

    // "Zed" não existe no vocabulário do modelo: ele ouve "zé di" ou "zé de".
    // Exigir a segunda sílaba separa "Zed" do nome "Zé".
    private const string WakeStart = "zé";
    private static readonly string[] WakeEnds = ["di", "de"];

    private static readonly Dictionary<string, VoiceCommand> Commands = new()
    {
        ["pausar"] = VoiceCommand.Pause,
        ["continuar"] = VoiceCommand.Resume,
        ["silenciar"] = VoiceCommand.Mute,
        ["volume máximo"] = VoiceCommand.VolumeMax,
        ["volume no máximo"] = VoiceCommand.VolumeMax,
        ["volume médio"] = VoiceCommand.VolumeMedium,
        ["volume no médio"] = VoiceCommand.VolumeMedium,
        ["ativar som"] = VoiceCommand.Unmute,
        ["ativar o som"] = VoiceCommand.Unmute,
    };

    // "Mutar" e "desmutar" também não existem no vocabulário: estas são as palavras que o modelo ouve no lugar.
    // Elas dividem a confiança entre si, por isso o mínimo é menor. "Mudar" fica de fora, como isca:
    // é comum demais ("o Zé quer mudar") e silenciava o vídeo sem ninguém pedir.
    private static readonly Dictionary<string, VoiceCommand> SoundAlikes = new()
    {
        ["lutar"] = VoiceCommand.Mute,
        ["multa"] = VoiceCommand.Mute,
        ["dês lutar"] = VoiceCommand.Unmute,
        ["dês multa"] = VoiceCommand.Unmute,
        ["disputar"] = VoiceCommand.Unmute,
    };

    private static readonly Dictionary<string, VoiceCommand> VolumeSteps = new()
    {
        ["aumentar volume"] = VoiceCommand.VolumeUp,
        ["aumentar o volume"] = VoiceCommand.VolumeUp,
        ["diminuir volume"] = VoiceCommand.VolumeDown,
        ["diminuir o volume"] = VoiceCommand.VolumeDown,
    };

    // Quem define o sentido é o verbo; estas palavras só ligam o volume ao número.
    private static readonly string[] AmountLinks = ["mais", "menos", "em"];

    // Curtas demais para a confiança delas dizer alguma coisa.
    private static readonly HashSet<string> Connectives = [.. AmountLinks, SpokenNumber.And, "o", "no"];

    // Sem estas palavras, o reconhecedor forçaria sons parecidos ("teve que parar") a virar um comando.
    private static readonly string[] Decoys =
    [
        "zé", "zé pausar", "zé continuar", "jedi", "zero", "sede", "cede", "dez", "é", "de", "di",
        "teve", "que", "vou", "eu", "ela", "ele", "não", "a", "o",
        "parar", "para", "parou", "passar", "pensar", "usar", "pausa", "causar", "falar", "pagar",
        "continua", "continuou", "contar", "encontrar", "conseguir",
        "aumenta", "aumentou", "diminui", "diminuiu", "volume", "muda", "matar", "montar", "voltar", "muito",
        "zé di mudar", "zé de mudar", "mudar", "zé vai", "zé quer", "zé foi", "vai", "quer", "vamos", "disputa", "vida",
        "[unk]",
    ];

    private static readonly JsonSerializerOptions KeepAccents =
        new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // Com som ao fundo, o modelo troca "zé di" por outras palavras. Repetir as frases com "Zed" dá mais peso a elas.
    private const int WakeWeight = 3;

    // O Vosk só aprende quais palavras podem vir em seguida (bigramas). Por isso os números entram soltos,
    // e não combinados com cada comando: milhares de frases de volume abafariam "pausar" e "continuar".
    internal static IReadOnlyList<string> Phrases { get; } =
    [
        .. Enumerable.Repeat(WakeEnds, WakeWeight).SelectMany(ends => ends).SelectMany(end =>
            Commands.Keys.Concat(SoundAlikes.Keys).Concat(VolumeSteps.Keys).Select(c => $"{WakeStart} {end} {c}")),
        .. AmountLinks.Prepend("").SelectMany(link =>
            SpokenNumber.Units.Keys.Concat(SpokenNumber.Others.Keys).Concat(SpokenNumber.Tens.Keys)
                .Select(number => $"volume {link} {number}".Replace("  ", " "))),
        .. SpokenNumber.Tens.Keys.SelectMany(tens =>
            SpokenNumber.Units.Keys.Select(unit => $"{tens} {SpokenNumber.And} {unit}")),
        .. Decoys,
    ];

    /// <summary>Gramática em JSON. Os acentos vão literais porque o Vosk não decodifica \uXXXX.</summary>
    public static string BuildGrammar() => JsonSerializer.Serialize(Phrases, KeepAccents);

    /// <summary>Verificação barata, sem confiança, para resultados parciais.</summary>
    public static VoiceRequest? FindInText(string text) => MatchText(text)?.Request;

    internal static CommandMatch? MatchText(string text) =>
        Match(text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => new RecognizedWord(w, 1, 0, 0)).ToList());

    public static VoiceRequest? Find(IReadOnlyList<RecognizedWord> words) => Match(words)?.Request;

    private static CommandMatch? Match(IReadOnlyList<RecognizedWord> words)
    {
        var texts = words.Select(w => w.Text).ToArray();
        for (var i = words.Count - 3; i >= 0; i--)
        {
            // "di" e "de" dividem a confiança entre si, então só a do "zé" é informativa.
            if (texts[i] != WakeStart || words[i].Confidence < MinWakeConfidence || !WakeEnds.Contains(texts[i + 1]))
            {
                continue;
            }

            // Uma pausa longa encerra o comando: o que vem depois já é outra fala.
            var start = i + 2;
            var end = start;
            while (end < words.Count && words[end].Start - words[end - 1].End <= MaxGapSeconds)
            {
                end++;
            }

            var (request, length, minConfidence) = Parse(texts.AsSpan(start..end));
            if (request is not null && words.Skip(start).Take(length)
                    .All(w => w.Confidence >= minConfidence || Connectives.Contains(w.Text)))
            {
                return new CommandMatch(request, string.Join(' ', texts, start, length));
            }
        }

        return null;
    }

    private static (VoiceRequest? Request, int Length, double MinConfidence) Parse(ReadOnlySpan<string> words)
    {
        for (var length = Math.Min(3, words.Length); length > 0; length--)
        {
            var text = string.Join(' ', words[..length]);
            if (Commands.TryGetValue(text, out var command))
            {
                return (command, length, MinCommandConfidence);
            }

            if (SoundAlikes.TryGetValue(text, out command))
            {
                return (command, length, MinSoundAlikeConfidence);
            }

            if (VolumeSteps.TryGetValue(text, out command))
            {
                var link = length < words.Length && AmountLinks.Contains(words[length]) ? 1 : 0;
                var (amount, numberLength) = SpokenNumber.Parse(words[(length + link)..]);
                if (numberLength > 0)
                {
                    return (new VoiceRequest(command, amount), length + link + numberLength, MinCommandConfidence);
                }

                // "Aumentar volume mais..." sem um número entendido: melhor repetir do que errar a quantidade.
                return link == 0
                    ? (new VoiceRequest(command, DefaultVolumeStep), length, MinCommandConfidence)
                    : (null, 0, 0);
            }
        }

        return (null, 0, 0);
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
