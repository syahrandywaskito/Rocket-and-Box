# Scope: Code Audit Remediation & Technical Debt Cleanup

## Architecture
- **Gameplay & Puzzle**: `Assets/_Project/Scripts/Gameplay/Puzzle/` (SwitchPadWire, Door). Direct typed property binding instead of reflection; modern Unity 6 FindObjectsByType API.
- **Core & Architecture**: `Assets/_Project/Scripts/Core/`, `Assets/_Project/Scripts/App/`, `Assets/_Project/Data/EventChannels/`. Elimination of dead input subsystem code (MovementInput) and ghost interface (IBoxColorProvider) to reduce technical debt, maintaining RocketControlInput architecture.
- **Presentation & Audio**: `Assets/_Project/Scripts/Presentation/UI/`, `Assets/_Project/Scripts/Presentation/Camera/`, `Assets/_Project/Scripts/Presentation/Audio/`. Modern Unity 6 API call; guard in AudioPlayer to prevent warning spam on empty thruster audio loop.
- **Quality & Build**: dotnet build on all csproj (0 error, 0 CS0618 FindObjectsSortMode warnings), EditMode unit tests (100% pass), and strict non-functional integrity (no change to gameplay feel, scenes, puzzle rules, Fredoka SDF font).

## Feature Inventory
| # | Feature | Description | Milestone | Source |
|---|---------|-------------|-----------|--------|
| 1 | Remove Illegal Reflection in SwitchPadWire | Replace `typeof(Door).GetField("switchPad", ...)` with `door.SwitchPad` in SwitchPadWire.cs | M1 | ORIGINAL_REQUEST §R1 |
| 2 | Fix Deprecated FindObjectsByType in SwitchPadWire | Call `FindObjectsByType` without obsolete `FindObjectsSortMode` parameter | M1 | ORIGINAL_REQUEST §R1 |
| 3 | Remove Dead Input Subsystem Files | Delete `MovementInput.cs`, `IMovementInputSource.cs`, `MovementInputEventChannel.cs`, `MovementInputEventChannel.asset` and their `.meta` files | M1 | ORIGINAL_REQUEST §R2 |
| 4 | Remove Ghost Interface IBoxColorProvider | Delete `IBoxColorProvider` from `IPuzzleVisualInterfaces.cs` | M1 | ORIGINAL_REQUEST §R2 |
| 5 | Fix Deprecated FindObjectsByType in MobileNavigationUtility & LevelCameraFitter | Call `FindObjectsByType` without obsolete `FindObjectsSortMode` parameter | M1 | ORIGINAL_REQUEST §R3 |
| 6 | Guard AudioPlayer Thruster Warning Spam | Prevent per-frame LogWarning when thruster fires and audio clip is unassigned in `sfx_thruster_loop.asset` | M1 | ORIGINAL_REQUEST §R3 |
| 7 | Full Build & Test Verification | Run dotnet build (0 errors, 0 CS0618 warnings) and all EditMode unit tests (100% pass) | M1 | ORIGINAL_REQUEST §R4 |
| 8 | Non-Functional Integrity Preservation | Ensure zero modification to gameplay mechanics, input feel, scene files, puzzle rules, and Fredoka SDF font | M1 | ORIGINAL_REQUEST §R4 |

## Code Layout & Write Boundaries
- **Gameplay Specialist**:
  - `Assets/_Project/Scripts/Gameplay/Puzzle/SwitchPadWire.cs`
- **Core Specialist**:
  - `Assets/_Project/Scripts/Core/Input/MovementInput.cs` (+.meta)
  - `Assets/_Project/Scripts/App/Input/IMovementInputSource.cs` (+.meta)
  - `Assets/_Project/Scripts/Core/Events/MovementInputEventChannel.cs` (+.meta)
  - `Assets/_Project/Data/EventChannels/MovementInputEventChannel.asset` (+.meta)
  - `Assets/_Project/Scripts/Core/Puzzle/IPuzzleVisualInterfaces.cs`
- **Presentation Specialist**:
  - `Assets/_Project/Scripts/Presentation/UI/MobileNavigationUtility.cs`
  - `Assets/_Project/Scripts/Presentation/Camera/LevelCameraFitter.cs`
  - `Assets/_Project/Scripts/Presentation/Audio/AudioPlayer.cs`
  - (Optional data check: `Assets/_Project/Data/Audio/Events/sfx_thruster_loop.asset`)
- **Protected Assets (Strictly DO NOT TOUCH)**:
  - Scene files (`Assets/_Project/Scenes/*.unity`)
  - Font assets (`Fredoka SDF*`)
  - Gameplay mechanics & input configuration (`RocketControlInput*`)
  - Puzzle rules & logic

## Milestones
| # | Name | Scope | Dependencies | Status |
|---|------|-------|-------------|--------|
| 1 | Code Audit Remediation & Verification | Features 1 - 8 across all domains | none | DONE |
