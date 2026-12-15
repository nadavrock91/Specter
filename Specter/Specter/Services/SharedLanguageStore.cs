namespace Specter.Services;

public interface ISharedLanguageStore
{
    AppLanguage? Read();
    void Write(AppLanguage language);
}

public sealed class SharedLanguageStore : ISharedLanguageStore
{
    private const string FileName = "specter_language.txt";
    private readonly ISpecterDataPathProvider _paths;

    public SharedLanguageStore(ISpecterDataPathProvider paths)
    {
        _paths = paths;
    }

    public AppLanguage? Read()
    {
        string path = Path.Combine(_paths.DataDirectory, FileName);
        if (!File.Exists(path))
            return null;

        string value = File.ReadAllText(path).Trim();
        return Enum.TryParse(value, ignoreCase: true, out AppLanguage language)
            ? language
            : null;
    }

    public void Write(AppLanguage language)
    {
        Directory.CreateDirectory(_paths.DataDirectory);
        string path = Path.Combine(_paths.DataDirectory, FileName);
        string temporaryPath = path + $".{Guid.NewGuid():N}.tmp";
        File.WriteAllText(temporaryPath, language.ToString());
        File.Move(temporaryPath, path, overwrite: true);
    }
}
