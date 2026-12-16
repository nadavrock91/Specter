namespace Specter.Services;

public sealed class ReadOnlyDatabaseException : InvalidOperationException
{
    public ReadOnlyDatabaseException() : base(AppStrings.ReadOnlyOnDevice) { }
}
