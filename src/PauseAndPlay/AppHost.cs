using Microsoft.Win32;

namespace PauseAndPlay;

/// <summary>Liga a janela ao microfone e ao player. Tudo aqui roda na thread da interface.</summary>
public sealed class AppHost : IDisposable
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "PauseAndPlay";

    private readonly System.Windows.Forms.Timer _retry = new() { Interval = 5000 };
    private readonly System.Windows.Forms.Timer _refresh = new() { Interval = 2000 };
    private readonly WindowsMediaPlatform _platform = new();
    private readonly PlaybackController _playback;
    private readonly VolumeController _volume = new(new WindowsVolumeDevice());
    private readonly string _dataDir;
    private readonly string _settingsPath;
    private readonly AppSettings _settings;
    private VoiceModel? _model;
    private VoiceListener? _listener;
    private bool _refreshing;
    private bool _closed;

    public AppHost(string dataDir)
    {
        _dataDir = dataDir;
        _settingsPath = Path.Combine(dataDir, "config.json");
        _settings = AppSettings.Load(_settingsPath);
        _playback = new PlaybackController(_platform);

        Window = new MainForm(IsAutoStart());
        Window.CommandClicked += command => Execute(command, byVoice: false);
        Window.ListenChanged += _ => RestartListener();
        Window.AutoStartChanged += SetAutoStart;
        Window.MicrophoneListOpening += ShowMicrophones;
        Window.MicrophoneSelected += name =>
        {
            _settings.Microphone = name;
            _settings.Save(_settingsPath);
            RestartListener();
        };
        Window.Shown += (_, _) => LoadModel();
        // Aqui a janela ainda existe, então a thread de áudio pode terminar em segurança.
        Window.FormClosed += (_, _) => Shutdown();

        _retry.Tick += (_, _) => RestartListener();
        _refresh.Tick += (_, _) => RefreshNowPlaying();
        ShowMicrophones();
    }

    public MainForm Window { get; }

    public void Dispose()
    {
        Shutdown();
        Window.Dispose();
    }

    private void Shutdown()
    {
        _closed = true;
        _retry.Dispose();
        _refresh.Dispose();
        _listener?.Dispose();
        _listener = null;
        _model?.Dispose();
        _model = null;
    }

    private async void LoadModel()
    {
        _refresh.Start();
        RefreshNowPlaying();
        VoiceModel model;
        try
        {
            model = await Task.Run(() => new VoiceModel(ModelStore.EnsureExtracted(_dataDir)));
        }
        catch (Exception e)
        {
            if (!_closed)
            {
                Window.ShowStatus("Erro ao carregar o reconhecimento de voz", ok: false);
                MessageBox.Show(Window, e.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return;
        }

        if (_closed)
        {
            model.Dispose();
            return;
        }

        _model = model;
        RestartListener();
    }

    private void RestartListener()
    {
        _retry.Stop();
        _listener?.Dispose();
        _listener = null;

        if (_model is null)
        {
            return;
        }

        if (!Window.Listening)
        {
            Window.ShowStatus("Não está ouvindo", ok: false);
            return;
        }

        try
        {
            var listener = new VoiceListener(_model, FindMicrophone());
            _listener = listener;
            listener.CommandRecognized += command => Window.BeginInvoke(() => Execute(command, byVoice: true));
            listener.Stopped += _ => Window.BeginInvoke(() =>
            {
                if (_listener == listener)
                {
                    MicrophoneFailed();
                }
            });
            listener.Start();
            Window.ShowStatus("Ouvindo", ok: true);
        }
        catch (NAudio.MmException)
        {
            MicrophoneFailed();
        }
    }

    private void MicrophoneFailed()
    {
        _listener?.Dispose();
        _listener = null;
        Window.ShowStatus("Sem microfone. Verifique a conexão e a permissão.", ok: false);
        _retry.Start();
    }

    private int FindMicrophone()
    {
        foreach (var (number, name) in VoiceListener.GetMicrophones())
        {
            if (name == _settings.Microphone)
            {
                return number;
            }
        }

        return -1;
    }

    private void ShowMicrophones() =>
        Window.ShowMicrophones(VoiceListener.GetMicrophones().Select(m => m.Name), _settings.Microphone);

    private void Execute(VoiceRequest request, bool byVoice)
    {
        if (VolumeController.Handles(request.Command))
        {
            ChangeVolume(request, byVoice);
        }
        else
        {
            ControlPlayback(request.Command, byVoice);
        }
    }

    private void ChangeVolume(VoiceRequest request, bool byVoice)
    {
        VolumeState? state;
        try
        {
            state = _volume.Execute(request);
        }
        catch (Exception)
        {
            state = null; // sem saída de áudio, ou ela foi desconectada agora
        }

        if (!_closed)
        {
            Window.ShowLastCommand(LastCommand.FromVolume(request, byVoice, state, DateTime.Now));
        }
    }

    private async void ControlPlayback(VoiceCommand command, bool byVoice)
    {
        PlaybackOutcome outcome;
        try
        {
            outcome = await _playback.ExecuteAsync(command);
        }
        catch (Exception)
        {
            outcome = PlaybackOutcome.Failed; // o player pode fechar no meio do comando
        }

        if (!_closed)
        {
            Window.ShowLastCommand(LastCommand.From(command, byVoice, outcome, DateTime.Now));
            RefreshNowPlaying();
        }
    }

    private async void RefreshNowPlaying()
    {
        if (_refreshing)
        {
            return;
        }

        _refreshing = true;
        NowPlaying now;
        try
        {
            now = await NowPlaying.ReadAsync(_platform);
        }
        catch (Exception)
        {
            now = NowPlaying.Nothing; // o player pode fechar durante a leitura
        }

        _refreshing = false;
        if (!_closed)
        {
            Window.ShowNowPlaying(now);
        }
    }

    private static bool IsAutoStart()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(AppName) is not null;
    }

    private static void SetAutoStart(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
        {
            key.SetValue(AppName, $"\"{Environment.ProcessPath}\"");
        }
        else
        {
            key.DeleteValue(AppName, throwOnMissingValue: false);
        }
    }
}
