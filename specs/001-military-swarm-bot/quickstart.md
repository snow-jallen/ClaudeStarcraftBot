# Quickstart: Military Swarm Bot

**Date**: 2026-01-15
**Feature**: 001-military-swarm-bot

## Prerequisites

1. **Windows OS** - StarCraft: Brood War only runs on Windows
2. **.NET 9.0 SDK** - [Download](https://dotnet.microsoft.com/download/dotnet/9.0)
3. **Visual Studio 2022** or VS Code with C# extension (optional but recommended)

## Initial Setup

### 1. Clone and Setup

```powershell
# Clone the repository
git clone <repository-url>
cd StarcraftClaude

# Run the setup script to download StarCraft and BWAPI
.\setup.ps1
```

The setup script will:
- Download StarCraft: Brood War 1.16.1
- Extract BWAPI framework
- Configure the environment

### 2. Build the Solution

```powershell
# Build all projects
dotnet build broodwarStarter.sln
```

### 3. Run the Web Application

```powershell
# Start the Blazor web app
dotnet run --project Web
```

Navigate to `https://localhost:5001` (or the port shown in console).

## Running Your First Game

### Via Web Interface

1. Open the web app in your browser
2. Select a **Map** from the dropdown (e.g., "Fighting Spirit")
3. Set **Player Race** to "Terran"
4. Set **Computer Players** to 1
5. Set computer race to "Random" or a specific race
6. Click **Start Game (Auto)**

The bot will:
- Launch StarCraft via Chaoslauncher
- Connect to the game automatically
- Display "Hello Bot!" on screen (default behavior)

### Manual Testing

To test with manual game launch:

1. Click **Start Game (Manual)** in the web UI
2. Open `Starcraft/BWAPI/Chaoslauncher/Chaoslauncher - MultiInstance.exe`
3. Enable "BWAPI Injector" plugin
4. Click "Start"
5. In StarCraft, create a game or use Use Map Settings

## Development Workflow

### Project Structure

```
StarcraftClaude/
├── Shared/                    # Bot logic (your code goes here)
│   ├── MyStarcraftBot.cs     # Main bot class
│   ├── Managers/              # Manager classes (to create)
│   └── Models/                # Domain models (to create)
├── Web/                       # Blazor web app (mostly unchanged)
└── Shared.Tests/              # Unit tests (to create)
```

### Making Changes

1. **Edit bot logic** in `Shared/MyStarcraftBot.cs`
2. **Rebuild** the solution
3. **Restart** any running game
4. **Test** your changes

### Key Files to Modify

| File | Purpose |
|------|---------|
| `Shared/MyStarcraftBot.cs` | Main entry point - `OnFrame()` is called every frame |
| `Shared/Managers/*.cs` | Create manager classes for different bot subsystems |
| `Shared/Models/*.cs` | Create domain models for bot state |

### Bot Callbacks

Override these methods in `MyStarcraftBot` to respond to game events:

```csharp
OnStart()              // Game started - initialize
OnFrame()              // Every frame - main logic
OnEnd(bool isWinner)   // Game ended - cleanup

OnUnitComplete(unit)   // Unit finished building/training
OnUnitCreate(unit)     // Unit started constructing
OnUnitDestroy(unit)    // Unit was destroyed
OnUnitShow(unit)       // Enemy unit became visible
OnUnitHide(unit)       // Unit went into fog of war
```

## Testing the Implementation

### Manual Integration Test

1. Start a game against 1 Computer (Easy)
2. Observe bot behavior:
   - ✅ Workers should gather minerals
   - ✅ Buildings should construct per build order
   - ✅ Military units should rally to staging area
   - ✅ Army should attack when threshold is met

### Debug Output

Add debug text to see what the bot is doing:

```csharp
public override void OnFrame()
{
    Game?.DrawTextScreen(10, 10, $"Workers: {workerCount}");
    Game?.DrawTextScreen(10, 20, $"Army: {armySupply}/{AttackThreshold}");
    Game?.DrawTextScreen(10, 30, $"State: {armyState}");
}
```

### Unit Tests

```powershell
# Run unit tests
dotnet test Shared.Tests
```

## Common Issues

### "Game not connecting"

- Ensure BWAPI Injector is enabled in Chaoslauncher
- Check that the bot DLL path is correct in `bwapi.ini`
- Restart both the game and the web app

### "Bot not doing anything"

- Check `OnFrame()` is being called (add debug text)
- Verify `Game` is not null
- Check console for exceptions

### "Build errors"

```powershell
# Clean and rebuild
dotnet clean
dotnet build
```

### "StarCraft won't launch"

- Run Chaoslauncher as Administrator
- Check Windows compatibility settings (Windows XP SP3)
- Verify setup.ps1 completed successfully

## Game Speed

During development, control game speed via the web UI:
- **Fastest** - Good for quick testing
- **Normal (42ms)** - Realistic gameplay speed
- **Default** - BWAPI default

Or in code:

```csharp
Game?.SetLocalSpeed(0);   // Fastest
Game?.SetLocalSpeed(42);  // Normal
```

## Next Steps

1. Implement `EconomyManager` for worker management
2. Implement `BuildOrderManager` for build execution
3. Implement `ArmyManager` for attack coordination
4. Add unit tests for decision logic
5. Test against increasingly difficult opponents

## Resources

- [BWAPI Documentation](https://bwapi.github.io/)
- [BWAPI.NET NuGet](https://www.nuget.org/packages/BWAPI.NET)
- [Liquipedia Build Orders](https://liquipedia.net/starcraft/Category:Terran_Build_Orders)
- [StarCraft AI Community](https://www.starcraftai.com/)
