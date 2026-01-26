using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XpBatteryEmulator
{
    /// <summary>
    /// Interface for X-Plane dataref communication
    /// </summary>
    public interface IXPlaneDatarefClient
    {
        float? RequestDataref(string datarefPath, int index = 0);
        void SetDataref(string datarefPath, float value, int index = 0);
        void SendCommand(string command);
        bool TestConnection();
    }

    /// <summary>
    /// Client for communicating with X-Plane through UDP datarefs
    /// </summary>
    public class XPlaneDatarefClient : IXPlaneDatarefClient, IDisposable
    {
        private UdpClient _udpClient;
        private readonly IPAddress _xplaneAddress;
        private readonly int _xplanePort;
        private const int TIMEOUT_MS = 5000;
        private readonly Dictionary<int, string> _subscribedDatarefs = new();
        private readonly Dictionary<string, float> _datarefValues = new();

        // X-Plane dataref paths
        public const string BATTERY_ON = "sim/cockpit2/electrical/battery_on";
        public const string BATTERY_AMPS_OUT = "sim/cockpit2/electrical/battery_amps_out";
        public const string BATTERY_VOLTS = "sim/cockpit2/electrical/battery_volts";
        public const string BATTERY_AMP_HOUR_TOTAL = "sim/cockpit2/electrical/battery_amp_hour_total";

        public XPlaneDatarefClient(string hostname = "localhost", int port = 49000)
        {
            _xplaneAddress = IPAddress.Parse(hostname == "localhost" ? "127.0.0.1" : hostname);
            _xplanePort = port;
            _udpClient = new UdpClient(49001); // Bind to local port for receiving
            _udpClient.Client.ReceiveTimeout = 100; // Short timeout for non-blocking receive
            _udpClient.Client.SendTimeout = TIMEOUT_MS;
        }

        /// <summary>
        /// Send a command to X-Plane
        /// </summary>
        public void SendCommand(string command)
        {
            try
            {
                byte[] data = Encoding.ASCII.GetBytes(command);
                _udpClient.Send(data, data.Length, new IPEndPoint(_xplaneAddress, _xplanePort));
            }
            catch (SocketException ex)
            {
                throw new IOException($"Failed to send command to X-Plane at {_xplaneAddress}:{_xplanePort}", ex);
            }
        }

        /// <summary>
        /// Subscribe to a dataref for periodic updates from X-Plane
        /// </summary>
        private void SubscribeToDataref(string datarefPath, int index)
        {
            if (_subscribedDatarefs.ContainsKey(index))
                return;

            // RREF message format:
            // 5 bytes: "RREF\0"
            // 4 bytes: frequency (int, times per second)
            // 4 bytes: index (int)
            // 400 bytes: dataref path (null-terminated, padded)
            byte[] message = new byte[413];
            
            // Header
            byte[] header = Encoding.ASCII.GetBytes("RREF\0");
            Array.Copy(header, 0, message, 0, 5);
            
            // Frequency (1 time per second = 1 Hz)
            byte[] frequency = BitConverter.GetBytes(1);
            Array.Copy(frequency, 0, message, 5, 4);
            
            // Index
            byte[] indexBytes = BitConverter.GetBytes(index);
            Array.Copy(indexBytes, 0, message, 9, 4);
            
            // Dataref path (null-terminated, rest padded with zeros)
            byte[] pathBytes = Encoding.ASCII.GetBytes(datarefPath);
            Array.Copy(pathBytes, 0, message, 13, Math.Min(pathBytes.Length, 400));
            
            _udpClient.Send(message, message.Length, new IPEndPoint(_xplaneAddress, _xplanePort));
            _subscribedDatarefs[index] = datarefPath;
        }

        /// <summary>
        /// Request dataref value from X-Plane
        /// </summary>
        public float? RequestDataref(string datarefPath, int index = 0)
        {
            try
            {
                // Subscribe to the dataref if not already subscribed
                if (!_subscribedDatarefs.ContainsKey(index))
                {
                    SubscribeToDataref(datarefPath, index);
                }

                // Try to receive updates
                TryReceiveDatarefUpdates();
                
                // Return cached value if available
                if (_datarefValues.TryGetValue(datarefPath, out float value))
                {
                    return value;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error requesting dataref {datarefPath}: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Try to receive dataref updates from X-Plane (non-blocking)
        /// </summary>
        private void TryReceiveDatarefUpdates()
        {
            try
            {
                while (_udpClient.Available > 0)
                {
                    var remoteEP = new IPEndPoint(IPAddress.Any, 0);
                    byte[] receiveData = _udpClient.Receive(ref remoteEP);
                    
                    if (receiveData.Length >= 5)
                    {
                        string header = Encoding.ASCII.GetString(receiveData, 0, 4);
                        
                        // RREF response format:
                        // 5 bytes: "RREF," or "RREFO"
                        // Then repeating blocks of 8 bytes:
                        //   4 bytes: index (int)
                        //   4 bytes: value (float)
                        if (header == "RREF")
                        {
                            int offset = 5;
                            while (offset + 8 <= receiveData.Length)
                            {
                                int idx = BitConverter.ToInt32(receiveData, offset);
                                float val = BitConverter.ToSingle(receiveData, offset + 4);
                                
                                if (_subscribedDatarefs.TryGetValue(idx, out string? datarefPath))
                                {
                                    _datarefValues[datarefPath] = val;
                                }
                                
                                offset += 8;
                            }
                        }
                    }
                }
            }
            catch (SocketException)
            {
                // Timeout or no data - this is expected
            }
        }

        /// <summary>
        /// Set dataref value in X-Plane using DREF command
        /// </summary>
        public void SetDataref(string datarefPath, float value, int index = 0)
        {
            try
            {
                // DREF message format:
                // 5 bytes: "DREF\0"
                // 4 bytes: value (float)
                // 500 bytes: dataref path (null-terminated, padded)
                byte[] message = new byte[509];
                
                // Header
                byte[] header = Encoding.ASCII.GetBytes("DREF\0");
                Array.Copy(header, 0, message, 0, 5);
                
                // Value
                byte[] valueBytes = BitConverter.GetBytes(value);
                Array.Copy(valueBytes, 0, message, 5, 4);
                
                // Dataref path (null-terminated, rest padded with zeros)
                byte[] pathBytes = Encoding.ASCII.GetBytes(datarefPath);
                Array.Copy(pathBytes, 0, message, 9, Math.Min(pathBytes.Length, 500));
                
                _udpClient.Send(message, message.Length, new IPEndPoint(_xplaneAddress, _xplanePort));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error setting dataref {datarefPath}: {ex.Message}");
            }
        }

        /// <summary>
        /// Test connection to X-Plane
        /// </summary>
        public bool TestConnection()
        {
            try
            {
                // Try to subscribe to a common dataref
                SubscribeToDataref("sim/version/xplane_internal_version", 999);
                System.Threading.Thread.Sleep(100);
                TryReceiveDatarefUpdates();
                return _datarefValues.Count > 0;
            }
            catch
            {
                return false;
            }
        }

        public void Dispose()
        {
            // Unsubscribe from all datarefs
            foreach (var kvp in _subscribedDatarefs)
            {
                byte[] message = new byte[413];
                byte[] header = Encoding.ASCII.GetBytes("RREF\0");
                Array.Copy(header, 0, message, 0, 5);
                
                // Frequency = 0 to unsubscribe
                byte[] frequency = BitConverter.GetBytes(0);
                Array.Copy(frequency, 0, message, 5, 4);
                
                byte[] indexBytes = BitConverter.GetBytes(kvp.Key);
                Array.Copy(indexBytes, 0, message, 9, 4);
                
                try
                {
                    _udpClient.Send(message, message.Length, new IPEndPoint(_xplaneAddress, _xplanePort));
                }
                catch { }
            }
            
            _udpClient?.Dispose();
        }
    }

    /// <summary>
    /// Discovers and manages battery configurations from X-Plane
    /// </summary>
    public class BatteryConfigurationDiscovery
    {
        private readonly IXPlaneDatarefClient _datarefClient;

        public BatteryConfigurationDiscovery(IXPlaneDatarefClient datarefClient)
        {
            _datarefClient = datarefClient ?? throw new ArgumentNullException(nameof(datarefClient));
        }

        /// <summary>
        /// Discover all batteries in the aircraft by probing datarefs
        /// </summary>
        public List<BatteryInfo> DiscoverBatteries(int maxBatteries = 8)
        {
            var batteries = new List<BatteryInfo>();

            // First, request all battery datarefs to trigger subscriptions
            for (int i = 0; i < maxBatteries; i++)
            {
                _datarefClient.RequestDataref($"{XPlaneDatarefClient.BATTERY_VOLTS}[{i}]", i);
            }

            // Wait for X-Plane to send initial values
            System.Threading.Thread.Sleep(500);

            // Now check which batteries have valid data
            for (int i = 0; i < maxBatteries; i++)
            {
                // Try to read battery voltage - if it exists and is positive, battery is present
                var voltage = _datarefClient.RequestDataref($"{XPlaneDatarefClient.BATTERY_VOLTS}[{i}]", i);
                
                if (voltage.HasValue && voltage.Value > 0.1f) // Check for meaningful voltage
                {
                    batteries.Add(new BatteryInfo
                    {
                        Index = i,
                        Name = $"Battery {i + 1}",
                        IsPresent = true
                    });
                }
            }

            // If no batteries found with array syntax, try without indices (single battery aircraft)
            if (batteries.Count == 0)
            {
                var voltage = _datarefClient.RequestDataref(XPlaneDatarefClient.BATTERY_VOLTS, 0);
                System.Threading.Thread.Sleep(200);
                voltage = _datarefClient.RequestDataref(XPlaneDatarefClient.BATTERY_VOLTS, 0);
                
                if (voltage.HasValue && voltage.Value > 0.1f)
                {
                    batteries.Add(new BatteryInfo
                    {
                        Index = 0,
                        Name = "Main Battery",
                        IsPresent = true
                    });
                }
            }

            return batteries;
        }
    }

    /// <summary>
    /// Information about a discovered battery
    /// </summary>
    public class BatteryInfo
    {
        public int Index { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsPresent { get; set; }
    }

    /// <summary>
    /// Manages synchronization between simulated batteries and X-Plane datarefs
    /// </summary>
    public class XPlaneBatterySynchronizer
    {
        private readonly IXPlaneDatarefClient _datarefClient;
        private readonly Dictionary<int, BatterySimulator> _simulators;
        private DateTime _lastSyncTime;

        public XPlaneBatterySynchronizer(IXPlaneDatarefClient datarefClient)
        {
            _datarefClient = datarefClient ?? throw new ArgumentNullException(nameof(datarefClient));
            _simulators = new Dictionary<int, BatterySimulator>();
            _lastSyncTime = DateTime.UtcNow;
        }

        /// <summary>
        /// Initialize simulators for discovered batteries
        /// </summary>
        public void InitializeSimulators(List<BatteryInfo> batteries)
        {
            _simulators.Clear();

            foreach (var battery in batteries.Where(b => b.IsPresent))
            {
                var config = new BatteryConfiguration();
                var simulator = new BatterySimulator(config);
                _simulators[battery.Index] = simulator;
            }
        }

        /// <summary>
        /// Update simulators based on X-Plane current data and push results back
        /// </summary>
        public void SyncBatteries()
        {
            DateTime now = DateTime.UtcNow;
            float deltaTimeSeconds = (float)(now - _lastSyncTime).TotalSeconds;
            // Ensure we always advance by a minimal timestep so the first call runs
            if (deltaTimeSeconds < 0.001f)
            {
                deltaTimeSeconds = 0.001f;
            }
            _lastSyncTime = now;

            foreach (var kvp in _simulators)
            {
                int batteryIndex = kvp.Key;
                var simulator = kvp.Value;

                // Read current from X-Plane
                float currentAmps = ReadBatteryCurrentFromXPlane(batteryIndex);

                // Update simulation
                simulator.UpdateBatteryState(currentAmps);

                // Write results back to X-Plane
                WriteBatteryStateToXPlane(batteryIndex, simulator.CurrentState);
            }
        }

        private float ReadBatteryCurrentFromXPlane(int batteryIndex)
        {
            try
            {
                // Try with array index first
                var current = _datarefClient.RequestDataref($"{XPlaneDatarefClient.BATTERY_AMPS_OUT}[{batteryIndex}]", batteryIndex);
                
                // If null, try without array index (single battery)
                if (!current.HasValue && batteryIndex == 0)
                {
                    current = _datarefClient.RequestDataref(XPlaneDatarefClient.BATTERY_AMPS_OUT, batteryIndex);
                }
                
                return current ?? 0;
            }
            catch
            {
                return 0;
            }
        }

        private void WriteBatteryStateToXPlane(int batteryIndex, BatteryState state)
        {
            try
            {
                // Try with array index first
                _datarefClient.SetDataref($"{XPlaneDatarefClient.BATTERY_VOLTS}[{batteryIndex}]", state.VoltageVolts, batteryIndex);
            }
            catch
            {
                // Silently fail if X-Plane is not responding
            }
        }

        public Dictionary<int, BatterySimulator> GetSimulators() => _simulators;
    }
}
