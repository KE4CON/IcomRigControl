using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Feld-Hell receive window: listens to the radio's RX audio and paints the incoming dot raster
/// as a scrolling picture the operator reads by eye — there is no character decoder and no sync,
/// which is exactly why Feld-Hell stays legible in noise. The raster is drawn TWICE-TALL (two
/// stacked copies of each 14-row column) so that however the column grid happens to line up
/// vertically, a full glyph is always visible in one of the two bands — the same trick fldigi
/// uses. Receive-only — nothing here keys the radio. Non-modal, so the dashboard stays visible.
/// See CLAUDE.md Feld Hell.
/// </summary>
public partial class FeldHellReceiveViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly SettingsService _settingsService;
    private FeldHellReceiveService? _service;

    private const int DisplayColumns = 320;              // how many columns of history are shown
    private const int BandRows = FeldHellProfile.ColumnRows; // 14 raster rows per column
    private const int LineHeight = BandRows * 2;         // twice-tall display (28 rows)

    private readonly List<double[]> _columns = new();    // most-recent columns, oldest first
    private readonly List<double> _accum = new();        // pixels not yet a full 14-row column

    /// How many lines of text the strip holds. The fast kinds fill a line in two to four seconds, too quick
    /// to read as it scrolls, so theirs are kept as a page of lines.
    private int _lines = 1;

    public HellSetting[] Kinds => HellSetting.All;
    [ObservableProperty] private HellSetting _selectedKind = HellSetting.FeldHell;
    [ObservableProperty] private bool _isReceiving;
    [ObservableProperty] private bool _hasRaster;
    [ObservableProperty] private Bitmap? _raster;
    [ObservableProperty] private double _centerHz = 1500;
    [ObservableProperty] private string _signalHint = "No signal";
    [ObservableProperty] private string _status =
        "Set the radio to USB, pick the Kind the other station uses, and tune the signal onto the Center frequency above (1500 Hz by default). Click Start — the text paints across the strip as a picture; read it by eye.";

    public FeldHellReceiveViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
        try
        {
            var settings = _settingsService.Load();
            CenterHz = settings.FeldHellCenterHz;
            SelectedKind = HellSetting.Find(settings.HellKind);
        }
        catch { /* keep default */ }
    }

    [RelayCommand]
    private void StartReceive()
    {
        if (_service is not null) return;
        try
        {
            var settings = _settingsService.Load();
            settings.FeldHellCenterHz = CenterHz;           // load-then-modify: preserve other fields
            settings.HellKind = SelectedKind.Name;
            _settingsService.Save(settings);
            string? device = AudioDevices.RadioAudioDevice(settings, settings.RemoteAudioCaptureDevice);

            _columns.Clear();
            _accum.Clear();
            HasRaster = false;
            Raster = null;
            _lines = SelectedKind.ColumnRate > 40 ? 5 : 1;

            _service = new FeldHellReceiveService(AudioDevices.CreateCapture(), new FeldHellProfile(CenterHz, SelectedKind));
            _service.PixelsDecoded += OnPixelsDecoded;
            _service.SignalPresentChanged += OnSignalPresentChanged;
            _service.Start(device);
            IsReceiving = true;
            SignalHint = "No signal";
            Status = $"Listening for {SelectedKind}… tune the signal onto the Center frequency, and the text will paint across the strip.";
        }
        catch (Exception ex)
        {
            Status = $"Could not start: {ex.Message}";
        }
    }

    [RelayCommand]
    private void StopReceive()
    {
        StopService();
        IsReceiving = false;
        Status = "Stopped.";
    }

    [RelayCommand]
    private void Clear()
    {
        _columns.Clear();
        _accum.Clear();
        HasRaster = false;
        Raster = null;
    }

    private void OnPixelsDecoded(object? sender, IReadOnlyList<double> pixels) => Dispatcher.UIThread.Post(() =>
    {
        foreach (double v in pixels) _accum.Add(v);

        // Regroup the flat pixel stream into 14-row columns (row 0 = bottom, matching the modulator).
        while (_accum.Count >= BandRows)
        {
            var col = new double[BandRows];
            for (int r = 0; r < BandRows; r++) col[r] = _accum[r];
            _accum.RemoveRange(0, BandRows);
            _columns.Add(col);
        }
        if (_lines == 1)
        {
            if (_columns.Count > DisplayColumns) _columns.RemoveRange(0, _columns.Count - DisplayColumns);
        }
        else
        {
            while (_columns.Count > DisplayColumns * _lines) _columns.RemoveRange(0, DisplayColumns); // a full page moves up a line
        }

        if (_columns.Count > 0)
        {
            Raster = BuildRaster();
            HasRaster = true;
        }
    });

    private void OnSignalPresentChanged(object? sender, bool present) => Dispatcher.UIThread.Post(() =>
        SignalHint = present ? "Signal present" : "No signal");

    /// <summary>
    /// Renders the column history as twice-tall grayscale lines. Each column's 14 rows are drawn into the top band and repeated in the bottom band.
    /// </summary>
    private Bitmap BuildRaster()
    {
        int height = LineHeight * _lines;
        var wb = new WriteableBitmap(new PixelSize(DisplayColumns, height), new Vector(96, 96),
            PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var fb = wb.Lock())
        {
            int stride = fb.RowBytes;
            var buf = new byte[stride * height];
            for (int i = 0; i < buf.Length; i++) buf[i] = 255; // white background (also sets A=255)

            // One line scrolls, newest on the right. A page fills from the top left, like writing.
            int xOffset = _lines == 1 ? DisplayColumns - _columns.Count : 0;
            for (int c = 0; c < _columns.Count; c++)
            {
                int x = (xOffset + c) % DisplayColumns;
                int top = (xOffset + c) / DisplayColumns * LineHeight;
                double[] col = _columns[c];
                for (int r = 0; r < BandRows; r++)
                {
                    // Feld-Hell "ink": a strong tone paints dark on a light strip.
                    double v = col[r] < 0 ? 0 : col[r] > 1 ? 1 : col[r];
                    byte ink = (byte)((1.0 - v) * 255);
                    WritePixel(buf, stride, x, top + (BandRows - 1 - r), ink);        // top band, row 0 = bottom
                    WritePixel(buf, stride, x, top + (BandRows - 1 - r) + BandRows, ink); // repeated below
                }
            }
            Marshal.Copy(buf, 0, fb.Address, buf.Length);
        }
        return wb;
    }

    private static void WritePixel(byte[] buf, int stride, int x, int y, byte gray)
    {
        int i = y * stride + x * 4;
        buf[i] = gray; buf[i + 1] = gray; buf[i + 2] = gray; buf[i + 3] = 255; // BGRA
    }

    private void StopService()
    {
        if (_service is not null)
        {
            _service.PixelsDecoded -= OnPixelsDecoded;
            _service.SignalPresentChanged -= OnSignalPresentChanged;
            _service.Stop();
            _service = null;
        }
    }

    public ValueTask DisposeAsync()
    {
        StopService();
        return ValueTask.CompletedTask;
    }
}
