using XpBatteryEmulator;
using System.Diagnostics;

namespace XpBatteryEmulatorCli
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("XpBatteryEmulator CLI - X-Plane Integration");
            Console.WriteLine("==========================================\n");

            // Parse command line arguments
            string xplaneHost = "localhost";
            int xplanePort = 49000;
            bool demoMode = args.Contains("--demo");

            if (args.Length > 0 && !args[0].StartsWith("--"))
            {
                xplaneHost = args[0];
            }
            if (args.Length > 1 && int.TryParse(args[1], out int port))
            {
                xplanePort = port;
            }

            Console.WriteLine($"X-Plane Host: {xplaneHost}");
            Console.WriteLine($"X-Plane Port: {xplanePort}");
            Console.WriteLine($"Mode: {(demoMode ? "Demo" : "Live")}\n");

            using (var datarefClient = new XPlaneDatarefClient(xplaneHost, xplanePort))
            {
                if (demoMode)
                {
                    RunDemoMode();
                }
                else
                {
                    await RunLiveMode(datarefClient);
                }
            }
        }

        static void RunDemoMode()
        {
            Console.WriteLine("Running in DEMO MODE (no X-Plane connection required)\n");

            // Create battery simulator with custom configuration
            var config = new BatteryConfiguration
            {
                NominalVoltageVolts = 28.0f,
                NominalCapacityAmpsHours = 17.5f,
                AmbientTemperatureCelsius = 15.0f
            };

            var simulator = new BatterySimulator(config);

            Console.WriteLine("Initial Battery State:");
            PrintBatteryState(simulator.CurrentState);

            // Simulate discharge cycle
            Console.WriteLine("\n\nSimulating 60 seconds of high current draw (100A)...\n");
            for (int i = 0; i < 60; i++)
            {
                simulator.UpdateBatteryState(100); // 100A current draw
                System.Threading.Thread.Sleep(100); // 100ms per iteration
                
                if (i % 10 == 0)
                {
                    Console.WriteLine($"Time: {i}s");
                    PrintBatteryState(simulator.CurrentState);
                    Console.WriteLine();
                }
            }

            // Simulate charging cycle
            Console.WriteLine("\nSimulating charging cycle (50 seconds)...\n");
            for (int i = 0; i < 50; i++)
            {
                simulator.UpdateBatteryState(-100); // Negative current for charging
                System.Threading.Thread.Sleep(100);

                if (i % 10 == 0)
                {
                    Console.WriteLine($"Time: {i}s");
                    PrintBatteryState(simulator.CurrentState);
                    Console.WriteLine();
                }
            }

            Console.WriteLine("\nDemo Simulation Complete!");
        }

        static async Task RunLiveMode(XPlaneDatarefClient datarefClient)
        {
            Console.WriteLine("Testing connection to X-Plane...");
            
            if (!datarefClient.TestConnection())
            {
                Console.WriteLine("WARNING: Could not connect to X-Plane.");
                Console.WriteLine("Make sure X-Plane is running and the network plugin is enabled.");
                Console.WriteLine("Default: X-Plane on localhost:49000\n");
                Console.WriteLine("Continuing in offline mode...\n");
            }
            else
            {
                Console.WriteLine("✓ Connected to X-Plane!\n");
            }

            // Discover batteries
            Console.WriteLine("Discovering batteries in aircraft...");
            var discovery = new BatteryConfigurationDiscovery(datarefClient);
            
            // Try to read a test dataref first to verify connection
            Console.WriteLine("Testing dataref communication...");
            var testVoltage = datarefClient.RequestDataref("sim/cockpit2/electrical/battery_volts[0]", 0);
            System.Threading.Thread.Sleep(500);
            testVoltage = datarefClient.RequestDataref("sim/cockpit2/electrical/battery_volts[0]", 0);
            Console.WriteLine($"Test voltage read: {(testVoltage.HasValue ? $"{testVoltage.Value}V" : "No response")}");
            
            var batteries = discovery.DiscoverBatteries();

            if (batteries.Count == 0)
            {
                Console.WriteLine("No batteries found. X-Plane may not be running or connected.");
                Console.WriteLine("\nTroubleshooting tips:");
                Console.WriteLine("1. Ensure X-Plane is running and an aircraft is loaded");
                Console.WriteLine("2. Check that Settings > Network > 'Enable network connections' is checked");
                Console.WriteLine("3. Verify UDP port 49000 is not blocked by firewall");
                Console.WriteLine("4. Make sure the aircraft has electrical systems");
                Console.WriteLine("\nTry running with --demo flag for demonstration mode.");
                return;
            }

            Console.WriteLine($"Found {batteries.Count} battery/batteries:\n");
            foreach (var battery in batteries)
            {
                Console.WriteLine($"  - {battery.Name} (Index: {battery.Index})");
            }
            Console.WriteLine();

            // Initialize synchronizer
            var synchronizer = new XPlaneBatterySynchronizer(datarefClient);
            synchronizer.InitializeSimulators(batteries);

            // Main update loop
            Console.WriteLine("Starting battery emulation loop...");
            Console.WriteLine("Press Ctrl+C to stop.\n");

            var stopwatch = Stopwatch.StartNew();
            var updateInterval = TimeSpan.FromMilliseconds(100); // 100ms update rate
            int frameCount = 0;

            try
            {
                while (true)
                {
                    // Sync at ~10Hz
                    if (stopwatch.Elapsed >= updateInterval)
                    {
                        synchronizer.SyncBatteries();
                        frameCount++;

                        // Print status every second
                        if (frameCount % 10 == 0)
                        {
                            Console.Clear();
                            Console.WriteLine($"XpBatteryEmulator - Running ({stopwatch.Elapsed:hh\\:mm\\:ss})");
                            Console.WriteLine("==========================================\n");

                            var simulators = synchronizer.GetSimulators();
                            foreach (var kvp in simulators)
                            {
                                Console.WriteLine($"Battery {kvp.Key + 1}:");
                                PrintBatteryState(kvp.Value.CurrentState);
                                Console.WriteLine();
                            }

                            stopwatch.Restart();
                        }
                    }

                    await Task.Delay(10);
                }
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("\n\nShutting down...");
            }
        }

        static void PrintBatteryState(BatteryState state)
        {
            string status = "";
            if (state.IsOverheating)
                status = "⚠ OVERHEATING";
            else if (state.IsFrozen)
                status = "❄ FROZEN";
            else
                status = "✓ OK";

            Console.WriteLine($"  Temperature: {state.TemperatureCelsius:F2}°C [{status}]");
            Console.WriteLine($"  Voltage:     {state.VoltageVolts:F2}V");
            Console.WriteLine($"  Current:     {state.CurrentAmps:F2}A");
            Console.WriteLine($"  Capacity:    {state.CapacityPercentage:F1}% ({state.ChargeAmpsHours:F2} Ah)");
        }
    }
}
