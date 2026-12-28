using System.IO.Compression;

namespace PauseAndPlay;

/// <summary>Extrai o modelo de voz embutido no .exe na primeira execução.</summary>
public static class ModelStore
{
    private const string ModelName = "vosk-model-small-pt-0.3";

    public static string EnsureExtracted(string baseDir)
    {
        var target = Path.Combine(baseDir, ModelName);
        if (Directory.Exists(target))
        {
            return target;
        }

        // Extrai ao lado e só então renomeia: uma extração interrompida nunca parece completa.
        var temp = Path.Combine(baseDir, "tmp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            using var zip = typeof(ModelStore).Assembly.GetManifestResourceStream("model.zip")
                ?? throw new InvalidOperationException("Modelo de voz não encontrado no executável.");
            ZipFile.ExtractToDirectory(zip, temp);
            Directory.Move(Path.Combine(temp, ModelName), target);
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }

        return target;
    }
}
