using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// CW keyer (command 17) and voice TX memory (command 28) sender. CW macros are
/// editable and persisted to settings; the radio transmits them as CW (it must
/// be in a CW mode). Voice memories are recorded on the radio itself — this just
/// triggers T1-T8.
/// </summary>
public partial class CwKeyerViewModel : ViewModelBase, IDisposable
{
    private readonly Transceiver _transceiver;
    private readonly SettingsService _settingsService;

    public ObservableCollection<CwMessageSlot> CwMessages { get; } = new();

    /// Voice TX memory slots T1-T8, for the fire buttons.
    public List<int> VoiceSlots { get; } = Enumerable.Range(1, 8).ToList();

    [ObservableProperty]
    private string _status = "Ready. The radio must be connected (and in CW mode for CW).";

    /// The radio's own memory keyer, M1-M8 (command 1A 02): up to 70 characters each, stored
    /// in the radio and sent from its own KEYER screen.
    public ObservableCollection<RadioKeyerSlot> RadioMemories { get; } = new();

    public int RadioMemoryMaxLength => IcomRigControl.CivEngine.CivFrameBuilder.KeyerMemoryMaxLength;

    public CwKeyerViewModel(Transceiver transceiver, SettingsService settingsService)
    {
        _transceiver = transceiver;
        _settingsService = settingsService;

        for (int i = 1; i <= 8; i++)
        {
            var slot = new RadioKeyerSlot(i);
            if (_transceiver.KeyerMemories.TryGetValue(i, out var known)) slot.SetFromRadio(known);
            RadioMemories.Add(slot);
        }
        _transceiver.KeyerMemoryChanged += OnKeyerMemoryChanged;

        var messages = _settingsService.Load().CwMessages;
        for (int i = 0; i < 8; i++)
            CwMessages.Add(new CwMessageSlot(i + 1, i < messages.Count ? messages[i] : ""));
    }

    [RelayCommand]
    private async Task SendCw(CwMessageSlot? slot)
    {
        if (slot is null || string.IsNullOrWhiteSpace(slot.Text))
        {
            Status = "That memory is empty.";
            return;
        }
        try
        {
            await _transceiver.SendCwMessageAsync(slot.Text);
            Status = $"Sent M{slot.Index} (up to 30 chars): {slot.Text}";
        }
        catch (Exception ex)
        {
            Status = $"CW send error: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task StopCw()
    {
        try
        {
            await _transceiver.AbortCwAsync();
            Status = "CW transmission stopped.";
        }
        catch (Exception ex)
        {
            Status = $"CW stop error: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SendVoice(int slot)
    {
        try
        {
            await _transceiver.SendVoiceMemoryAsync(slot);
            Status = $"Sent voice memory T{slot} (must be recorded on the radio first).";
        }
        catch (Exception ex)
        {
            Status = $"Voice send error: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task StopVoice()
    {
        try
        {
            await _transceiver.StopVoiceMemoryAsync();
            Status = "Voice transmission stopped.";
        }
        catch (Exception ex)
        {
            Status = $"Voice stop error: {ex.Message}";
        }
    }

    private void OnKeyerMemoryChanged(object? sender, (int Channel, string Text) e) =>
        Dispatcher.UIThread.Post(() =>
        {
            var slot = RadioMemories.FirstOrDefault(m => m.Index == e.Channel);
            if (slot is null) return;
            slot.SetFromRadio(e.Text);
            Status = $"Radio memory M{e.Channel} read: {(e.Text.Length == 0 ? "(empty)" : e.Text)}";
        });

    /// Ask the radio for its M1-M8; the boxes fill in as the replies arrive.
    [RelayCommand]
    private async Task ReadRadioMemories()
    {
        if (!_transceiver.IsConnected)
        {
            Status = "Connect to the radio first.";
            return;
        }
        try
        {
            Status = "Reading M1-M8 from the radio…";
            await _transceiver.ReadKeyerMemoriesAsync();
        }
        catch (Exception ex)
        {
            Status = $"Read error: {ex.Message}";
        }
    }

    /// Store one box in the radio. Only after that channel has been read, so you always see what
    /// you are replacing.
    [RelayCommand]
    private async Task WriteRadioMemory(RadioKeyerSlot? slot)
    {
        if (slot is null) return;
        if (!_transceiver.IsConnected)
        {
            Status = "Connect to the radio first.";
            return;
        }
        if (!slot.HasBeenRead)
        {
            Status = $"Click Read from radio first, so you can see what M{slot.Index} holds before replacing it.";
            return;
        }
        string clean = IcomRigControl.CivEngine.CivFrameBuilder.CleanKeyerMemoryText(slot.Text);
        if (!string.Equals(clean, (slot.Text ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
            Status = $"M{slot.Index}: characters the radio cannot store were left out.";
        try
        {
            await _transceiver.WriteKeyerMemoryAsync(slot.Index, clean);
            Status = clean.Length == 0 ? $"Radio memory M{slot.Index} cleared." : $"Stored in radio memory M{slot.Index}: {clean}";
        }
        catch (Exception ex)
        {
            Status = $"Write error: {ex.Message}";
        }
    }

    public void Dispose() => _transceiver.KeyerMemoryChanged -= OnKeyerMemoryChanged;

    [RelayCommand]
    private void SaveMessages()
    {
        try
        {
            var settings = _settingsService.Load();
            settings.CwMessages = CwMessages.Select(m => m.Text ?? "").ToList();
            _settingsService.Save(settings);
            Status = "CW messages saved.";
        }
        catch (Exception ex)
        {
            Status = $"Save error: {ex.Message}";
        }
    }
}

/// A single editable CW macro slot (M1-M8).
public partial class CwMessageSlot : ObservableObject
{
    public int Index { get; }

    [ObservableProperty]
    private string _text;

    public CwMessageSlot(int index, string text)
    {
        Index = index;
        _text = text;
    }
}

/// One of the radio's own memory keyer channels (M1-M8, command 1A 02).
public partial class RadioKeyerSlot : ObservableObject
{
    public int Index { get; }

    [ObservableProperty]
    private string _text = "";

    /// True once the radio has reported this channel, so Write never replaces text unseen.
    [ObservableProperty]
    private bool _hasBeenRead;

    public RadioKeyerSlot(int index) => Index = index;

    public void SetFromRadio(string text)
    {
        Text = text;
        HasBeenRead = true;
    }
}
