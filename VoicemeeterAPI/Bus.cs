namespace VoicemeeterAPI;

/// <summary>
/// Bus control helper class
/// </summary>
public class Bus(VoicemeeterClient client, int index)
{
    public float Gain
    {
        get => client.GetBusGain(index);
        set => client.SetBusGain(index, value);
    }

    public bool Mute
    {
        get => client.GetBusMute(index);
        set => client.SetBusMute(index, value);
    }

    public void SetDevice(string deviceType, string deviceName)
    {
        client.SetBusDevice(index, deviceType, deviceName);
    }
}