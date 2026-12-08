using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>What a running macro can do. Injected so the runner is fully unit-testable
/// with a fake; the real implementation (<see cref="TransceiverMacroActions"/>) routes
/// every keying action through the Transceiver, so TX-Inhibit + the SWR guard apply.</summary>
public interface IMacroActions
{
    Task FrequencyAsync(long hz, CancellationToken ct);
    Task ModeAsync(string mode, CancellationToken ct);
    Task PttAsync(bool on, CancellationToken ct);
    Task CwAsync(string text, CancellationToken ct);
    Task FilterAsync(int filter, CancellationToken ct);
    Task SplitAsync(bool on, CancellationToken ct);
    Task PowerAsync(bool on, CancellationToken ct);
    Task SayAsync(string text, CancellationToken ct);
    void Log(string message);
}

/// <summary>Raised as each action step begins, so the UI can highlight it and log it.</summary>
public sealed record MacroStepEvent(int LineNumber, string Text);

/// <summary>How a macro run ended.</summary>
public enum MacroRunResult { Completed, Stopped, Error }

/// <summary>
/// Executes a parsed <see cref="MacroProgram"/> against an <see cref="IMacroActions"/> sink.
/// Honors the CancellationToken throughout (Stop), handles REPEAT/REPEAT FOREVER loops, and
/// ALWAYS unkeys the transmitter when it finishes — completed, stopped, or errored — so a
/// macro can never leave the radio keyed.
/// </summary>
public sealed class MacroRunner
{
    private readonly IMacroActions _actions;

    public MacroRunner(IMacroActions actions)
        => _actions = actions ?? throw new ArgumentNullException(nameof(actions));

    /// <summary>Fired (on the running thread) as each action step starts.</summary>
    public event EventHandler<MacroStepEvent>? StepStarting;

    /// <summary>Fired for a LOG line, an error, or a completion message.</summary>
    public event EventHandler<string>? Message;

    public async Task<MacroRunResult> RunAsync(MacroProgram program, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(program);
        try
        {
            await RunNodesAsync(program.Nodes, ct).ConfigureAwait(false);
            return MacroRunResult.Completed;
        }
        catch (OperationCanceledException)
        {
            return MacroRunResult.Stopped;
        }
        catch (Exception ex)
        {
            Raise("Error: " + ex.Message);
            return MacroRunResult.Error;
        }
        finally
        {
            // Safety net: never leave the radio keyed, however the run ended.
            try { await _actions.PttAsync(false, CancellationToken.None).ConfigureAwait(false); }
            catch { /* best-effort */ }
        }
    }

    private async Task RunNodesAsync(IReadOnlyList<MacroNode> nodes, CancellationToken ct)
    {
        foreach (var node in nodes)
        {
            ct.ThrowIfCancellationRequested();
            switch (node)
            {
                case RepeatNode rep when rep.Forever:
                    while (true)
                    {
                        ct.ThrowIfCancellationRequested();
                        await RunNodesAsync(rep.Children, ct).ConfigureAwait(false);
                    }
                case RepeatNode rep:
                    for (int i = 0; i < rep.Count; i++)
                    {
                        ct.ThrowIfCancellationRequested();
                        await RunNodesAsync(rep.Children, ct).ConfigureAwait(false);
                    }
                    break;
                case ActionNode act:
                    StepStarting?.Invoke(this, new MacroStepEvent(act.LineNumber, act.RawLine));
                    await DispatchAsync(act, ct).ConfigureAwait(false);
                    break;
            }
        }
    }

    private async Task DispatchAsync(ActionNode act, CancellationToken ct)
    {
        switch (act.Verb)
        {
            case MacroVerb.Freq:
                await _actions.FrequencyAsync(MacroScript.ParseFrequencyHz(act.Argument), ct).ConfigureAwait(false);
                break;
            case MacroVerb.Mode:
                await _actions.ModeAsync(act.Argument, ct).ConfigureAwait(false);
                break;
            case MacroVerb.Ptt:
                await _actions.PttAsync(act.Argument == "ON", ct).ConfigureAwait(false);
                break;
            case MacroVerb.Cw:
                await _actions.CwAsync(act.Argument, ct).ConfigureAwait(false);
                break;
            case MacroVerb.Wait:
                await Task.Delay(MacroScript.ParseWaitMs(act.Argument), ct).ConfigureAwait(false);
                break;
            case MacroVerb.Filter:
                await _actions.FilterAsync(int.Parse(act.Argument), ct).ConfigureAwait(false);
                break;
            case MacroVerb.Split:
                await _actions.SplitAsync(act.Argument == "ON", ct).ConfigureAwait(false);
                break;
            case MacroVerb.Power:
                await _actions.PowerAsync(act.Argument == "ON", ct).ConfigureAwait(false);
                break;
            case MacroVerb.Say:
                await _actions.SayAsync(act.Argument, ct).ConfigureAwait(false);
                break;
            case MacroVerb.Log:
                _actions.Log(act.Argument);
                Raise(act.Argument);
                break;
        }
    }

    private void Raise(string message) => Message?.Invoke(this, message);
}

/// <summary>
/// The real action sink: drives the live <see cref="Transceiver"/>. Keying (PTT, CW) goes
/// through the Transceiver's own methods, which refuse to key when TransmitInhibited is set
/// and are cut by the SWR guard — so a macro is held to the same transmit safety as every
/// other feature. SAY is routed to an optional speech callback (supplied by the UI), and LOG
/// to an optional log callback; both no-op if not provided.
/// </summary>
public sealed class TransceiverMacroActions : IMacroActions
{
    private readonly Transceiver _tx;
    private readonly Func<string, CancellationToken, Task>? _say;
    private readonly Action<string>? _log;

    public TransceiverMacroActions(Transceiver transceiver,
        Func<string, CancellationToken, Task>? say = null,
        Action<string>? log = null)
    {
        _tx = transceiver ?? throw new ArgumentNullException(nameof(transceiver));
        _say = say;
        _log = log;
    }

    public Task FrequencyAsync(long hz, CancellationToken ct) => _tx.SetFrequencyAsync(hz, ct);
    public Task ModeAsync(string mode, CancellationToken ct) => _tx.SetModeAsync(mode, ct);
    public Task PttAsync(bool on, CancellationToken ct) => _tx.SetPttAsync(on, ct);
    public Task CwAsync(string text, CancellationToken ct) => _tx.SendCwMessageAsync(text, ct);
    public Task FilterAsync(int filter, CancellationToken ct) => _tx.SetFilterAsync((byte)filter, ct);
    public Task SplitAsync(bool on, CancellationToken ct) => _tx.SetSplitAsync(on, ct);
    public Task PowerAsync(bool on, CancellationToken ct) => on ? _tx.PowerOnAsync(ct) : _tx.PowerOffAsync(ct);

    public async Task SayAsync(string text, CancellationToken ct)
    {
        if (_say is not null) await _say(text, ct).ConfigureAwait(false);
    }

    public void Log(string message) => _log?.Invoke(message);
}
