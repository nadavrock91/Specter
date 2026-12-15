namespace Specter.Services;

public interface ISpecterDataPathProvider
{
    string DataDirectory { get; }
    bool AllowDatabaseCreation { get; }
}

public sealed class SpecterAppDataPathProvider : ISpecterDataPathProvider
{
    public string DataDirectory => FileSystem.AppDataDirectory;
    public bool AllowDatabaseCreation => true;
}
