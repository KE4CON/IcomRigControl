using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class RadioManagerTests
{
    private static Transceiver MakeRig(RadioModel model = RadioModel.IC7300) =>
        new(new FakeCivTransport(), model);

    // ── Single radio: behaves exactly like today ──────────────────────────

    [Fact]
    public void SingleRadio_FocusesA_NoSecondRadio()
    {
        var a = MakeRig();
        var mgr = new RadioManager(a);

        Assert.Same(a, mgr.RadioA);
        Assert.Null(mgr.RadioB);
        Assert.False(mgr.HasSecondRadio);
        Assert.Same(a, mgr.Focused);
        Assert.Null(mgr.Unfocused);
    }

    [Fact]
    public void SingleRadio_UserInhibit_AppliesToTheOneRadio()
    {
        var a = MakeRig();
        var mgr = new RadioManager(a);

        Assert.False(a.TransmitInhibited);
        mgr.UserTransmitInhibited = true;
        Assert.True(a.TransmitInhibited);
        mgr.UserTransmitInhibited = false;
        Assert.False(a.TransmitInhibited);
    }

    [Fact]
    public void SingleRadio_FocusOther_IsNoOp()
    {
        var a = MakeRig();
        var mgr = new RadioManager(a);
        mgr.FocusOther();
        Assert.Same(a, mgr.Focused);
    }

    // ── Two radios: the non-focused radio is always held receive-only ─────

    [Fact]
    public void TwoRadios_ADefaultsFocused_BHeldReceiveOnly()
    {
        var a = MakeRig(RadioModel.IC7300);
        var b = MakeRig(RadioModel.IC705);
        var mgr = new RadioManager(a, b);

        Assert.True(mgr.HasSecondRadio);
        Assert.Same(a, mgr.Focused);
        Assert.Same(b, mgr.Unfocused);
        // A is focused: it follows the (default allow) user choice; B is forced inhibited.
        Assert.False(a.TransmitInhibited);
        Assert.True(b.TransmitInhibited);
    }

    [Fact]
    public void TwoRadios_Focus_SwapsWhichIsHeld_AndRaisesEvent()
    {
        var a = MakeRig(RadioModel.IC7300);
        var b = MakeRig(RadioModel.IC705);
        var mgr = new RadioManager(a, b);

        Transceiver? raised = null;
        mgr.FocusChanged += (_, r) => raised = r;

        mgr.Focus(b);

        Assert.Same(b, mgr.Focused);
        Assert.Same(a, mgr.Unfocused);
        Assert.Same(b, raised);
        // Now B may key (user allows), A is the one forced receive-only.
        Assert.False(b.TransmitInhibited);
        Assert.True(a.TransmitInhibited);
    }

    [Fact]
    public void TwoRadios_UserInhibit_AppliesToFocused_UnfocusedStaysHeld()
    {
        var a = MakeRig();
        var b = MakeRig(RadioModel.IC705);
        var mgr = new RadioManager(a, b) { UserTransmitInhibited = true };

        // Both held: A because the user asked, B because it is not focused.
        Assert.True(a.TransmitInhibited);
        Assert.True(b.TransmitInhibited);

        // Operator allows transmit again: only the focused radio (A) is freed.
        mgr.UserTransmitInhibited = false;
        Assert.False(a.TransmitInhibited);
        Assert.True(b.TransmitInhibited);
    }

    [Fact]
    public void TwoRadios_UserInhibit_FollowsFocusAcrossASwitch()
    {
        var a = MakeRig();
        var b = MakeRig(RadioModel.IC705);
        var mgr = new RadioManager(a, b); // user allows TX

        mgr.Focus(b);                      // B now focused and free, A held
        Assert.False(b.TransmitInhibited);
        Assert.True(a.TransmitInhibited);

        mgr.FocusOther();                  // back to A: A free, B held
        Assert.Same(a, mgr.Focused);
        Assert.False(a.TransmitInhibited);
        Assert.True(b.TransmitInhibited);
    }

    [Fact]
    public void Focus_UnknownRadio_IsIgnored()
    {
        var a = MakeRig();
        var b = MakeRig(RadioModel.IC705);
        var mgr = new RadioManager(a, b);
        var stranger = MakeRig();

        bool raised = false;
        mgr.FocusChanged += (_, _) => raised = true;

        mgr.Focus(stranger);

        Assert.Same(a, mgr.Focused);       // unchanged
        Assert.False(raised);
    }

    [Fact]
    public void Focus_SameRadio_DoesNotRaiseButReappliesHold()
    {
        var a = MakeRig();
        var b = MakeRig(RadioModel.IC705);
        var mgr = new RadioManager(a, b);

        bool raised = false;
        mgr.FocusChanged += (_, _) => raised = true;

        // Something cleared B's hold out-of-band; re-focusing A must restore it.
        b.TransmitInhibited = false;
        mgr.Focus(a);

        Assert.False(raised);
        Assert.True(b.TransmitInhibited);
    }
}
