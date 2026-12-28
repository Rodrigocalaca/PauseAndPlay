namespace PauseAndPlay;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PauseAndPlay");
        Directory.CreateDirectory(dataDir);

        // Diagnóstico: PauseAndPlay.exe --testar-wav entrada.wav saida.txt
        if (args is ["--testar-wav", var input, var output])
        {
            using var model = new VoiceModel(ModelStore.EnsureExtracted(dataDir));
            File.WriteAllLines(output, WavFile.Recognize(model, input).Select(c => c.ToString()));
            return 0;
        }

        using var mutex = new Mutex(true, @"Local\PauseAndPlay", out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("O PauseAndPlay já está aberto.", "PauseAndPlay");
            return 1;
        }

        ApplicationConfiguration.Initialize();
        using var app = new AppHost(dataDir);
        Application.Run(app.Window);
        return 0;
    }
}
