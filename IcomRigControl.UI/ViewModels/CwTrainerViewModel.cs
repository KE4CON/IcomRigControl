using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "CW Trainer" window — a sound-first Morse copy trainer built on the Long Island CW
/// Club (LICW) method. It PLAYS characters (never shows the dits and dashes); you type
/// what you hear, then Reveal to see the answer and your score. Characters are introduced
/// in the LICW learning order (<see cref="LicwCurriculum"/>), timing is Farnsworth
/// (fast characters, slow spacing) via <see cref="FarnsworthModulator"/>. No radio and no
/// transmit — it only plays practice audio through the computer's speakers.
/// </summary>
public partial class CwTrainerViewModel : ViewModelBase
{
    private readonly SettingsService _settings;
    private readonly IAudioPlayer _player;
    private readonly Random _rng = new();
    private const int SampleRate = 44100;

    private string _sent = "";              // what was played (hidden until Reveal)
    private IReadOnlyList<char> _lastMissed = Array.Empty<char>();

    public IReadOnlyList<CwLesson> Lessons { get; } = LicwCurriculum.Lessons;
    public IReadOnlyList<string> Modes { get; } = new[] { "Echo (one at a time)", "Groups", "Words & signals" };

    [ObservableProperty] private CwLesson? _selectedLesson;
    [ObservableProperty] private string _selectedMode = "Groups";
    [ObservableProperty] private double _characterWpm = 18;
    [ObservableProperty] private double _effectiveWpm = 9;
    [ObservableProperty] private double _pitchHz = 600;
    [ObservableProperty] private int _groupCount = 5;
    [ObservableProperty] private int _groupLength = 5;

    [ObservableProperty] private string _typed = "";
    [ObservableProperty] private bool _revealed;
    [ObservableProperty] private string _revealedText = "";
    [ObservableProperty] private string _scoreLine = "";
    [ObservableProperty] private string _diff = "";
    [ObservableProperty] private bool _isPlaying;
    [ObservableProperty] private bool _hasSession;
    [ObservableProperty] private string _status =
        "Pick a lesson and press Play. Listen, type what you hear, then Reveal. The code is never shown — you learn by sound (the LICW way).";

    public CwTrainerViewModel(SettingsService settings, IAudioPlayer player)
    {
        _settings = settings;
        _player = player;
        var s = settings.Load();
        _characterWpm = s.CwTrainerCharWpm;
        _effectiveWpm = s.CwTrainerEffectiveWpm;
        _pitchHz = s.CwTrainerPitchHz;
        _groupCount = s.CwTrainerGroupCount;
        _groupLength = s.CwTrainerGroupLength;
        _selectedLesson = Lessons.FirstOrDefault(l => l.Id == s.CwTrainerLastLesson) ?? Lessons[0];
    }

    private void Persist()
    {
        var s = _settings.Load();                 // load-then-modify
        s.CwTrainerCharWpm = CharacterWpm;
        s.CwTrainerEffectiveWpm = EffectiveWpm;
        s.CwTrainerPitchHz = PitchHz;
        s.CwTrainerGroupCount = GroupCount;
        s.CwTrainerGroupLength = GroupLength;
        if (SelectedLesson is not null) s.CwTrainerLastLesson = SelectedLesson.Id;
        _settings.Save(s);
    }

    /// A plain list of the characters unlocked so far (letters/digits/punctuation, no
    /// dit-dash patterns — the sounds are learned by ear). Prosign names are appended for
    /// the lessons that add them.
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

    partial void OnSelectedLessonChanged(CwLesson? value) => OnPropertyChanged(nameof(LessonCharsLabel));

    /// <summary>Builds the characters available for this lesson (cumulative LICW unlock).</summary>
    private IReadOnlyList<char> UnlockedChars() =>
        SelectedLesson is null ? LicwCurriculum.AllChars()
                               : LicwCurriculum.CharsUnlockedThrough(SelectedLesson.Id);

    private string BuildSession()
    {
        var chars = UnlockedChars();
        return SelectedMode switch
        {
            "Echo (one at a time)" => CwTrainer.BuildGroups(chars, Math.Max(1, GroupCount), 1, _rng),
            "Words & signals"      => CwTrainer.BuildFromList(LicwCurriculum.CommonWords, Math.Max(1, GroupCount), _rng),
            _                      => CwTrainer.BuildGroups(chars, Math.Max(1, GroupCount), Math.Max(1, GroupLength), _rng),
        };
    }

    [RelayCommand]
    private async Task PlayNew()
    {
        _sent = BuildSession();
        if (string.IsNullOrEmpty(_sent))
        {
            Status = "Nothing to send yet — pick a lesson (and a mode that has characters unlocked).";
            return;
        }
        Persist();
        Typed = "";
        Revealed = false;
        RevealedText = "";
        ScoreLine = "";
        Diff = "";
        HasSession = true;
        await PlayCurrentAsync();
    }

    [RelayCommand]
    private async Task PlayAgain()
    {
        if (string.IsNullOrEmpty(_sent)) { await PlayNew(); return; }
        await PlayCurrentAsync();
    }

    private async Task PlayCurrentAsync()
    {
        try
        {
            IsPlaying = true;
            Status = "Playing… listen and type what you hear.";
            float[] audio = FarnsworthModulator.Modulate(_sent, CharacterWpm, EffectiveWpm, PitchHz, SampleRate);
            await _player.PlayAsync(audio, SampleRate);
            Status = "Type what you heard, then press Reveal & check. Use Play again to hear it once more.";
        }
        catch (Exception ex)
        {
            Status = $"Could not play audio: {ex.Message}";
        }
        finally
        {
            IsPlaying = false;
        }
    }

    [RelayCommand]
    private void Reveal()
    {
        if (string.IsNullOrEmpty(_sent)) return;
        var score = CwTrainer.Score(_sent, Typed);
        RevealedText = _sent;
        Revealed = true;
        ScoreLine = $"{score.Correct} / {score.Total} correct  ·  {score.AccuracyPercent:F0}%"
                    + (score.AccuracyPercent >= 90 ? "  ✓ ready to advance" : "  — keep practicing");
        Diff = score.Diff;

        // Remember the characters that were missed, for "Practice my misses".
        _lastMissed = MissedChars(_sent, Typed);
        Status = _lastMissed.Count > 0
            ? $"Missed: {string.Join(" ", _lastMissed)}. Press “Practice my misses” to drill just those, or Play for a new group."
            : "Clean copy! Press Play for a new group.";
    }

    [RelayCommand]
    private async Task PracticeMisses()
    {
        if (_lastMissed.Count == 0) { await PlayNew(); return; }
        _sent = CwTrainer.BuildGroups(_lastMissed, Math.Max(1, GroupCount), Math.Max(1, GroupLength), _rng);
        Typed = ""; Revealed = false; RevealedText = ""; ScoreLine = ""; Diff = ""; HasSession = true;
        await PlayCurrentAsync();
    }

    // The distinct expected characters that were not copied correctly at their position.
    private static IReadOnlyList<char> MissedChars(string sent, string typed)
    {
        string exp = new string(sent.Where(c => !char.IsWhiteSpace(c) && c != '<' && c != '>').Select(char.ToUpperInvariant).ToArray());
        string got = new string(typed.Where(c => !char.IsWhiteSpace(c) && c != '<' && c != '>').Select(char.ToUpperInvariant).ToArray());
        var missed = new List<char>();
        for (int i = 0; i < exp.Length; i++)
        {
            char e = exp[i];
            bool ok = i < got.Length && got[i] == e;
            if (!ok && !missed.Contains(e)) missed.Add(e);
        }
        return missed;
    }
}
