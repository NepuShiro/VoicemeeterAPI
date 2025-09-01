namespace VoicemeeterAPI;

/// <summary>
/// Voicemeeter version types
/// </summary>
public enum VoicemeeterType
{
    None = 0,
    Voicemeeter = 1,
    Banana = 2,
    Potato = 3
}

/// <summary>
/// High-level wrapper for Voicemeeter Remote API
/// </summary>
public class VoicemeeterClient : IDisposable
{
    private bool _isInitialized;
    private bool _isLoggedIn;

    /// <summary>
    /// Initialize and login to Voicemeeter
    /// </summary>
    /// <returns>True if successful</returns>
    public bool Initialize()
    {
        if (_isInitialized) return true;

        int result = VoicemeeterRemote.Initialize();
        if (result < 0) return false;

        _isInitialized = true;

        result = VoicemeeterRemote.Login();
        if (result < 0) return false;

        _isLoggedIn = true;

        // Initialize parameters
        VoicemeeterRemote.IsParametersDirty();
        VoicemeeterRemote.MacroButtonIsDirty();

        return true;
    }

    /// <summary>
    /// Check if parameters have changed (call this periodically)
    /// </summary>
    /// <returns>True if parameters changed</returns>
    public bool IsParametersDirty()
    {
        if (!_isLoggedIn) return false;
        return VoicemeeterRemote.IsParametersDirty() > 0;
    }

    /// <summary>
    /// Get strip gain value
    /// </summary>
    /// <param name="stripIndex">Strip index (0-based)</param>
    /// <returns>Gain value in dB</returns>
    public float GetStripGain(int stripIndex)
    {
        VoicemeeterRemote.GetParameterFloat($"Strip[{stripIndex}].Gain", out float value);
        return value;
    }

    /// <summary>
    /// Set strip gain value
    /// </summary>
    /// <param name="stripIndex">Strip index (0-based)</param>
    /// <param name="gainDb">Gain value in dB (-60 to +12)</param>
    public void SetStripGain(int stripIndex, float gainDb)
    {
        VoicemeeterRemote.SetParameterFloat($"Strip[{stripIndex}].Gain", gainDb);
    }

    /// <summary>
    /// Get strip mute state
    /// </summary>
    /// <param name="stripIndex">Strip index (0-based)</param>
    /// <returns>True if muted</returns>
    public bool GetStripMute(int stripIndex)
    {
        VoicemeeterRemote.GetParameterFloat($"Strip[{stripIndex}].Mute", out float value);
        return value > 0;
    }

    /// <summary>
    /// Set strip mute state
    /// </summary>
    /// <param name="stripIndex">Strip index (0-based)</param>
    /// <param name="muted">True to mute, false to unmute</param>
    public void SetStripMute(int stripIndex, bool muted)
    {
        VoicemeeterRemote.SetParameterFloat($"Strip[{stripIndex}].Mute", muted ? 1.0f : 0.0f);
    }

    /// <summary>
    /// Get bus gain value
    /// </summary>
    /// <param name="busIndex">Bus index (0-based)</param>
    /// <returns>Gain value in dB</returns>
    public float GetBusGain(int busIndex)
    {
        VoicemeeterRemote.GetParameterFloat($"Bus[{busIndex}].Gain", out float value);
        return value;
    }

    /// <summary>
    /// Set bus gain value
    /// </summary>
    /// <param name="busIndex">Bus index (0-based)</param>
    /// <param name="gainDb">Gain value in dB (-60 to +12)</param>
    public void SetBusGain(int busIndex, float gainDb)
    {
        VoicemeeterRemote.SetParameterFloat($"Bus[{busIndex}].Gain", gainDb);
    }

    /// <summary>
    /// Get bus mute state
    /// </summary>
    /// <param name="busIndex">Bus index (0-based)</param>
    /// <returns>True if muted</returns>
    public bool GetBusMute(int busIndex)
    {
        VoicemeeterRemote.GetParameterFloat($"Bus[{busIndex}].Mute", out float value);
        return value > 0;
    }

    /// <summary>
    /// Set bus mute state
    /// </summary>
    /// <param name="busIndex">Bus index (0-based)</param>
    /// <param name="muted">True to mute, false to unmute</param>
    public void SetBusMute(int busIndex, bool muted)
    {
        VoicemeeterRemote.SetParameterFloat($"Bus[{busIndex}].Mute", muted ? 1.0f : 0.0f);
    }

    /// <summary>
    /// Get strip bus assignment
    /// </summary>
    /// <param name="stripIndex">Strip index (0-based)</param>
    /// <param name="busName">Bus name (A1, A2, A3, A4, A5, B1, B2, B3)</param>
    /// <returns>True if assigned to a bus</returns>
    public bool GetStripBusAssignment(int stripIndex, string busName)
    {
        VoicemeeterRemote.GetParameterFloat($"Strip[{stripIndex}].{busName.ToLower()}", out float value);
        return value > 0;
    }

    /// <summary>
    /// Set strip bus assignment
    /// </summary>
    /// <param name="stripIndex">Strip index (0-based)</param>
    /// <param name="busName">Bus name (A1, A2, A3, A4, A5, B1, B2, B3)</param>
    /// <param name="assigned">True to assign, false to unassign</param>
    public void SetStripBusAssignment(int stripIndex, string busName, bool assigned)
    {
        VoicemeeterRemote.SetParameterFloat($"Strip[{stripIndex}].{busName.ToLower()}", assigned ? 1.0f : 0.0f);
    }

    /// <summary>
    /// Get audio level for a channel
    /// </summary>
    /// <param name="channel">Channel index</param>
    /// <param name="type">Level type (0=pre-fader, 1=post-fader, 2=post-mute)</param>
    /// <returns>Audio level (0.0 to 1.0)</returns>
    public float GetLevel(int channel, int type = 0)
    {
        VoicemeeterRemote.GetLevel(type, channel, out float value);
        return value;
    }

    /// <summary>
    /// Execute a special command
    /// </summary>
    /// <param name="command">Command name (e.g., "Command.Restart", "Command.Show")</param>
    /// <param name="value">Command value</param>
    public void ExecuteCommand(string command, float value = 1.0f)
    {
        VoicemeeterRemote.SetParameterFloat(command, value);
    }

    /// <summary>
    /// Execute a string command
    /// </summary>
    /// <param name="command">Command name (e.g., "Command.Load", "Command.Save")</param>
    /// <param name="value">Command value (filename, etc.)</param>
    public void ExecuteCommand(string command, string value)
    {
        VoicemeeterRemote.SetParameterString(command, value);
    }

    /// <summary>
    /// Load configuration from a file
    /// </summary>
    /// <param name="filename">XML configuration file path</param>
    public void LoadConfiguration(string filename)
    {
        VoicemeeterRemote.SetParameterString("Command.Load", filename);
    }

    /// <summary>
    /// Save configuration to file
    /// </summary>
    /// <param name="filename">XML configuration file path</param>
    public void SaveConfiguration(string filename)
    {
        VoicemeeterRemote.SetParameterString("Command.Save", filename);
    }

    /// <summary>
    /// Restart Voicemeeter audio engine
    /// </summary>
    public void RestartAudioEngine()
    {
        VoicemeeterRemote.SetParameterFloat("Command.Restart", 1.0f);
    }

    /// <summary>
    /// Show Voicemeeter GUI
    /// </summary>
    public void ShowVoicemeeter()
    {
        VoicemeeterRemote.SetParameterFloat("Command.Show", 1.0f);
    }

    /// <summary>
    /// Shutdown Voicemeeter
    /// </summary>
    public void Shutdown()
    {
        VoicemeeterRemote.SetParameterFloat("Command.Shutdown", 1.0f);
    }

    /// <summary>
    /// Set an audio device for a strip
    /// </summary>
    /// <param name="stripIndex">Strip index (0-based)</param>
    /// <param name="deviceType">Device type ("wdm", "mme", "ks", "asio")</param>
    /// <param name="deviceName">Device name (empty string to unselect)</param>
    public void SetStripDevice(int stripIndex, string deviceType, string deviceName)
    {
        VoicemeeterRemote.SetParameterString($"Strip[{stripIndex}].device.{deviceType}", deviceName);
    }

    /// <summary>
    /// Set an audio device for a bus
    /// </summary>
    /// <param name="busIndex">Bus index (0-based)</param>
    /// <param name="deviceType">Device type ("wdm", "mme", "ks", "asio")</param>
    /// <param name="deviceName">Device name (empty string to unselect)</param>
    public void SetBusDevice(int busIndex, string deviceType, string deviceName)
    {
        VoicemeeterRemote.SetParameterString($"Bus[{busIndex}].device.{deviceType}", deviceName);
    }

    /// <summary>
    /// Get Voicemeeter type
    /// </summary>
    /// <returns>Voicemeeter type (1=Voicemeeter, 2=Banana, 3=Potato)</returns>
    public VoicemeeterType GetVoicemeeterType()
    {
        VoicemeeterRemote.GetVoicemeeterType(out int type);
        return (VoicemeeterType)type;
    }

    /// <summary>
    /// Get available input devices
    /// </summary>
    /// <returns>List of audio devices</returns>
    public List<AudioDevice> GetInputDevices()
    {
        var devices = new List<AudioDevice>();
        int deviceCount = VoicemeeterRemote.InputGetDeviceNumber();

        for (int i = 0; i < deviceCount; i++)
        {
            if (VoicemeeterRemote.InputGetDeviceDesc(i, out int type, out string name, out string hardwareId) == 0)
            {
                devices.Add(new AudioDevice
                {
                    Index = i,
                    Type = (DeviceType)type,
                    Name = name,
                    HardwareId = hardwareId
                });
            }
        }

        return devices;
    }

    /// <summary>
    /// Get available output devices
    /// </summary>
    /// <returns>List of audio devices</returns>
    public List<AudioDevice> GetOutputDevices()
    {
        var devices = new List<AudioDevice>();
        int deviceCount = VoicemeeterRemote.OutputGetDeviceNumber();

        for (int i = 0; i < deviceCount; i++)
        {
            if (VoicemeeterRemote.OutputGetDeviceDesc(i, out int type, out string name, out string hardwareId) == 0)
            {
                devices.Add(new AudioDevice
                {
                    Index = i,
                    Type = (DeviceType)type,
                    Name = name,
                    HardwareId = hardwareId
                });
            }
        }

        return devices;
    }

    public void Dispose()
    {
        if (_isLoggedIn)
        {
            VoicemeeterRemote.Logout();
            _isLoggedIn = false;
        }

        if (_isInitialized)
        {
            VoicemeeterRemote.Cleanup();
            _isInitialized = false;
        }
    }
}