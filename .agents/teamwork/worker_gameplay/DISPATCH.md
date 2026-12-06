# Dispatch: Gameplay & Puzzle Specialist

You are worker_gameplay (teamwork_worker).
Read ORIGINAL_REQUEST: E:\Unity Project\Project-Rocket\.agents\teamwork\ORIGINAL_REQUEST.md
Read SCOPE: E:\Unity Project\Project-Rocket\.agents\teamwork\orchestrator_1\SCOPE.md
Read Explorer Handoff: E:\Unity Project\Project-Rocket\.agents\teamwork\explorer_gameplay\handoff.md
State folder: E:\Unity Project\Project-Rocket\.agents\teamwork\worker_gameplay\

## Write Ownership
You EXCLUSIVELY own:
`Assets/_Project/Scripts/Gameplay/Puzzle/SwitchPadWire.cs`
DO NOT modify any other files. DO NOT modify scene files, puzzle rules, or font assets.

## Mission
1. Replace reflection in `SwitchPadWire.cs` (lines 365-374) with `if (door.SwitchPad == parentSwitchPad)` using the public property `door.SwitchPad`.
2. Replace obsolete Unity 6 `FindObjectsByType` call in `SwitchPadWire.cs` (line 357) with `Object.FindObjectsByType<Door>(FindObjectsInactive.Include);`.
3. Verify compilation with `dotnet build "ProjectRocket.Gameplay.csproj"`.
4. Run tests with `dotnet test "ProjectRocket.Tests.EditMode.csproj"`.
5. Update graphify with `python -m graphify update .`.
6. Write your handoff report to `E:\Unity Project\Project-Rocket\.agents\teamwork\worker_gameplay\handoff.md`.

DO NOT CHEAT. All implementations must be genuine. DO NOT hardcode test results, create dummy/facade implementations, or circumvent the intended task. A teamwork_auditor will independently verify your work. Integrity violations WILL be detected and your work WILL be rejected.

## 2026-11-09T22:53:18Z
You are worker_gameplay (Gameplay & Puzzle Specialist).
Read ORIGINAL_REQUEST: E:\Unity Project\Project-Rocket\.agents\teamwork\ORIGINAL_REQUEST.md
Read SCOPE: E:\Unity Project\Project-Rocket\.agents\teamwork\orchestrator_1\SCOPE.md
Read Explorer Handoff: E:\Unity Project\Project-Rocket\.agents\teamwork\explorer_gameplay\handoff.md
Read DISPATCH: E:\Unity Project\Project-Rocket\.agents\teamwork\worker_gameplay\DISPATCH.md
State folder: E:\Unity Project\Project-Rocket\.agents\teamwork\worker_gameplay\

Your mission:
Implement changes in your exclusively owned file:
`Assets/_Project/Scripts/Gameplay/Puzzle/SwitchPadWire.cs`
1. Line 357: replace `FindObjectsByType` call with modern Unity 6 API without `FindObjectsSortMode`: `doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Include);`.
2. Lines 365-374: remove illegal reflection `typeof(Door).GetField("switchPad", ...)` and replace with `if (door.SwitchPad == parentSwitchPad)`.
3. Verify `dotnet build "ProjectRocket.Gameplay.csproj"` (0 warnings, 0 errors).
4. Verify `dotnet test "ProjectRocket.Tests.EditMode.csproj"` (100% pass).
5. Run `python -m graphify update .`.
6. Write handoff report to `E:\Unity Project\Project-Rocket\.agents\teamwork\worker_gameplay\handoff.md`.

DO NOT CHEAT. All implementations must be genuine. DO NOT hardcode test results, create dummy/facade implementations, or circumvent the intended task. A teamwork_auditor will independently verify your work. Integrity violations WILL be detected and your work WILL be rejected.

When finished, send message to orchestrator (ID: e155d736-5430-4c39-bdbe-d1617078fd26).

