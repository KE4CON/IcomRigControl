namespace IcomRigControl.RigModel;

/// <summary>
/// What the radio is running on, as reported by CI-V command 1A 0B (chiefly the IC-705,
/// which decides this from its current supply voltage). <see cref="Unknown"/> until the
/// first successful read, and stays Unknown on a radio that doesn't answer the command.
/// </summary>
public enum PowerSource
{
    Unknown,
    External,
    Battery
}
