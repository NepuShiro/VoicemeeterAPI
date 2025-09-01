using VoicemeeterAPI;

namespace ExampleProgram;

public class Program
{
    public static void Main(string[] args)
    {
        using var vm = new VoicemeeterClient();
        
        if (vm.Initialize())
        {
            // Get Voicemeeter type
            var type = vm.GetVoicemeeterType();
            Console.WriteLine($"Voicemeeter Type: {type}");
            
            // Set strip 0 gain to -10 dB
            vm.SetStripGain(0, -10.0f);
            
            // Mute strip 1
            vm.SetStripMute(1, true);
            
            // Assign strip 0 to bus A1
            vm.SetStripBusAssignment(0, "A1", true);
            
            // Get input devices
            var inputDevices = vm.GetInputDevices();
            foreach (var device in inputDevices)
            {
                Console.WriteLine($"Input Device: {device}");
            }
            
            // Monitor parameters (call in a timer or thread)
            while (true)
            {
                if (vm.IsParametersDirty())
                {
                    // Parameters changed, update UI
                    float gain = vm.GetStripGain(0);
                    Console.WriteLine($"Strip 0 gain: {gain:F1} dB");
                }
                Thread.Sleep(50);
            }
        }

        Console.WriteLine("Failed to initialize Voicemeeter API");
    }
}