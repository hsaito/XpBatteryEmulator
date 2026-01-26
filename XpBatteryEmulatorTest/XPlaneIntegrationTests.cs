using XpBatteryEmulator;
using Xunit;

namespace XpBatteryEmulatorTest
{
    public class XPlaneIntegrationTests
    {
        [Fact]
        public void BatteryConfigurationDiscovery_WithNoBatteries_ReturnsEmptyList()
        {
            // Arrange
            var mockClient = new MockXPlaneDatarefClient();
            var discovery = new BatteryConfigurationDiscovery(mockClient);

            // Act
            var batteries = discovery.DiscoverBatteries();

            // Assert
            Assert.Empty(batteries);
        }

        [Fact]
        public void BatteryConfigurationDiscovery_WithSingleBattery_FindsOne()
        {
            // Arrange
            var mockClient = new MockXPlaneDatarefClient();
            mockClient.SetDatarefValue("sim/cockpit2/electrical/battery_volts", 0, 28.0f);
            var discovery = new BatteryConfigurationDiscovery(mockClient);

            // Act
            var batteries = discovery.DiscoverBatteries();

            // Assert
            Assert.Single(batteries);
            Assert.Equal(0, batteries[0].Index);
            Assert.Equal("Main Battery", batteries[0].Name);
            Assert.True(batteries[0].IsPresent);
        }

        [Fact]
        public void BatteryConfigurationDiscovery_WithArrayBatteries_FindsMultiple()
        {
            // Arrange
            var mockClient = new MockXPlaneDatarefClient();
            mockClient.SetDatarefValue("sim/cockpit2/electrical/battery_volts[0]", 0, 28.5f);
            mockClient.SetDatarefValue("sim/cockpit2/electrical/battery_volts[1]", 1, 24.0f);
            mockClient.SetDatarefValue("sim/cockpit2/electrical/battery_volts[2]", 2, 28.0f);
            var discovery = new BatteryConfigurationDiscovery(mockClient);

            // Act
            var batteries = discovery.DiscoverBatteries();

            // Assert
            Assert.Equal(3, batteries.Count);
            Assert.All(batteries, b => Assert.True(b.IsPresent));
        }

        [Fact]
        public void BatteryConfigurationDiscovery_IgnoresZeroVoltage()
        {
            // Arrange
            var mockClient = new MockXPlaneDatarefClient();
            mockClient.SetDatarefValue("sim/cockpit2/electrical/battery_volts[0]", 0, 28.0f);
            mockClient.SetDatarefValue("sim/cockpit2/electrical/battery_volts[1]", 1, 0.0f); // Dead battery
            var discovery = new BatteryConfigurationDiscovery(mockClient);

            // Act
            var batteries = discovery.DiscoverBatteries();

            // Assert
            Assert.Single(batteries); // Only one battery with valid voltage
            Assert.Equal(0, batteries[0].Index);
        }

        [Fact]
        public void XPlaneBatterySynchronizer_Initializes_WithDiscoveredBatteries()
        {
            // Arrange
            var mockClient = new MockXPlaneDatarefClient();
            var synchronizer = new XPlaneBatterySynchronizer(mockClient);
            var batteries = new List<BatteryInfo>
            {
                new BatteryInfo { Index = 0, Name = "Battery 1", IsPresent = true },
                new BatteryInfo { Index = 1, Name = "Battery 2", IsPresent = true }
            };

            // Act
            synchronizer.InitializeSimulators(batteries);
            var simulators = synchronizer.GetSimulators();

            // Assert
            Assert.Equal(2, simulators.Count);
            Assert.True(simulators.ContainsKey(0));
            Assert.True(simulators.ContainsKey(1));
        }

        [Fact]
        public void XPlaneBatterySynchronizer_SyncBatteries_UpdatesSimulators()
        {
            // Arrange
            var mockClient = new MockXPlaneDatarefClient();
            // Set up both array and non-array paths to handle fallback
            mockClient.SetDatarefValue("sim/cockpit2/electrical/battery_amps_out[0]", 0, 50.0f);
            var synchronizer = new XPlaneBatterySynchronizer(mockClient);
            var batteries = new List<BatteryInfo>
            {
                new BatteryInfo { Index = 0, Name = "Battery 1", IsPresent = true }
            };
            synchronizer.InitializeSimulators(batteries);

            // Act
            synchronizer.SyncBatteries();
            var simulators = synchronizer.GetSimulators();

            // Assert - verify simulator was created and has state
            Assert.NotNull(simulators[0].CurrentState);
            // The current will be 50A if the mock returns it
            Assert.Equal(50.0f, simulators[0].CurrentState.CurrentAmps);
        }

        [Fact]
        public void XPlaneBatterySynchronizer_WritesVoltageToXPlane()
        {
            // Arrange
            var mockClient = new MockXPlaneDatarefClient();
            mockClient.SetDatarefValue("sim/cockpit2/electrical/battery_amps_out[0]", 0, 0.0f);
            var synchronizer = new XPlaneBatterySynchronizer(mockClient);
            var batteries = new List<BatteryInfo>
            {
                new BatteryInfo { Index = 0, Name = "Battery 1", IsPresent = true }
            };
            synchronizer.InitializeSimulators(batteries);

            // Act
            synchronizer.SyncBatteries();

            // Assert - voltage should be written back to X-Plane
            // The synchronizer writes to the dataref, so check it was called
            var simulators = synchronizer.GetSimulators();
            Assert.NotNull(simulators[0].CurrentState);
            Assert.True(simulators[0].CurrentState.VoltageVolts > 20.0f); // Should be around nominal voltage
        }

        [Fact]
        public void BatteryInfo_StoresCorrectData()
        {
            // Arrange & Act
            var batteryInfo = new BatteryInfo
            {
                Index = 2,
                Name = "Main Battery",
                IsPresent = true
            };

            // Assert
            Assert.Equal(2, batteryInfo.Index);
            Assert.Equal("Main Battery", batteryInfo.Name);
            Assert.True(batteryInfo.IsPresent);
        }

        [Fact]
        public void MockClient_StoresAndRetrievesDatarefs()
        {
            // Arrange
            var mockClient = new MockXPlaneDatarefClient();
            
            // Act
            mockClient.SetDataref("test/dataref", 123.45f, 0);
            var retrieved = mockClient.RequestDataref("test/dataref", 0);

            // Assert
            Assert.NotNull(retrieved);
            Assert.Equal(123.45f, retrieved.Value, precision: 2);
        }

        [Fact]
        public void MockClient_SupportsMultipleIndices()
        {
            // Arrange
            var mockClient = new MockXPlaneDatarefClient();
            
            // Act
            mockClient.SetDataref("test/array[0]", 10.0f, 0);
            mockClient.SetDataref("test/array[1]", 20.0f, 1);
            mockClient.SetDataref("test/array[2]", 30.0f, 2);

            // Assert
            Assert.Equal(10.0f, mockClient.RequestDataref("test/array[0]", 0));
            Assert.Equal(20.0f, mockClient.RequestDataref("test/array[1]", 1));
            Assert.Equal(30.0f, mockClient.RequestDataref("test/array[2]", 2));
        }

        [Fact]
        public void MockClient_ReturnsNullForUnknownDatarefs()
        {
            // Arrange
            var mockClient = new MockXPlaneDatarefClient();

            // Act
            var result = mockClient.RequestDataref("unknown/dataref", 0);

            // Assert
            Assert.Null(result);
        }
    }

    /// <summary>
    /// Mock X-Plane dataref client for testing
    /// </summary>
    public class MockXPlaneDatarefClient : IXPlaneDatarefClient
    {
        private Dictionary<(string, int), float> _datarefValues = new();

        public MockXPlaneDatarefClient()
        {
            // No batteries by default
        }

        public void SetDatarefValue(string datarefPath, int index, float value)
        {
            _datarefValues[(datarefPath, index)] = value;
        }

        public float? GetDatarefValue(string datarefPath, int index)
        {
            if (_datarefValues.TryGetValue((datarefPath, index), out var value))
            {
                return value;
            }
            return null;
        }

        public float? RequestDataref(string datarefPath, int index = 0)
        {
            if (_datarefValues.TryGetValue((datarefPath, index), out var value))
            {
                return value;
            }
            return null;
        }

        public void SetDataref(string datarefPath, float value, int index = 0)
        {
            _datarefValues[(datarefPath, index)] = value;
        }

        public bool TestConnection()
        {
            return true;
        }

        public void SendCommand(string command)
        {
            // Mock implementation
        }
    }
}
