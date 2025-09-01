namespace VoicemeeterAPI;

/// <summary>
/// Audio device types
/// </summary>
public enum DeviceType
{
    MME = 1,
    WDM = 3,
    KS = 4,
    ASIO = 5
}

/// <summary>
/// Audio device information
/// </summary>
public class AudioDevice
{
    public int Index { get; set; }
    public DeviceType Type { get; set; }
    public string Name { get; set; } = string.Empty;
    public string HardwareId { get; set; } = string.Empty;

    public string TypeName => Type switch
    {
        DeviceType.MME  => "MME",
        DeviceType.WDM  => "WDM",
        DeviceType.KS   => "KS",
        DeviceType.ASIO => "ASIO",
        _               => "Unknown"
    };

    public override string ToString()
    {
        return $"{TypeName}: {Name}";
    }
}