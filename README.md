# XpBatteryEmulator

[![.NET CI](https://github.com/YOUR_USERNAME/XpBatteryEmulator/actions/workflows/ci.yml/badge.svg)](https://github.com/YOUR_USERNAME/XpBatteryEmulator/actions/workflows/ci.yml)
[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET Version](https://img.shields.io/badge/.NET-10.0-purple.svg)](https://dotnet.microsoft.com/download)

A sophisticated battery emulation system for X-Plane that simulates realistic battery behavior including thermal effects, voltage degradation, capacity reduction, and overheating/freezing conditions.

## Overview

XpBatteryEmulator is a .NET 10 application that connects to X-Plane through UDP datarefs and provides advanced battery physics simulation. It discovers all batteries in the aircraft configuration and applies real-time environmental effects based on:

- **Thermal dynamics** - Heat generation from current draw and dissipation to ambient
- **Electrical characteristics** - Voltage drop from internal resistance and load
- **Capacity degradation** - Temperature-dependent capacity reduction
- **Environmental conditions** - Cold weather voltage drops and overheating scenarios

## Features

✈️ **X-Plane Integration**
- Automatic discovery of all batteries in the aircraft
- Real-time dataref communication via UDP
- Bi-directional synchronization (reads current, writes voltage)

🔋 **Advanced Battery Physics**
- Thermal modeling with realistic heat generation and dissipation
- Voltage calculation based on temperature, charge state, and current draw
- Temperature-dependent capacity factors (30-100% depending on conditions)
- Overheating and freezing condition detection

🧪 **Comprehensive Testing**
- 14+ unit tests covering thermal, electrical, and synchronization logic
- Mock X-Plane client for offline testing
- Battery simulator test coverage

📊 **Multiple Operation Modes**
- **Live Mode** - Connect to running X-Plane instance
- **Demo Mode** - Offline simulation for testing and demonstration

## Project Structure

```
XpBatteryEmulator/
├── XpBatteryEmulator/              # Core library
│   ├── BatterySimulator.cs         # Main battery physics engine
│   ├── XPlaneIntegration.cs        # X-Plane dataref communication
│   └── Class1.cs                   # Placeholder for future classes
├── XpBatteryEmulatorCli/           # Command-line interface
│   └── Program.cs                  # CLI entry point with live/demo modes
├── XpBatteryEmulatorTest/          # Unit tests
│   ├── BatterySimulatorTests.cs    # Battery physics tests
│   └── XPlaneIntegrationTests.cs   # X-Plane integration tests
├── XpBatteryEmulator.sln           # Solution file
└── README.md                       # This file
```

## Requirements

- **.NET 10** - Latest .NET framework
- **X-Plane 11 or later** - For live mode operation
- **X-Plane Plugin** - Network communication plugin for dataref access (optional, for live mode)

## Building

### Prerequisites

Ensure you have .NET 10 SDK installed:

```bash
dotnet --version
```

### Build Solution

```bash
cd XpBatteryEmulator
dotnet build
```

### Build Release Version

```bash
dotnet build -c Release
```

## Running

### Demo Mode

Run without X-Plane connection to see battery physics simulation:

```bash
cd XpBatteryEmulatorCli
dotnet run -- --demo
```

This will simulate:
1. 60 seconds of high current discharge (100A)
2. 50 seconds of charging (-100A)

### Live Mode

Connect to X-Plane and emulate batteries:

```bash
cd XpBatteryEmulatorCli
dotnet run
```

**Configuration:**
- Default X-Plane host: `localhost`
- Default X-Plane port: `49000`

**Custom host/port:**
```bash
dotnet run -- 192.168.1.100 49000
```

### Running Tests

```bash
dotnet test
```

Run specific test class:
```bash
dotnet test --filter "BatterySimulatorTests"
```

## Battery Configuration

Default aircraft battery configuration (Cessna-style):

| Parameter | Value |
|-----------|-------|
| Nominal Voltage | 28.0V |
| Nominal Capacity | 17.5 Ah |
| Min Operating Temp | -40°C |
| Max Operating Temp | 65°C |
| Optimal Temp | 25°C |
| Overheat Threshold | 60°C |
| Cold Threshold | 0°C |
| Internal Resistance | 0.05Ω |
| Thermal Mass | 5000 J/°C |

All parameters are configurable through `BatteryConfiguration` class.

## API Documentation

### Core Classes

#### BatterySimulator
Main orchestrator for battery simulation.

```csharp
var config = new BatteryConfiguration();
var simulator = new BatterySimulator(config);

// Update with current draw (in amperes)
simulator.UpdateBatteryState(50.0f);

// Access current state
var state = simulator.CurrentState;
Console.WriteLine($"Voltage: {state.VoltageVolts}V");
Console.WriteLine($"Temperature: {state.TemperatureCelsius}°C");
Console.WriteLine($"Capacity: {state.CapacityPercentage}%");
Console.WriteLine($"Overheating: {state.IsOverheating}");
```

#### BatteryState
Represents current battery state:
- `TemperatureCelsius` - Current temperature
- `VoltageVolts` - Output voltage
- `CurrentAmps` - Current draw
- `CapacityPercentage` - Battery charge (0-100%)
- `ChargeAmpsHours` - Charge in amp-hours
- `IsOverheating` - Overheat flag
- `IsFrozen` - Freeze flag

#### ThermalModel
Manages temperature dynamics:
- `UpdateTemperature(currentAmps, deltaTimeSeconds)` - Update temperature based on current and time
- `GetVoltageTemperatureFactor()` - Voltage reduction due to temperature
- `GetCapacityTemperatureFactor()` - Capacity reduction due to temperature

#### XPlaneDatarefClient
UDP communication with X-Plane:
```csharp
using var client = new XPlaneDatarefClient("localhost", 49000);

// Request dataref value
var voltage = client.RequestDataref("sim/cockpit2/electrical/battery_volts", 0);

// Set dataref value
client.SetDataref("sim/cockpit2/electrical/battery_volts", 28.5f, 0);
```

### Integration Classes

#### BatteryConfigurationDiscovery
Auto-discovers aircraft batteries:
```csharp
var discovery = new BatteryConfigurationDiscovery(datarefClient);
var batteries = discovery.DiscoverBatteries();
foreach (var battery in batteries)
{
    Console.WriteLine($"Found {battery.Name}");
}
```

#### XPlaneBatterySynchronizer
Synchronizes simulation with X-Plane:
```csharp
var synchronizer = new XPlaneBatterySynchronizer(datarefClient);
synchronizer.InitializeSimulators(batteries);

// Update loop
while (true)
{
    synchronizer.SyncBatteries();
    await Task.Delay(100); // 10Hz update rate
}
```

## Temperature Effects

### Voltage Impact

- **Cold (-40°C)**: Up to 10% voltage drop
- **Optimal (25°C)**: Normal voltage
- **Hot (65°C)**: Up to 15% voltage drop

### Capacity Impact

- **Cold (-40°C)**: Down to 30% available capacity
- **Optimal (25°C)**: 100% capacity
- **Hot (65°C)**: 70% capacity

## Example Output

**Live Mode:**
```
XpBatteryEmulator - Running (00:05:23)
==========================================

Battery 1:
  Temperature: 42.15°C [✓ OK]
  Voltage:     26.82V
  Current:     125.50A
  Capacity:    65.2% (11.41 Ah)

Battery 2:
  Temperature: 38.92°C [✓ OK]
  Voltage:     27.15V
  Current:     0.00A
  Capacity:    92.8% (16.24 Ah)
```

## X-Plane Dataref Reference

Supported datarefs (can be extended):

| Dataref | Type | Direction | Description |
|---------|------|-----------|-------------|
| `sim/cockpit2/electrical/battery_on` | int | Read | Battery master switch |
| `sim/cockpit2/electrical/battery_amps_out` | float | Read | Current draw (Amps) |
| `sim/cockpit2/electrical/battery_volts` | float | Write | Output voltage |
| `sim/cockpit2/electrical/battery_amp_hour_total` | float | Read | Total capacity |

## Troubleshooting

### "Could not connect to X-Plane"
- Ensure X-Plane is running
- Check that X-Plane network plugin is enabled
- Verify firewall allows UDP on port 49000
- Try specifying explicit host: `dotnet run -- 127.0.0.1 49000`

### "No batteries found"
- X-Plane plugin may not be providing dataref information
- Run in demo mode with `--demo` flag
- Check X-Plane aircraft configuration

### Build fails with "net10.0 not found"
- Install .NET 10 SDK: https://dotnet.microsoft.com/download
- Verify installation: `dotnet --version`

## Contributing

This project is designed to be extended with:
- Additional battery models and configurations
- More sophisticated thermal models
- Integration with X-Plane's electrical system failure modes
- GUI interface for configuration and monitoring
- Historical data logging and analysis

### Development Workflow

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/my-feature`
3. Make your changes and add tests
4. Ensure all tests pass: `dotnet test`
5. Check code formatting: `dotnet format`
6. Commit your changes: `git commit -am 'Add new feature'`
7. Push to the branch: `git push origin feature/my-feature`
8. Create a Pull Request

### CI/CD Pipeline

The project uses GitHub Actions for continuous integration:
- **Build & Test** - Runs on Ubuntu, Windows, and macOS
- **Code Quality** - Validates formatting and treats warnings as errors
- **Package** - Creates release builds for all platforms (on main branch)

All pull requests must pass CI checks before merging.

## License

[Add your license information here]

## References

- [X-Plane SDK Documentation](https://developer.x-plane.com/docs/datarefs/)
- [X-Plane UDP Protocol](https://developer.x-plane.com/datarefs/networking/)
- Battery physics and thermal modeling concepts

## Version History

- **1.0.0** (2026-01-26) - Initial release
  - Core battery physics simulation
  - X-Plane integration
  - Live and demo modes
  - Comprehensive unit tests
