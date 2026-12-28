namespace PauseAndPlay;

/// <summary>A janela: só mostra dados e avisa sobre cliques. Quem age é o <see cref="AppHost"/>.</summary>
public sealed class MainForm : Form
{
    private const string DefaultMicrophone = "Padrão do Windows";

    private static readonly Color Background = Color.FromArgb(24, 26, 32);
    private static readonly Color Surface = Color.FromArgb(44, 48, 58);
    private static readonly Color Foreground = Color.FromArgb(240, 241, 245);
    private static readonly Color Muted = Color.FromArgb(168, 173, 186);
    private static readonly Color Good = Color.FromArgb(105, 219, 140);
    private static readonly Color Bad = Color.FromArgb(255, 180, 90);

    private readonly Label _status = CreateLabel(10, Muted);
    private readonly Label _mediaTitle = CreateLabel(15, Foreground, bold: true);
    private readonly Label _mediaDetails = CreateLabel(10, Muted);
    private readonly Label _commandTitle = CreateLabel(15, Foreground, bold: true);
    private readonly Label _commandDetails = CreateLabel(10, Muted);
    private readonly ComboBox _microphone = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        FlatStyle = FlatStyle.Flat,
        BackColor = Surface,
        ForeColor = Foreground,
        Dock = DockStyle.Fill,
        AccessibleName = "Microfone",
    };
    private readonly CheckBox _listen = CreateCheckBox("Ouvir comandos");
    private readonly CheckBox _autoStart = CreateCheckBox("Iniciar com o Windows");

    public event Action<VoiceCommand>? CommandClicked;
    public event Action<string?>? MicrophoneSelected;
    public event Action<bool>? ListenChanged;
    public event Action<bool>? AutoStartChanged;
    public event Action? MicrophoneListOpening;

    public MainForm(bool autoStart)
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "PauseAndPlay";
        Icon = LoadIcon();
        Font = new Font("Segoe UI", 10);
        BackColor = Background;
        ForeColor = Foreground;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(420, 400);
        Padding = new Padding(20, 14, 20, 14);

        _listen.Checked = true;
        _autoStart.Checked = autoStart;
        _listen.CheckedChanged += (_, _) => ListenChanged?.Invoke(_listen.Checked);
        _autoStart.CheckedChanged += (_, _) => AutoStartChanged?.Invoke(_autoStart.Checked);
        _microphone.DropDown += (_, _) => MicrophoneListOpening?.Invoke();
        _microphone.SelectionChangeCommitted += (_, _) => MicrophoneSelected?.Invoke(
            _microphone.SelectedIndex == 0 ? null : (string)_microphone.SelectedItem!);

        var pause = CreateButton("Pausar", VoiceCommand.Pause);
        var resume = CreateButton("Continuar", VoiceCommand.Resume);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        AddRow(layout, 28, _status);
        AddRow(layout, 30, CreateHeading("Conteúdo"));
        AddRow(layout, 32, _mediaTitle);
        AddRow(layout, 24, _mediaDetails);
        AddRow(layout, 36, CreateHeading("Último comando"));
        AddRow(layout, 32, _commandTitle);
        AddRow(layout, 24, _commandDetails);
        AddRow(layout, 58, pause, resume);
        AddRow(layout, 30, CreateHeading("Microfone"));
        AddRow(layout, 36, _microphone);
        AddRow(layout, 32, _listen, _autoStart);
        Controls.Add(layout);

        ShowStatus("Carregando reconhecimento de voz...", ok: true);
        ShowNowPlaying(NowPlaying.Nothing);
        ShowLastCommand(LastCommand.None);
        ShowMicrophones([], null);
        ResumeLayout(true);
    }

    public bool Listening => _listen.Checked;

    public void ShowStatus(string text, bool ok)
    {
        _status.Text = text;
        _status.ForeColor = ok ? Good : Bad;
    }

    public void ShowNowPlaying(NowPlaying now)
    {
        _mediaTitle.Text = now.Title;
        _mediaDetails.Text = now.Details;
    }

    public void ShowLastCommand(LastCommand command)
    {
        _commandTitle.Text = command.Title;
        _commandDetails.Text = command.Details;
    }

    public void ShowMicrophones(IEnumerable<string> names, string? selected)
    {
        _microphone.Items.Clear();
        _microphone.Items.Add(DefaultMicrophone);
        _microphone.Items.AddRange(names.ToArray<object>());
        _microphone.SelectedIndex = selected is null ? 0 : Math.Max(0, _microphone.Items.IndexOf(selected));
    }

    private static Icon LoadIcon()
    {
        using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico")!;
        return new Icon(stream);
    }

    private static void AddRow(TableLayoutPanel layout, int height, params Control[] controls)
    {
        var row = layout.RowCount++ - 1;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        for (var column = 0; column < controls.Length; column++)
        {
            layout.Controls.Add(controls[column], column, row);
        }

        if (controls.Length == 1)
        {
            layout.SetColumnSpan(controls[0], 2);
        }
    }

    private static Label CreateLabel(float size, Color color, bool bold = false) => new()
    {
        AutoEllipsis = true, // mostra o texto completo ao passar o mouse
        UseMnemonic = false,
        Dock = DockStyle.Fill,
        Margin = Padding.Empty,
        TextAlign = ContentAlignment.MiddleLeft,
        Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        ForeColor = color,
    };

    private static Label CreateHeading(string text)
    {
        var label = CreateLabel(9, Muted);
        label.Text = text;
        label.TextAlign = ContentAlignment.BottomLeft;
        return label;
    }

    private static CheckBox CreateCheckBox(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        Margin = Padding.Empty,
    };

    private Button CreateButton(string text, VoiceCommand command)
    {
        var button = new Button
        {
            Text = text,
            Name = command.ToString(),
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = Surface,
            Margin = command == VoiceCommand.Pause ? new Padding(0, 10, 5, 6) : new Padding(5, 10, 0, 6),
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += (_, _) => CommandClicked?.Invoke(command);
        return button;
    }
}
