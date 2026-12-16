using Specter.Services;

namespace SpecterTools.Services;

// SpecterTools edits the Windows master's live databases; it never opens phone snapshots.
public sealed class PrimaryDeviceAccessPolicy : IDeviceAccessPolicy
{
    public bool IsReadOnly => false;
}
