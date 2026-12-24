using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Group 6 of "control every radio feature Icom documents": the IC-705-only settings. DSQL/CSQL
/// (16 5B), the tone squelch type (16 5D), Share Pictures (1A 0A) and the DV Set items (22 02-05)
/// go into SteppedControls, which the Classic drawer and the Console layout both show; the CSQL
/// code (1B 07) sits beside the DTCS code in the FM tones panel of both layouts. Nothing here keys
/// the radio.
/// </summary>
public partial class RadioPanelViewModel
{
    private readonly Dictionary<Ic705Setting, SteppedControlViewModel> _ic705Stepped = new();

    /// The DV CSQL codes, 00-99 (IC-705 CI-V Reference p.23).
    public IReadOnlyList<string> CsqlCodes { get; } =
        Enumerable.Range(0, 100).Select(c => c.ToString("00")).ToArray();

    [ObservableProperty]
    private string _selectedCsqlCode = "00";

    private void BuildIc705Controls()
    {
        if (!IsIc705) return;

        var dsql = new SteppedControlViewModel("DSQL", CivCommands.FuncDigitalSquelch,
            new (byte, string)[]
            {
                (CivCommands.DigitalSquelchOff, "OFF"),
                (CivCommands.DigitalSquelchDsql, "DSQL"),
                (CivCommands.DigitalSquelchCsql, "CSQL"),
            },
            v => _transceiver.SetFunctionAsync(CivCommands.FuncDigitalSquelch, v));
        SteppedControls.Add(dsql);
        _steppedBySub[CivCommands.FuncDigitalSquelch] = dsql;

        // The radio's TONE button choices, including the split ones (T = transmit, R = receive).
        var toneType = new SteppedControlViewModel("Tone type", CivCommands.FuncToneSquelchType,
            new (byte, string)[]
            {
                (0x00, "OFF"), (0x01, "TONE"), (0x02, "TSQL"), (0x03, "DTCS"),
                (0x06, "DTCS(T)"), (0x07, "TONE(T)/DTCS(R)"), (0x08, "DTCS(T)/TSQL(R)"),
                (0x09, "TONE(T)/TSQL(R)"),
            },
            async v =>
            {
                await _transceiver.SetFunctionAsync(CivCommands.FuncToneSquelchType, v);
                // The type also turns the Tone / TSQL / DTCS switches on or off: ask for them again.
                foreach (var sub in new[] { CivCommands.FuncRepeaterTone, CivCommands.FuncToneSquelch, CivCommands.FuncDtcs })
                    await _transceiver.ReadFunctionAsync(sub);
            });
        SteppedControls.Add(toneType);
        _steppedBySub[CivCommands.FuncToneSquelchType] = toneType;

        void Setting(string name, Ic705Setting setting, byte pseudoSub)
        {
            var vm = new SteppedControlViewModel(name, pseudoSub, Ic705Settings.Values(setting),
                v => _transceiver.SetIc705SettingAsync(setting, v));
            SteppedControls.Add(vm);
            _ic705Stepped[setting] = vm;
        }
        // Pseudo sub-commands 0xF5-0xF9: these are not command-16 functions.
        Setting("Share pictures", Ic705Setting.SharePictures, 0xF9);
        Setting("DV data TX", Ic705Setting.DvDataTx, 0xF8);
        Setting("Fast data", Ic705Setting.DvFastData, 0xF7);
        Setting("GPS data speed", Ic705Setting.DvGpsDataSpeed, 0xF6);
        Setting("DV TX delay", Ic705Setting.DvTxDelay, 0xF5);

        _transceiver.Ic705SettingChanged += (_, e) =>
            Dispatcher.UIThread.Post(() =>
            {
                if (_ic705Stepped.TryGetValue(e.Setting, out var vm)) vm.SetFromValue(e.Value);
            });
        _transceiver.CsqlCodeChanged += (_, code) =>
            Dispatcher.UIThread.Post(() => SelectedCsqlCode = code.ToString("00"));
    }

    /// Send the selected CSQL code (1B 07). Turn DSQL to CSQL to use it (DV mode).
    [RelayCommand]
    private async Task ApplyCsql()
    {
        if (!IsConnected || !IsIc705) return;
        if (!int.TryParse(SelectedCsqlCode, out int code)) return;
        if (await _transceiver.SetCsqlCodeAsync(code))
            StatusMessage = $"CSQL code {code:00} sent. Set DSQL to CSQL to use it (DV mode).";
    }
}
