namespace Specter.Services;

public static class LeadPhoneDisplay
{
    public static string Format(string? phoneNumber, bool privacyMode) =>
        privacyMode ? AppStrings.Mask(phoneNumber) : phoneNumber ?? string.Empty;
}
