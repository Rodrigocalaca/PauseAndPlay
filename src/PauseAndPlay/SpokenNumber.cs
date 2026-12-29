namespace PauseAndPlay;

/// <summary>Números de 1 a 100 por extenso.</summary>
internal static class SpokenNumber
{
    public const string And = "e";

    public static readonly IReadOnlyDictionary<string, int> Units = new Dictionary<string, int>
    {
        ["um"] = 1, ["dois"] = 2, ["três"] = 3, ["quatro"] = 4, ["cinco"] = 5,
        ["seis"] = 6, ["sete"] = 7, ["oito"] = 8, ["nove"] = 9,
    };

    public static readonly IReadOnlyDictionary<string, int> Tens = new Dictionary<string, int>
    {
        ["vinte"] = 20, ["trinta"] = 30, ["quarenta"] = 40, ["cinquenta"] = 50,
        ["sessenta"] = 60, ["setenta"] = 70, ["oitenta"] = 80, ["noventa"] = 90,
    };

    public static readonly IReadOnlyDictionary<string, int> Others = new Dictionary<string, int>
    {
        ["dez"] = 10, ["onze"] = 11, ["doze"] = 12, ["treze"] = 13, ["quatorze"] = 14, ["catorze"] = 14,
        ["quinze"] = 15, ["dezesseis"] = 16, ["dezessete"] = 17, ["dezoito"] = 18, ["dezenove"] = 19,
        ["cem"] = 100,
    };

    /// <summary>Lê o número no começo da lista. Length é 0 quando não há número.</summary>
    public static (int Value, int Length) Parse(ReadOnlySpan<string> words)
    {
        if (words.IsEmpty)
        {
            return (0, 0);
        }

        if (Tens.TryGetValue(words[0], out var tens))
        {
            // O "e" de "vinte e cinco" é tão curto que o modelo às vezes não o ouve.
            var next = words.Length > 1 && words[1] == And ? 2 : 1;
            return words.Length > next && Units.TryGetValue(words[next], out var unit)
                ? (tens + unit, next + 1)
                : (tens, 1);
        }

        return Units.TryGetValue(words[0], out var value) || Others.TryGetValue(words[0], out value)
            ? (value, 1)
            : (0, 0);
    }
}
