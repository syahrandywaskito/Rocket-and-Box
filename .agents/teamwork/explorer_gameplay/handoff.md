# Handoff Report: Gameplay & Puzzle Domain (`SwitchPadWire.cs`)

## 1. Observation
- **Target File 1**: `Assets/_Project/Scripts/Gameplay/Puzzle/SwitchPadWire.cs`
  - Line 357:
    ```csharp
    doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    ```
  - Lines 364–375:
    ```csharp
    // Cek apakah door ini terhubung ke parentSwitchPad
    var switchPadField = typeof(Door).GetField("switchPad", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    if (switchPadField != null)
    {
        SwitchPad linkedPad = switchPadField.GetValue(door) as SwitchPad;
        if (linkedPad == parentSwitchPad)
        {
            targetDoor = door;
            break;
        }
    }
    ```
- **Target File 2**: `Assets/_Project/Scripts/Gameplay/Puzzle/Door.cs`
  - Lines 14 and 48–51:
    ```csharp
    /// <summary>Komponen SwitchPad pengendali pintu ini.</summary>
    [SerializeField] private SwitchPad switchPad;
    ...
    /// <summary>
    /// Mendapatkan komponen SwitchPad pengendali pintu ini (jika ada).
    /// </summary>
    public SwitchPad SwitchPad => switchPad;
    ```
- **Pattern Check in Project**:
  - `PersistAcrossScenes.cs:16` and `TouchControlsSetupTool.cs:95` use `FindObjectsByType<T>(FindObjectsInactive.Include);` without `FindObjectsSortMode`.
  - No other script accesses `typeof(Door).GetField("switchPad", ...)`.
  - Both `Door` and `SwitchPadWire` reside in namespace `ProjectRocket.Gameplay`.

## 2. Logic Chain
1. `Door.cs` provides a public getter `public SwitchPad SwitchPad => switchPad;` directly exposing the private `switchPad` reference without any mutations or side effects.
2. In `SwitchPadWire.cs:365-374`, reflection `typeof(Door).GetField("switchPad", ...)` is evaluated on every iteration of the `Door` loop to read the private field.
3. Replacing `switchPadField.GetValue(door) as SwitchPad` with `door.SwitchPad` performs identical pointer comparison `door.SwitchPad == parentSwitchPad`.
4. This completely removes reflection runtime overhead, avoids AOT/stripping issues on IL2CPP WebGL/Mobile builds, and makes the code clean and type-safe.
5. In Unity 6 (`6000.6.0f1`), `FindObjectsByType<T>(FindObjectsInactive)` without `FindObjectsSortMode` is the standard overload for unordered object discovery, removing obsolete warning CS0618.
6. The replacement preserves 100% of the matching behavior, wire rendering, puzzle logic, and door linking semantics without altering scenes or any asset metadata.

## 3. Caveats
- No caveats. The public property `Door.SwitchPad` already exists and has identical lifetime and reference semantics as the underlying serialized field.

## 4. Conclusion
Replace lines 357 and 365–374 in `Assets/_Project/Scripts/Gameplay/Puzzle/SwitchPadWire.cs` with the direct property access and modern Unity 6 API.

### Recommended Diff
```diff
--- a/Assets/_Project/Scripts/Gameplay/Puzzle/SwitchPadWire.cs
+++ b/Assets/_Project/Scripts/Gameplay/Puzzle/SwitchPadWire.cs
@@ -354,23 +354,17 @@ namespace ProjectRocket.Gameplay
 
             if (doors == null || doors.Length == 0)
             {
-                doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None);
+                doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Include);
             }
 
             foreach (Door door in doors)
             {
                 if (door == null) continue;
 
                 // Cek apakah door ini terhubung ke parentSwitchPad
-                var switchPadField = typeof(Door).GetField("switchPad", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
-                if (switchPadField != null)
-                {
-                    SwitchPad linkedPad = switchPadField.GetValue(door) as SwitchPad;
-                    if (linkedPad == parentSwitchPad)
-                    {
-                        targetDoor = door;
-                        break;
-                    }
-                }
+                if (door.SwitchPad == parentSwitchPad)
+                {
+                    targetDoor = door;
+                    break;
+                }
             }
         }
```

## 5. Verification Method
1. Build `ProjectRocket.Gameplay.csproj`:
   ```powershell
   dotnet build "E:\Unity Project\Project-Rocket\ProjectRocket.Gameplay.csproj"
   ```
   Expect: 0 Warnings, 0 Errors.
2. Build tests project:
   ```powershell
   dotnet build "E:\Unity Project\Project-Rocket\ProjectRocket.Tests.EditMode.csproj"
   ```
   Expect: 0 Warnings, 0 Errors.
3. Verify grep check:
   ```powershell
   Select-String -Path "Assets\_Project\Scripts\Gameplay\Puzzle\SwitchPadWire.cs" -Pattern "BindingFlags|FindObjectsSortMode"
   ```
   Expect: 0 matching lines.
