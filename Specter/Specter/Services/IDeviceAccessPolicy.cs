namespace Specter.Services;

public interface IDeviceAccessPolicy
{
    bool IsReadOnly { get; }
}
