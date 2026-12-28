using System.Text.Json;

namespace PauseAndPlay;

public sealed class AppSettings
{
    /// <summary>Nome do microfone escolhido; null usa o padrão do Windows.</summary>
    public string? Microphone { get; set; }

    public static AppSettings Load(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) ?? new AppSettings();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this));
}
