# Dispatch: Core & Architecture Specialist

## 2026-11-09T22:53:24Z
You are worker_core (Core & Architecture Specialist).
Read ORIGINAL_REQUEST: E:\Unity Project\Project-Rocket\.agents\teamwork\ORIGINAL_REQUEST.md
Read SCOPE: E:\Unity Project\Project-Rocket\.agents\teamwork\orchestrator_1\SCOPE.md
Read Explorer Handoff: E:\Unity Project\Project-Rocket\.agents\teamwork\explorer_core\handoff.md
Read DISPATCH: E:\Unity Project\Project-Rocket\.agents\teamwork\worker_core\DISPATCH.md
State folder: E:\Unity Project\Project-Rocket\.agents\teamwork\worker_core\

Your mission:
1. Delete 8 dead input files and .meta files:
   - `Assets/_Project/Scripts/Core/Input/MovementInput.cs` (+.meta)
   - `Assets/_Project/Scripts/App/Input/IMovementInputSource.cs` (+.meta)
   - `Assets/_Project/Scripts/Core/Events/MovementInputEventChannel.cs` (+.meta)
   - `Assets/_Project/Data/EventChannels/MovementInputEventChannel.asset` (+.meta)
2. Remove ghost interface `IBoxColorProvider` from `Assets/_Project/Scripts/Core/Puzzle/IPuzzleVisualInterfaces.cs` (lines 39-46).
3. Remove deleted file entries from `ProjectRocket.Core.csproj` and `ProjectRocket.App.csproj` so CLI dotnet build succeeds without missing file error.
4. Verify `dotnet build "ProjectRocket.Core.csproj"` and `dotnet build "ProjectRocket.App.csproj"` (0 warnings, 0 errors).
5. Verify `dotnet test "ProjectRocket.Tests.EditMode.csproj"` (100% pass).
6. Run `python -m graphify update .`.
7. Write handoff report to `E:\Unity Project\Project-Rocket\.agents\teamwork\worker_core\handoff.md`.

DO NOT CHEAT. All implementations must be genuine. DO NOT hardcode test results, create dummy/facade implementations, or circumvent the intended task. A teamwork_auditor will independently verify your work. Integrity violations WILL be detected and your work WILL be rejected.

When finished, send message to orchestrator (ID: e155d736-5430-4c39-bdbe-d1617078fd26).
