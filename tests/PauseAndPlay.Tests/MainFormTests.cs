using System.Drawing;
using System.Windows.Forms;

namespace PauseAndPlay.Tests;

public class MainFormTests
{
    [Fact]
    public void Mostra_conteudo_e_ultimo_comando() => OnUiThread(() =>
    {
        using var form = new MainForm(autoStart: false);
        form.ShowNowPlaying(new NowPlaying("Tom & Jerry", "Tocando · Chrome"));
        form.ShowLastCommand(new LastCommand("Pausar", "21:05:09 · por voz · feito"));

        var texts = All(form).OfType<Label>().Select(l => l.Text).ToList();
        Assert.Contains("Tom & Jerry", texts);
        Assert.Contains("Tocando · Chrome", texts);
        Assert.Contains("21:05:09 · por voz · feito", texts);
    });

    [Fact]
    public void Janela_e_executavel_usam_o_icone_do_cachorro() => OnUiThread(() =>
    {
        using var form = new MainForm(autoStart: false);
        using var windowIcon = new Icon(form.Icon!, 32, 32).ToBitmap();
        using var exeIcon = Icon.ExtractAssociatedIcon(Path.Combine(AppContext.BaseDirectory, "PauseAndPlay.exe"))!.ToBitmap();

        foreach (var bitmap in new[] { windowIcon, exeIcon })
        {
            Assert.True(HasColor(bitmap, c => c.R > 190 && c.G is > 110 and < 180 && c.B < 110), "sem o pelo caramelo");
            Assert.True(HasColor(bitmap, c => c.R > 200 && c.G < 150 && c.B is > 120 and < 180), "sem a língua");
        }
    });

    [Fact]
    public void Lista_microfones_e_volta_ao_padrao_se_o_escolhido_sumiu() => OnUiThread(() =>
    {
        using var form = new MainForm(autoStart: false);
        var combo = All(form).OfType<ComboBox>().Single();

        form.ShowMicrophones(["Notebook", "Sofá"], "Sofá");
        Assert.Equal("Sofá", combo.SelectedItem);

        form.ShowMicrophones(["Notebook"], "Sofá");
        Assert.Equal(0, combo.SelectedIndex);
    });

    [Fact]
    public void Botoes_e_fechar_a_janela_encerra_o_app() => OnUiThread(() =>
    {
        using var form = new MainForm(autoStart: false) { Opacity = 0, ShowInTaskbar = false };
        var clicked = new List<VoiceCommand>();
        form.CommandClicked += clicked.Add;
        form.Shown += (_, _) =>
        {
            foreach (var button in All(form).OfType<Button>())
            {
                button.PerformClick();
            }

            form.Close();
        };

        Application.Run(form); // só retorna se fechar a janela encerrar o app

        Assert.Equal([VoiceCommand.Pause, VoiceCommand.Resume], clicked);
    });

    private static bool HasColor(Bitmap bitmap, Func<Color, bool> matches) =>
        Enumerable.Range(0, bitmap.Width * bitmap.Height)
            .Select(i => bitmap.GetPixel(i % bitmap.Width, i / bitmap.Width))
            .Any(c => c.A > 200 && matches(c));

    private static IEnumerable<Control> All(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(c => All(c).Prepend(c));

    private static void OnUiThread(Action test)
    {
        Exception? error = null;
        var thread = new Thread(() => error = Record.Exception(test)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "A janela não encerrou.");
        if (error is not null)
        {
            throw new Xunit.Sdk.XunitException(error.ToString());
        }
    }
}
