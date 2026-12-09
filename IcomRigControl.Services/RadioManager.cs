using System;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// Coordinates one or two radios for the two-radio-simultaneous feature (Wave 6c).
///
/// There is always a primary radio (A). A second radio (B) is optional and off by
/// default, so a single-radio station behaves exactly as before. When both are
/// connected they both receive and display live at the same time, but exactly ONE
/// radio is "focused" at a time. The focused radio is the one that owns the audio
/// (you hear it), the mic/transmit, and the decode/keyer/web/Winlink windows.
///
/// The safety rule this class enforces: the NON-focused radio is ALWAYS held
/// receive-only (TransmitInhibited), so a stray macro, PTT, or scheduled beacon can
/// never key the radio you are not actively operating. The focused radio instead
/// follows the operator's own master receive-only choice (<see cref="UserTransmitInhibited"/>).
///
/// It only reads/sets each Transceiver's TransmitInhibited flag and tracks which one
/// is focused — it never keys anything itself, so it is pure/unit-testable with
/// demo-backed Transceivers (no hardware).
/// </summary>
public sealed class RadioManager
{
    /// <summary>The primary radio. Always present.</summary>
    public Transceiver RadioA { get; }

    /// <summary>The optional second radio. Null when the station runs one radio.</summary>
    public Transceiver? RadioB { get; }

    /// <summary>True when a second radio is connected.</summary>
    public bool HasSecondRadio => RadioB is not null;

    /// <summary>The radio currently owning the audio, mic/transmit and the shared windows.</summary>
    public Transceiver Focused { get; private set; }

    /// <summary>The radio that is NOT focused (always held receive-only), or null with one radio.</summary>
    public Transceiver? Unfocused =>
        RadioB is null ? null : (ReferenceEquals(Focused, RadioA) ? RadioB : RadioA);

    /// <summary>Raised after the focused radio changes, with the new focused radio.</summary>
    public event EventHandler<Transceiver>? FocusChanged;

    private bool _userTransmitInhibited;

    /// <summary>
    /// The operator's own master receive-only switch (the red dashboard banner). It
    /// applies to the FOCUSED radio only; the non-focused radio is forced receive-only
    /// regardless. With one radio this is simply that radio's TransmitInhibited.
    /// </summary>
    public bool UserTransmitInhibited
    {
        get => _userTransmitInhibited;
        set
        {
            _userTransmitInhibited = value;
            ApplyInhibit();
        }
    }

    public RadioManager(Transceiver radioA, Transceiver? radioB = null)
    {
        RadioA = radioA ?? throw new ArgumentNullException(nameof(radioA));
        RadioB = radioB;
        Focused = radioA;
        ApplyInhibit();
    }

    /// <summary>
    /// Focus a radio (the one you want to hear and operate). Must be RadioA or RadioB;
    /// any other instance is ignored. Re-applies the receive-only rule and, if the
    /// focus actually moved, raises <see cref="FocusChanged"/>.
    /// </summary>
    public void Focus(Transceiver radio)
    {
        if (!ReferenceEquals(radio, RadioA) && !ReferenceEquals(radio, RadioB))
            return;
        if (ReferenceEquals(radio, Focused))
        {
            ApplyInhibit();
            return;
        }
        Focused = radio;
        ApplyInhibit();
        FocusChanged?.Invoke(this, Focused);
    }

    /// <summary>Switch focus to the other radio (no-op with a single radio).</summary>
    public void FocusOther()
    {
        if (Unfocused is { } other)
            Focus(other);
    }

    /// <summary>
    /// The focused radio keys only when the operator allows it; the non-focused radio
    /// is always held receive-only so nothing can key the radio you are not operating.
    /// </summary>
    private void ApplyInhibit()
    {
        Focused.TransmitInhibited = _userTransmitInhibited;
        if (Unfocused is { } other)
            other.TransmitInhibited = true;
    }
}
