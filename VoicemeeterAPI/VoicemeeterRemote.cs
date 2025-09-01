using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace VoicemeeterAPI;

/// <summary>
/// C# wrapper for Voicemeeter Remote API
/// Based on VoicemeeterRemote API version 3.1.0.1
/// </summary>
public static class VoicemeeterRemote
{
#region Constants

    // Device Types
    public const int VBVMR_DEVTYPE_MME = 1;
    public const int VBVMR_DEVTYPE_WDM = 3;
    public const int VBVMR_DEVTYPE_KS = 4;
    public const int VBVMR_DEVTYPE_ASIO = 5;

    // Callback Commands
    public const int VBVMR_CBCOMMAND_STARTING = 1;
    public const int VBVMR_CBCOMMAND_ENDING = 2;
    public const int VBVMR_CBCOMMAND_CHANGE = 3;
    public const int VBVMR_CBCOMMAND_BUFFER_IN = 10;
    public const int VBVMR_CBCOMMAND_BUFFER_OUT = 11;
    public const int VBVMR_CBCOMMAND_BUFFER_MAIN = 20;

#endregion

#region Structures

    [StructLayout(LayoutKind.Sequential)]
    public struct AudioBuffer
    {
        public int SampleRate;      // audiobuffer_sr
        public int SamplesPerFrame; // audiobuffer_nbs
        public int InputChannels;   // audiobuffer_nbi
        public int OutputChannels;  // audiobuffer_nbo

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 128)]
        public IntPtr[] InputBuffers; // audiobuffer_r[128]

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 128)]
        public IntPtr[] OutputBuffers; // audiobuffer_w[128]
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AudioInfo
    {
        public int SampleRate;
        public int SamplesPerFrame;
    }

#endregion

#region Delegates

    public delegate int AudioCallback(IntPtr lpUser, int nCommand, IntPtr lpData, int nnn);

#endregion

#region Native DLL Imports

    private static IntPtr _dllHandle = IntPtr.Zero;

    // Function pointers
    private static IntPtr _loginPtr = IntPtr.Zero;
    private static IntPtr _logoutPtr = IntPtr.Zero;
    private static IntPtr _runVoicemeeterPtr = IntPtr.Zero;
    private static IntPtr _getVoicemeeterTypePtr = IntPtr.Zero;
    private static IntPtr _getVoicemeeterVersionPtr = IntPtr.Zero;
    private static IntPtr _isParametersDirtyPtr = IntPtr.Zero;
    private static IntPtr _getParameterFloatPtr = IntPtr.Zero;
    private static IntPtr _getParameterStringPtr = IntPtr.Zero;
    private static IntPtr _setParameterFloatPtr = IntPtr.Zero;
    private static IntPtr _setParameterStringPtr = IntPtr.Zero;
    private static IntPtr _setParametersPtr = IntPtr.Zero;
    private static IntPtr _getLevelPtr = IntPtr.Zero;
    private static IntPtr _getMidiMessagePtr = IntPtr.Zero;
    private static IntPtr _macroButtonIsDirtyPtr = IntPtr.Zero;
    private static IntPtr _macroButtonGetStatusPtr = IntPtr.Zero;
    private static IntPtr _macroButtonSetStatusPtr = IntPtr.Zero;
    private static IntPtr _inputGetDeviceNumberPtr = IntPtr.Zero;
    private static IntPtr _inputGetDeviceDescPtr = IntPtr.Zero;
    private static IntPtr _outputGetDeviceNumberPtr = IntPtr.Zero;
    private static IntPtr _outputGetDeviceDescPtr = IntPtr.Zero;
    private static IntPtr _audioCallbackRegisterPtr = IntPtr.Zero;
    private static IntPtr _audioCallbackStartPtr = IntPtr.Zero;
    private static IntPtr _audioCallbackStopPtr = IntPtr.Zero;
    private static IntPtr _audioCallbackUnregisterPtr = IntPtr.Zero;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LoadLibrary(string lpFileName);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeLibrary(IntPtr hModule);

    // Delegate types for function pointers
    private delegate int LoginDelegate();

    private delegate int LogoutDelegate();

    private delegate int RunVoicemeeterDelegate(int vmType);

    private delegate int GetVoicemeeterTypeDelegate(ref int pType);

    private delegate int GetVoicemeeterVersionDelegate(ref int pVersion);

    private delegate int IsParametersDirtyDelegate();

    private delegate int GetParameterFloatDelegate([MarshalAs(UnmanagedType.LPStr)] string szParamName, ref float pValue);

    private delegate int GetParameterStringDelegate([MarshalAs(UnmanagedType.LPStr)] string szParamName, [MarshalAs(UnmanagedType.LPStr)] StringBuilder szString);

    private delegate int SetParameterFloatDelegate([MarshalAs(UnmanagedType.LPStr)] string szParamName, float Value);

    private delegate int SetParameterStringDelegate([MarshalAs(UnmanagedType.LPStr)] string szParamName, [MarshalAs(UnmanagedType.LPStr)] string szString);

    private delegate int SetParametersDelegate([MarshalAs(UnmanagedType.LPStr)] string szScript);

    private delegate int GetLevelDelegate(int nType, int nuChannel, ref float pValue);

    private delegate int GetMidiMessageDelegate(ref byte pMidiBuffer, int nbByteMax);

    private delegate int MacroButtonIsDirtyDelegate();

    private delegate int MacroButtonGetStatusDelegate(int nuLogicalButton, ref float pValue, int bitMode);

    private delegate int MacroButtonSetStatusDelegate(int nuLogicalButton, float fValue, int bitMode);

    private delegate int InputGetDeviceNumberDelegate();

    private delegate int InputGetDeviceDescDelegate(int nDevice, ref int pType, [MarshalAs(UnmanagedType.LPStr)] StringBuilder szDeviceName, [MarshalAs(UnmanagedType.LPStr)] StringBuilder szHardwareId);

    private delegate int OutputGetDeviceNumberDelegate();

    private delegate int OutputGetDeviceDescDelegate(int nDevice, ref int pType, [MarshalAs(UnmanagedType.LPStr)] StringBuilder szDeviceName, [MarshalAs(UnmanagedType.LPStr)] StringBuilder szHardwareId);

    private delegate int AudioCallbackRegisterDelegate(int mode, AudioCallback pCallback, IntPtr lpUser, [MarshalAs(UnmanagedType.LPStr)] string szClientName);

    private delegate int AudioCallbackStartDelegate();

    private delegate int AudioCallbackStopDelegate();

    private delegate int AudioCallbackUnregisterDelegate();

#endregion

#region Initialization

    /// <summary>
    /// Initialize the Voicemeeter Remote API by loading the appropriate DLL
    /// </summary>
    /// <returns>0 if successful, negative value on error</returns>
    public static int Initialize()
    {
        try
        {
            // Get Voicemeeter installation folder from registry
            string voicemeeterFolder = GetVoicemeeterFolder();
            if (string.IsNullOrEmpty(voicemeeterFolder))
            {
                return -100; // Voicemeeter not installed
            }

            // Determine the correct DLL based on architecture
            string dllPath = Path.Combine(voicemeeterFolder,
                                          Environment.Is64BitProcess ? "VoicemeeterRemote64.dll" : "VoicemeeterRemote.dll");

            if (!File.Exists(dllPath))
            {
                return -101; // DLL not found
            }

            // Load the DLL
            _dllHandle = LoadLibrary(dllPath);
            if (_dllHandle == IntPtr.Zero)
            {
                return -101; // Failed to load DLL
            }

            // Get function pointers
            if (!LoadFunctionPointers())
            {
                FreeLibrary(_dllHandle);
                _dllHandle = IntPtr.Zero;
                return -102; // Failed to get function pointers
            }

            return 0;
        }
        catch (Exception)
        {
            return -103; // General initialization error
        }
    }

    /// <summary>
    /// Clean up and unload the DLL
    /// </summary>
    public static void Cleanup()
    {
        if (_dllHandle != IntPtr.Zero)
        {
            FreeLibrary(_dllHandle);
            _dllHandle = IntPtr.Zero;
        }
    }

    private static string? GetVoicemeeterFolder()
    {
        try
        {
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
            
            // Try different registry locations for Voicemeeter
            string[] registryPaths =
            {
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VB:Voicemeeter {17359A74-1236-5467}",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\VB:Voicemeeter {17359A74-1236-5467}"
            };

            foreach (string regPath in registryPaths)
            {
                object installLocation = Registry.GetValue(regPath, "UninstallString", null);
                if (installLocation != null)
                {
                    string uninstallPath = installLocation.ToString();
                    if (!string.IsNullOrEmpty(uninstallPath))
                    {
                        return Path.GetDirectoryName(uninstallPath);
                    }
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private static bool LoadFunctionPointers()
    {
        _loginPtr = GetProcAddress(_dllHandle, "VBVMR_Login");
        _logoutPtr = GetProcAddress(_dllHandle, "VBVMR_Logout");
        _runVoicemeeterPtr = GetProcAddress(_dllHandle, "VBVMR_RunVoicemeeter");
        _getVoicemeeterTypePtr = GetProcAddress(_dllHandle, "VBVMR_GetVoicemeeterType");
        _getVoicemeeterVersionPtr = GetProcAddress(_dllHandle, "VBVMR_GetVoicemeeterVersion");
        _isParametersDirtyPtr = GetProcAddress(_dllHandle, "VBVMR_IsParametersDirty");
        _getParameterFloatPtr = GetProcAddress(_dllHandle, "VBVMR_GetParameterFloat");
        _getParameterStringPtr = GetProcAddress(_dllHandle, "VBVMR_GetParameterStringA");
        _setParameterFloatPtr = GetProcAddress(_dllHandle, "VBVMR_SetParameterFloat");
        _setParameterStringPtr = GetProcAddress(_dllHandle, "VBVMR_SetParameterStringA");
        _setParametersPtr = GetProcAddress(_dllHandle, "VBVMR_SetParameters");
        _getLevelPtr = GetProcAddress(_dllHandle, "VBVMR_GetLevel");
        _getMidiMessagePtr = GetProcAddress(_dllHandle, "VBVMR_GetMidiMessage");
        _macroButtonIsDirtyPtr = GetProcAddress(_dllHandle, "VBVMR_MacroButton_IsDirty");
        _macroButtonGetStatusPtr = GetProcAddress(_dllHandle, "VBVMR_MacroButton_GetStatus");
        _macroButtonSetStatusPtr = GetProcAddress(_dllHandle, "VBVMR_MacroButton_SetStatus");
        _inputGetDeviceNumberPtr = GetProcAddress(_dllHandle, "VBVMR_Input_GetDeviceNumber");
        _inputGetDeviceDescPtr = GetProcAddress(_dllHandle, "VBVMR_Input_GetDeviceDescA");
        _outputGetDeviceNumberPtr = GetProcAddress(_dllHandle, "VBVMR_Output_GetDeviceNumber");
        _outputGetDeviceDescPtr = GetProcAddress(_dllHandle, "VBVMR_Output_GetDeviceDescA");
        _audioCallbackRegisterPtr = GetProcAddress(_dllHandle, "VBVMR_AudioCallbackRegister");
        _audioCallbackStartPtr = GetProcAddress(_dllHandle, "VBVMR_AudioCallbackStart");
        _audioCallbackStopPtr = GetProcAddress(_dllHandle, "VBVMR_AudioCallbackStop");
        _audioCallbackUnregisterPtr = GetProcAddress(_dllHandle, "VBVMR_AudioCallbackUnregister");

        return _loginPtr != IntPtr.Zero && _logoutPtr != IntPtr.Zero &&
               _getParameterFloatPtr != IntPtr.Zero && _setParameterFloatPtr != IntPtr.Zero;
    }

#endregion

#region Core Functions

    /// <summary>
    /// Login to Voicemeeter (must be called first)
    /// </summary>
    /// <returns>0 if OK, 1 if Voicemeeter launched, negative on error</returns>
    public static int Login()
    {
        if (_loginPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<LoginDelegate>(_loginPtr);
        return func();
    }

    /// <summary>
    /// Logout from Voicemeeter (must be called at the end)
    /// </summary>
    /// <returns>0 if OK, negative on error</returns>
    public static int Logout()
    {
        if (_logoutPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<LogoutDelegate>(_logoutPtr);
        return func();
    }

    /// <summary>
    /// Launch Voicemeeter application
    /// </summary>
    /// <param name="vmType">Voicemeeter type (1=Voicemeeter, 2=Banana, 3=Potato)</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int RunVoicemeeter(int vmType)
    {
        if (_runVoicemeeterPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<RunVoicemeeterDelegate>(_runVoicemeeterPtr);
        return func(vmType);
    }

    /// <summary>
    /// Get the current Voicemeeter type
    /// </summary>
    /// <param name="vmType">Returns the Voicemeeter type</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int GetVoicemeeterType(out int vmType)
    {
        vmType = 0;
        if (_getVoicemeeterTypePtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<GetVoicemeeterTypeDelegate>(_getVoicemeeterTypePtr);
        return func(ref vmType);
    }

    /// <summary>
    /// Get Voicemeeter version
    /// </summary>
    /// <param name="version">Returns the version</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int GetVoicemeeterVersion(out int version)
    {
        version = 0;
        if (_getVoicemeeterVersionPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<GetVoicemeeterVersionDelegate>(_getVoicemeeterVersionPtr);
        return func(ref version);
    }

    /// <summary>
    /// Check if parameters have been changed
    /// </summary>
    /// <returns>1 if parameters changed, 0 if no change, negative on error</returns>
    public static int IsParametersDirty()
    {
        if (_isParametersDirtyPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<IsParametersDirtyDelegate>(_isParametersDirtyPtr);
        return func();
    }

#endregion

#region Parameter Functions

    /// <summary>
    /// Get a float parameter value
    /// </summary>
    /// <param name="paramName">Parameter name (e.g., "Strip[0].Gain")</param>
    /// <param name="value">Returns the parameter value</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int GetParameterFloat(string paramName, out float value)
    {
        value = 0.0f;
        if (_getParameterFloatPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<GetParameterFloatDelegate>(_getParameterFloatPtr);
        return func(paramName, ref value);
    }

    /// <summary>
    /// Set a float parameter value
    /// </summary>
    /// <param name="paramName">Parameter name (e.g., "Strip[0].Gain")</param>
    /// <param name="value">Parameter value to set</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int SetParameterFloat(string paramName, float value)
    {
        if (_setParameterFloatPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<SetParameterFloatDelegate>(_setParameterFloatPtr);
        return func(paramName, value);
    }

    /// <summary>
    /// Get a string parameter value
    /// </summary>
    /// <param name="paramName">Parameter name</param>
    /// <param name="value">Returns the parameter value</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int GetParameterString(string paramName, out string value)
    {
        value = string.Empty;
        if (_getParameterStringPtr == IntPtr.Zero) return -1;

        var sb = new StringBuilder(512);
        var func = Marshal.GetDelegateForFunctionPointer<GetParameterStringDelegate>(_getParameterStringPtr);
        int result = func(paramName, sb);
        if (result == 0)
        {
            value = sb.ToString();
        }

        return result;
    }

    /// <summary>
    /// Set a string parameter value
    /// </summary>
    /// <param name="paramName">Parameter name</param>
    /// <param name="value">Parameter value to set</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int SetParameterString(string paramName, string value)
    {
        if (_setParameterStringPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<SetParameterStringDelegate>(_setParameterStringPtr);
        return func(paramName, value);
    }

    /// <summary>
    /// Set multiple parameters using a script
    /// </summary>
    /// <param name="script">Script with parameter assignments</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int SetParameters(string script)
    {
        if (_setParametersPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<SetParametersDelegate>(_setParametersPtr);
        return func(script);
    }

#endregion

#region Level and MIDI Functions

    /// <summary>
    /// Get audio level
    /// </summary>
    /// <param name="type">Type (0=pre-fader, 1=post-fader, 2=post-mute)</param>
    /// <param name="channel">Channel index</param>
    /// <param name="value">Returns the level value</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int GetLevel(int type, int channel, out float value)
    {
        value = 0.0f;
        if (_getLevelPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<GetLevelDelegate>(_getLevelPtr);
        return func(type, channel, ref value);
    }

    /// <summary>
    /// Get MIDI message
    /// </summary>
    /// <param name="midiBuffer">Buffer to receive MIDI data</param>
    /// <param name="maxBytes">Maximum bytes to read</param>
    /// <returns>Number of bytes read, negative on error</returns>
    public static int GetMidiMessage(out byte midiBuffer, int maxBytes = 1)
    {
        midiBuffer = 0;
        if (_getMidiMessagePtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<GetMidiMessageDelegate>(_getMidiMessagePtr);
        return func(ref midiBuffer, maxBytes);
    }

#endregion

#region Macro Button Functions

    /// <summary>
    /// Check if macro button states have changed
    /// </summary>
    /// <returns>1 if changed, 0 if no change, negative on error</returns>
    public static int MacroButtonIsDirty()
    {
        if (_macroButtonIsDirtyPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<MacroButtonIsDirtyDelegate>(_macroButtonIsDirtyPtr);
        return func();
    }

    /// <summary>
    /// Get macro button status
    /// </summary>
    /// <param name="buttonIndex">Button index (0-based)</param>
    /// <param name="value">Returns button value</param>
    /// <param name="bitMode">A bit of a mode for status</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int MacroButtonGetStatus(int buttonIndex, out float value, int bitMode)
    {
        value = 0.0f;
        if (_macroButtonGetStatusPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<MacroButtonGetStatusDelegate>(_macroButtonGetStatusPtr);
        return func(buttonIndex, ref value, bitMode);
    }

    /// <summary>
    /// Set macro button status
    /// </summary>
    /// <param name="buttonIndex">Button index (0-based)</param>
    /// <param name="value">Button value to set</param>
    /// <param name="bitMode">A bit of a mode for status</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int MacroButtonSetStatus(int buttonIndex, float value, int bitMode)
    {
        if (_macroButtonSetStatusPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<MacroButtonSetStatusDelegate>(_macroButtonSetStatusPtr);
        return func(buttonIndex, value, bitMode);
    }

#endregion

#region Device Functions

    /// <summary>
    /// Get a number of input devices
    /// </summary>
    /// <returns>Number of devices, negative on error</returns>
    public static int InputGetDeviceNumber()
    {
        if (_inputGetDeviceNumberPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<InputGetDeviceNumberDelegate>(_inputGetDeviceNumberPtr);
        return func();
    }

    /// <summary>
    /// Get input device description
    /// </summary>
    /// <param name="deviceIndex">Device index</param>
    /// <param name="deviceType">Returns device type</param>
    /// <param name="deviceName">Returns device name</param>
    /// <param name="hardwareId">Returns hardware ID</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int InputGetDeviceDesc(int deviceIndex, out int deviceType, out string deviceName, out string hardwareId)
    {
        deviceType = 0;
        deviceName = string.Empty;
        hardwareId = string.Empty;

        if (_inputGetDeviceDescPtr == IntPtr.Zero) return -1;

        var nameBuilder = new StringBuilder(256);
        var idBuilder = new StringBuilder(256);
        var func = Marshal.GetDelegateForFunctionPointer<InputGetDeviceDescDelegate>(_inputGetDeviceDescPtr);

        int result = func(deviceIndex, ref deviceType, nameBuilder, idBuilder);
        if (result == 0)
        {
            deviceName = nameBuilder.ToString();
            hardwareId = idBuilder.ToString();
        }

        return result;
    }

    /// <summary>
    /// Get a number of output devices
    /// </summary>
    /// <returns>Number of devices, negative on error</returns>
    public static int OutputGetDeviceNumber()
    {
        if (_outputGetDeviceNumberPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<OutputGetDeviceNumberDelegate>(_outputGetDeviceNumberPtr);
        return func();
    }

    /// <summary>
    /// Get output device description
    /// </summary>
    /// <param name="deviceIndex">Device index</param>
    /// <param name="deviceType">Returns device type</param>
    /// <param name="deviceName">Returns device name</param>
    /// <param name="hardwareId">Returns hardware ID</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int OutputGetDeviceDesc(int deviceIndex, out int deviceType, out string deviceName, out string hardwareId)
    {
        deviceType = 0;
        deviceName = string.Empty;
        hardwareId = string.Empty;

        if (_outputGetDeviceDescPtr == IntPtr.Zero) return -1;

        var nameBuilder = new StringBuilder(256);
        var idBuilder = new StringBuilder(256);
        var func = Marshal.GetDelegateForFunctionPointer<OutputGetDeviceDescDelegate>(_outputGetDeviceDescPtr);

        int result = func(deviceIndex, ref deviceType, nameBuilder, idBuilder);
        if (result == 0)
        {
            deviceName = nameBuilder.ToString();
            hardwareId = idBuilder.ToString();
        }

        return result;
    }

#endregion

#region Audio Callback Functions

    /// <summary>
    /// Register audio callback
    /// </summary>
    /// <param name="mode">Callback mode (0=Input Insert, 1=Output Insert, 2=Main)</param>
    /// <param name="callback">Callback function</param>
    /// <param name="userData">User data pointer</param>
    /// <param name="clientName">Client name</param>
    /// <returns>0 if OK, negative on error</returns>
    public static int AudioCallbackRegister(int mode, AudioCallback callback, IntPtr userData, string clientName)
    {
        if (_audioCallbackRegisterPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<AudioCallbackRegisterDelegate>(_audioCallbackRegisterPtr);
        return func(mode, callback, userData, clientName);
    }

    /// <summary>
    /// Start audio callback
    /// </summary>
    /// <returns>0 if OK, negative on error</returns>
    public static int AudioCallbackStart()
    {
        if (_audioCallbackStartPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<AudioCallbackStartDelegate>(_audioCallbackStartPtr);
        return func();
    }

    /// <summary>
    /// Stop audio callback
    /// </summary>
    /// <returns>0 if OK, negative on error</returns>
    public static int AudioCallbackStop()
    {
        if (_audioCallbackStopPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<AudioCallbackStopDelegate>(_audioCallbackStopPtr);
        return func();
    }

    /// <summary>
    /// Unregister audio callback
    /// </summary>
    /// <returns>0 if OK, negative on error</returns>
    public static int AudioCallbackUnregister()
    {
        if (_audioCallbackUnregisterPtr == IntPtr.Zero) return -1;
        var func = Marshal.GetDelegateForFunctionPointer<AudioCallbackUnregisterDelegate>(_audioCallbackUnregisterPtr);
        return func();
    }

#endregion
}