namespace VoicemeeterAPI;

/// <summary>
/// Strip control helper class
/// </summary>
public class Strip(VoicemeeterClient client, int index)
{
    public float Gain
    {
        get => client.GetStripGain(index);
        set => client.SetStripGain(index, value);
    }

    public bool Mute
    {
        get => client.GetStripMute(index);
        set => client.SetStripMute(index, value);
    }

    public bool A1
    {
        get => client.GetStripBusAssignment(index, "A1");
        set => client.SetStripBusAssignment(index, "A1", value);
    }

    public bool A2
    {
        get => client.GetStripBusAssignment(index, "A2");
        set => client.SetStripBusAssignment(index, "A2", value);
    }

    public bool A3
    {
        get => client.GetStripBusAssignment(index, "A3");
        set => client.SetStripBusAssignment(index, "A3", value);
    }

    public bool B1
    {
        get => client.GetStripBusAssignment(index, "B1");
        set => client.SetStripBusAssignment(index, "B1", value);
    }

    public bool B2
    {
        get => client.GetStripBusAssignment(index, "B2");
        set => client.SetStripBusAssignment(index, "B2", value);
    }

    public void SetDevice(string deviceType, string deviceName)
    {
        client.SetStripDevice(index, deviceType, deviceName);
    }
}