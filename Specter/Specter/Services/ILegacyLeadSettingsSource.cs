using Specter.Models;

namespace Specter.Services;

public interface ILegacyLeadSettingsSource
{
    // Null means this host has no legacy settings to migrate.
    LegacyLeadSettingsImport? Capture();
}

public sealed record LegacyLeadSettingsImport(LeadSetupSettings Settings, Action Clear);
