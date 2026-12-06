using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "CW Send Trainer" window — practice SENDING Morse and have the app's own CW reader grade
/// your keying strictly. The trainer gives you a target (and plays it so you hear the
/// rhythm); you key it back, and it is decoded with the exact same <see cref="MorseDecoder"/>
/// used to copy stations off the air (<see cref="CwSendGrader"/>). Sloppy keying reads as the
/// wrong letters and is shown as such — the grade is never fudged to pass. This is the
/// Morserino-32 "echo trainer" idea, built on our own reader.
///
/// Two input paths: a KEYBOARD straight key (hold the on-screen KEY button or the space bar —
/// LICW recommends learning to send on a straight key first, for timing), and a SOUND CARD
/// path for a real straight key or paddle keyed into a code-practice oscillator or the radio's
/// CW sidetone. No transmit — nothing here keys the radio.
/// </summary>
public partial class CwSendTrainerViewModel : ViewModelBase, IAsyncDisposable
{
    private const int SampleRate = 44100;
    private const double AutoGradeQuietSec = 1.3; // keyboard: grade after this much silence

    private readonly SettingsService _settings;
    private readonly IAudioPlayer _player;
    private readonly Random _rng = new();

    private readonly Stopwatch _clock = new();
    private readonly CwKeyTimer _keyer = new();
    private bool _keyDown;
    private bool _graded;
    private double _lastKeyUpSec;
    private DispatcherTimer? _idleTimer;

    private CwSendTrainerService? _soundService;
    private string _target = "";

    public IReadOnlyList<CwLesson> Lessons { get; } = LicwCurriculum.Lessons;
    public IReadOnlyList<string> Inputs { get; } =
        new[] { "Keyboard (straight key)", "Sound card (real key / paddle)" };

    [ObservableProperty] private CwLesson? _selectedLesson;
    [ObservableProperty] private string _selectedInput = "Keyboard (straight key)";
    [ObservableProperty] private double _characterWpm = 18;
    [ObservableProperty] private double _pitchHz = 600;
    [ObservableProperty] private int _promptLength = 1;

    [ObservableProperty] private string _targetPrompt = "";
    [ObservableProperty] private bool _hasTarget;
    [ObservableProperty] private bool _isListening;

    [ObservableProperty] private bool _hasResult;
    [ObservableProperty] private bool _isMatch;
    [ObservableProperty] private string _decoded = "";
    [ObservableProperty] private string _diff = "";
    [ObservableProperty] private string _resultSummary = "";
    [ObservableProperty] private int _quality;
    [ObservableProperty] private bool _hasQuality;
    [ObservableProperty] private string _timingFeedback = "";
    [ObservableProperty] private string _status =
        "Pick a lesson and press New target. Listen to it, then key it back on the KEY button (or the space bar). Your sending is read back by the same reader that copies real CW — send it clean.";

    public bool IsKeyboardMode => SelectedInput.StartsWith("Keyboard", StringComparison.Ordinal);
    public bool IsSoundCardMode => !IsKeyboardMode;

    public CwSendTrainerViewModel(SettingsService settings, IAudioPlayer player)
    {
        _settings = settings;
        _player = player;
        var s = settings.Load();
        _characterWpm = s.CwSendTrainerCharWpm;
        _pitchHz = s.CwSendTrainerPitchHz;
        _selectedInput = s.CwSendTrainerUseSoundCard ? Inputs[1] : Inputs[0];
        _selectedLesson = Lessons.FirstOrDefault(l => l.Id == s.CwSendTrainerLastLesson) ?? Lessons[0];

        _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _idleTimer.Tick += OnIdleTick;
        _idleTimer.Start();
    }

    private void Persist()
    {
        var s = _settings.Load();                      // load-then-modify
        s.CwSendTrainerCharWpm = CharacterWpm;
        s.CwSendTrainerPitchHz = PitchHz;
        s.CwSendTrainerUseSoundCard = IsSoundCardMode;
        if (SelectedLesson is not null) s.CwSendTrainerLastLesson = SelectedLesson.Id;
        _settings.Save(s);
    }

    partial void OnSelectedLessonChanged(CwLesson? value) => OnPropertyChanged(nameof(LessonCharsLabel));

    partial void OnSelectedInputChanged(string value)
    {
        OnPropertyChanged(nameof(IsKeyboardMode));
        OnPropertyChanged(nameof(IsSoundCardMode));
        if (IsKeyboardMode) StopListeningInternal();
        Persist();
    }

    /// The characters unlocked so far (letters/digits/punctuation, no dit-dash patterns), plus
    /// any prosign names — the pool a target is drawn from.
    public string LessonCharsLabel
    {
        get
        {
            if (SelectedLesson is null) return "";
            var chars = string.Join(" ", UnlockedChars().Select(c => c.ToString()));
            var prosigns = LicwCurriculum.ProsignsUnlockedThrough(SelectedLesson.Id);
            string ps = prosigns.Count > 0 ? "   signals: " + string.Join(" ", prosigns.Select(p => $"<{p}>")) : "";
            return $"Characters so far: {chars}{ps}";
        }
    }

    private IReadOnlyList<char> UnlockedChars() =>
        SelectedLesson is null ? LicwCurriculum.AllChars()
                               : LicwCurriculum.CharsUnlockedThrough(SelectedLesson.Id);

    [RelayCommand]
    private async Task NewTarget()
    {
        var chars = UnlockedChars();
        if (chars.Count == 0) { Status = "Pick a lesson with characters unlocked first."; return; }
        _target = CwTrainer.BuildGroups(chars, 1, Math.Max(1, PromptLength), _rng);
        TargetPrompt = _target;
        HasTarget = true;
        Persist();
        ResetAttemptState();
        await HearItAsync();
    }

    [RelayCommand]
    private async Task HearIt()
    {
        if (string.IsNullOrEmpty(_target)) { await NewTarget(); return; }
        await HearItAsync();
    }

    private async Task HearItAsync()
    {
        try
        {
            // Sending reference: play at full character speed (effective = character), so you
            // hear the real rhythm you're being asked to key.
            float[] audio = FarnsworthModulator.Modulate(_target, CharacterWpm, CharacterWpm, PitchHz, SampleRate);
            Status = IsKeyboardMode
                ? "Listen, then key it back on the KEY button or the space bar."
                : "Listen, then key it back on your straight key / paddle.";
            await _player.PlayAsync(audio, SampleRate);
        }
        catch (Exception ex)
        {
            Status = $"Could not play the target: {ex.Message}";
        }
    }

    // ---- Keyboard straight-key path (called from the window code-behind) ----

    public void StraightKeyDown()
    {
        if (!IsKeyboardMode || _graded || string.IsNullOrEmpty(_target)) return;
        if (!_clock.IsRunning) _clock.Restart();
        _keyDown = true;
        _keyer.KeyDown(_clock.Elapsed.TotalSeconds);
    }

    public void StraightKeyUp()
    {
        if (!IsKeyboardMode || _graded || !_clock.IsRunning) return;
        _keyer.KeyUp(_clock.Elapsed.TotalSeconds);
        _keyDown = false;
        _lastKeyUpSec = _clock.Elapsed.TotalSeconds;
    }

    private void OnIdleTick(object? sender, EventArgs e)
    {
        if (!IsKeyboardMode || _graded || _keyDown || !_clock.IsRunning) return;
        if (!_keyer.HasKeying) return;
        if (_clock.Elapsed.TotalSeconds - _lastKeyUpSec >= AutoGradeQuietSec)
            GradeKeyboard();
    }

    [RelayCommand]
    private void CheckSending()
    {
        if (!IsKeyboardMode) { Status = "In sound-card mode, just key it and pause — it grades itself."; return; }
        if (!_keyer.HasKeying) { Status = "Key the target first, then it will be checked."; return; }
        GradeKeyboard();
    }

    private void GradeKeyboard()
    {
        if (_graded) return;
        _graded = true;
        _keyDown = false;
        ShowResult(CwSendGrader.Grade(_keyer.Segments, _target, CharacterWpm));
    }

    [RelayCommand]
    private void StartOver()
    {
        ResetAttemptState();
        Status = string.IsNullOrEmpty(_target)
            ? "Press New target to begin."
            : "Send the target again — cleanly this time.";
    }

    private void ResetAttemptState()
    {
        _keyer.Reset();
        _clock.Reset();
        _keyDown = false;
        _graded = false;
        _lastKeyUpSec = 0;
        _soundService?.ResetAttempt();
        HasResult = false;
        IsMatch = false;
        Decoded = "";
        Diff = "";
        ResultSummary = "";
        HasQuality = false;
        Quality = 0;
        TimingFeedback = "";
    }

    // ---- Sound-card (real key / paddle) path ----

    [RelayCommand]
    private void StartListening()
    {
        if (_soundService is not null || string.IsNullOrEmpty(_target))
        {
            if (string.IsNullOrEmpty(_target)) Status = "Press New target first, then Start listening.";
            return;
        }
        try
        {
            var s = _settings.Load();
            string? device = string.IsNullOrWhiteSpace(s.RemoteAudioCaptureDevice) ? null : s.RemoteAudioCaptureDevice;
            _soundService = new CwSendTrainerService(AudioDevices.CreateCapture(), PitchHz, SampleRate);
            _soundService.AttemptFinished += OnAttemptFinished;
            _soundService.Start(device);
            IsListening = true;
            Status = "Listening — key the target on your straight key / paddle, then pause. Set Pitch to your sidetone/oscillator tone.";
        }
        catch (Exception ex)
        {
            Status = $"Could not start listening: {ex.Message}";
        }
    }

    [RelayCommand]
    private void StopListening() => StopListeningInternal();

    private void StopListeningInternal()
    {
        if (_soundService is not null)
        {
            _soundService.AttemptFinished -= OnAttemptFinished;
            _soundService.Stop();
            _soundService = null;
        }
        IsListening = false;
    }

    private void OnAttemptFinished(object? sender, IReadOnlyList<CwSegment> segments) =>
        Dispatcher.UIThread.Post(() => ShowResult(CwSendGrader.Grade(segments, _target, CharacterWpm)));

    // ---- Shared result display ----

    private void ShowResult(CwSendResult r)
    {
        Decoded = r.Decoded;
        IsMatch = r.Match;
        Diff = r.Diff;
        ResultSummary = r.Summary;
        if (r.Timing is { } t)
        {
            HasQuality = true;
            Quality = t.Quality;
            TimingFeedback = t.Feedback;
        }
        else { HasQuality = false; Quality = 0; TimingFeedback = ""; }
        HasResult = true;
        Status = r.Match
            ? "Matched. New target to go on, or Start over to send it again."
            : "Not a match — Start over and send it again, cleanly.";
    }

    public ValueTask DisposeAsync()
    {
        if (_idleTimer is not null) { _idleTimer.Stop(); _idleTimer.Tick -= OnIdleTick; _idleTimer = null; }
        StopListeningInternal();
        return ValueTask.CompletedTask;
    }
}
