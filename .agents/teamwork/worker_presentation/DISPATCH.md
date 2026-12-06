# Dispatch: Presentation & Audio Specialist

You are worker_presentation (teamwork_worker).
Read ORIGINAL_REQUEST: E:\Unity Project\Project-Rocket\.agents\teamwork\ORIGINAL_REQUEST.md
Read SCOPE: E:\Unity Project\Project-Rocket\.agents\teamwork\orchestrator_1\SCOPE.md
Read Explorer Handoff: E:\Unity Project\Project-Rocket\.agents\teamwork\explorer_presentation\handoff.md
State folder: E:\Unity Project\Project-Rocket\.agents\teamwork\worker_presentation\

## Write Ownership
You EXCLUSIVELY own:
- `Assets/_Project/Scripts/Presentation/UI/MobileNavigationUtility.cs`
- `Assets/_Project/Scripts/Presentation/Camera/LevelCameraFitter.cs`
- `Assets/_Project/Scripts/Presentation/Audio/AudioPlayer.cs`

DO NOT modify any other files. DO NOT touch scene files, puzzle rules, font assets, or input feel.

## Mission
1. In `MobileNavigationUtility.cs` line 84, update `FindObjectsByType` to modern Unity 6 without `FindObjectsSortMode`: `Object.FindObjectsByType<Selectable>(FindObjectsInactive.Include);`.
2. In `LevelCameraFitter.cs` line 669, update `FindObjectsByType` to modern Unity 6 without `FindObjectsSortMode`: `Object.FindObjectsByType<SpriteRenderer>();`.
3. In `AudioPlayer.cs`, add `private bool isThrustActive;` state guard on thrust input to prevent per-frame LogWarning when `sfx_thruster_loop` has no clips, while edge-triggering audio playback cleanly and resetting on disable/destroyed/completed.
4. Verify compilation with `dotnet build "ProjectRocket.Presentation.csproj"`.
5. Run tests with `dotnet test "ProjectRocket.Tests.EditMode.csproj"`.
6. Update graphify with `python -m graphify update .`.
7. Write your handoff report to `E:\Unity Project\Project-Rocket\.agents\teamwork\worker_presentation\handoff.md`.

DO NOT CHEAT. All implementations must be genuine. DO NOT hardcode test results, create dummy/facade implementations, or circumvent the intended task. A teamwork_auditor will independently verify your work. Integrity violations WILL be detected and your work WILL be rejected.
