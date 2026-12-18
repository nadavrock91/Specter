using Specter.Services;

namespace SpecterTools;

// SpecterTools never owned the old lead preferences. It waits for Specter to
// migrate them into the shared database instead of seeding misleading defaults.
public sealed class ToolsLegacyLeadSettingsSource : ILegacyLeadSettingsSource
{
    public LegacyLeadSettingsImport? Capture() => null;
}
