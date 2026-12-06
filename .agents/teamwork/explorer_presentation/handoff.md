# Handoff Report: Presentation & Audio Investigation

## 1. Observation

### Obs 1: `MobileNavigationUtility.cs` Obsolete `FindObjectsSortMode`
- **File**: `Assets/_Project/Scripts/Presentation/UI/MobileNavigationUtility.cs`
- **Line**: 84
- **Verbatim Code**:
  ```csharp
  Selectable[] selectables = Object.FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  ```
- **Context**: In Unity 6, overloads of `FindObjectsByType` requiring `FindObjectsSortMode` are obsolete (CS0618). Other files in the project (e.g. `TouchControlsSetupTool.cs:19` and `PersistAcrossScenes.cs:16`) already use `FindObjectsByType<T>(FindObjectsInactive.Include)`.

### Obs 2: `LevelCameraFitter.cs` Obsolete `FindObjectsSortMode`
- **File**: `Assets/_Project/Scripts/Presentation/Camera/LevelCameraFitter.cs`
- **Line**: 669
- **Verbatim Code**:
  ```csharp
  var renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
  ```
- **Context**: Unity 6 supports `FindObjectsByType<T>()` without parameters (defaults to `FindObjectsInactive.Exclude` and unsorted). `LevelCameraFitter` only needs active `SpriteRenderer`s to fit the background to the camera viewport.

### Obs 3: Audio Warning Spam on Thruster Loop
- **File**: `Assets/_Project/Scripts/Presentation/Audio/AudioPlayer.cs`
- **Lines**: 40-41, 117-131
- **Verbatim Code**:
  ```csharp
  private readonly AudioHandle thrusterHandle = new AudioHandle();
  ...
  private void HandleControlInputChanged(RocketControlInput input)
  {
      if (input.Thrust)
      {
          if (!thrusterHandle.IsPlaying())
          {
              thrusterHandle.Reset();
              RequestPlay(ThrusterEventId, thrusterHandle);
          }
      }
      else
      {
          thrusterHandle.FadeOut();
      }
  }
  ```
- **Event Definition**: `Assets/_Project/Data/Audio/Events/sfx_thruster_loop.asset` line 18:
  ```yaml
  clips: []
  ```
- **Audio Event Player Mechanism**: `Assets/_Project/Scripts/Presentation/Audio/AudioEventPlayer.cs`:
  - Lines 349-359 (`BuildEventTables`):
    ```csharp
    if (!pair.Value.IsValidEvent())
    {
        Debug.LogWarning("[AudioEventPlayer] Event '" + pair.Key + "' dilewati karena tidak punya klip.", this);
        continue;
    }
    ```
    `sfx_thruster_loop` has no clips, so it is skipped and never added to `eventLookup`.
  - Lines 325-336 (`TryResolveEvent`):
    When `RequestPlay("sfx_thruster_loop", thrusterHandle)` is raised, `TryResolveEvent` fails to find `"sfx_thruster_loop"` in `eventLookup`, logs:
    `Debug.LogWarning("[AudioEventPlayer] Event suara tidak ditemukan di library: 'sfx_thruster_loop'", this);`
    and returns `false`.
  - As a result, `thrusterHandle.Bind(...)` is NEVER called, and `thrusterHandle.IsPlaying()` returns `false` continuously.
  - While the user holds the thrust key/touch button, any input dispatch where `input.Thrust == true` sees `!thrusterHandle.IsPlaying() == true`, re-triggering `RequestPlay` repeatedly, causing continuous `LogWarning` spam.

---

## 2. Logic Chain

1. **Unity 6 FindObjectsByType API**:
   - Unity 6 deprecated `FindObjectsSortMode` across `FindObjectsByType` signatures because sorting overhead is avoided by default.
   - For `MobileNavigationUtility.cs:84`, replacing `Object.FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None)` with `Object.FindObjectsByType<Selectable>(FindObjectsInactive.Include)` maintains identical include-inactive unsorted search semantics without obsolete parameters.
   - For `LevelCameraFitter.cs:669`, replacing `Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)` with `Object.FindObjectsByType<SpriteRenderer>()` maintains identical active-only unsorted search semantics without obsolete parameters.

2. **AudioPlayer Thruster Warning Spam Guard**:
   - `AudioPlayer` relied solely on `thrusterHandle.IsPlaying()` to know if the loop sound had already been started.
   - When no audio clip is configured in `sfx_thruster_loop.asset`, the audio voice is never instantiated, so `thrusterHandle` remains unbound, and `thrusterHandle.IsPlaying()` perpetually returns `false`.
   - By adding an input state tracking field `private bool isThrustActive;` in `AudioPlayer`:
     - On the rising edge of thrust input (`input.Thrust && !isThrustActive`), `isThrustActive` is set to `true` and `RequestPlay` is invoked once.
     - While thrust remains pressed, subsequent input events (such as steering changes) do not re-invoke `RequestPlay`.
     - On the falling edge (`!input.Thrust && isThrustActive`), `isThrustActive` is cleared to `false` and `thrusterHandle.FadeOut()` is called.
     - Resetting `isThrustActive = false;` in `HandleRocketDestroyed()`, `HandleLevelCompleted()`, and `OnDisable()` guarantees clean state reset.
   - This cleanly stops per-frame log spam when audio clips are unassigned, while seamlessly maintaining correct audio loop playback and fade-out when an audio clip is provided.

---

## 3. Caveats

- `sfx_thruster_loop.asset` (along with all other audio events in the project) currently has empty `clips: []` because actual audio assets have not yet been imported into the project.
- With the `isThrustActive` guard in `AudioPlayer.cs`, `RequestPlay` is only sent on the rising edge of input. The per-frame spam is completely eliminated.
- Modifying `sfx_thruster_loop.asset` was evaluated but deemed unnecessary; keeping data assets pristine and adding the guard in `AudioPlayer.cs` fully satisfies Requirement R3 and preserves non-functional integrity.

---

## 4. Conclusion & Recommended Code Diffs

### Diff 1: `Assets/_Project/Scripts/Presentation/UI/MobileNavigationUtility.cs`
```diff
--- a/Assets/_Project/Scripts/Presentation/UI/MobileNavigationUtility.cs
+++ b/Assets/_Project/Scripts/Presentation/UI/MobileNavigationUtility.cs
@@ -81,7 +81,7 @@ namespace ProjectRocket.Presentation.UI
                 EventSystem.current.SetSelectedGameObject(null);
             }
 
-            Selectable[] selectables = Object.FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
+            Selectable[] selectables = Object.FindObjectsByType<Selectable>(FindObjectsInactive.Include);
             Navigation noneNav = new Navigation { mode = Navigation.Mode.None };
             for (int i = 0; i < selectables.Length; i++)
             {
```

### Diff 2: `Assets/_Project/Scripts/Presentation/Camera/LevelCameraFitter.cs`
```diff
--- a/Assets/_Project/Scripts/Presentation/Camera/LevelCameraFitter.cs
+++ b/Assets/_Project/Scripts/Presentation/Camera/LevelCameraFitter.cs
@@ -666,7 +666,7 @@ namespace ProjectRocket.Presentation.Camera
             float cameraHeight = baseOrtho * 2f;
             float cameraWidth = cameraHeight * screenAspect;
 
-            var renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
+            var renderers = Object.FindObjectsByType<SpriteRenderer>();
             for (int i = 0; i < renderers.Length; i++)
             {
                 SpriteRenderer sr = renderers[i];
```

### Diff 3: `Assets/_Project/Scripts/Presentation/Audio/AudioPlayer.cs`
```diff
--- a/Assets/_Project/Scripts/Presentation/Audio/AudioPlayer.cs
+++ b/Assets/_Project/Scripts/Presentation/Audio/AudioPlayer.cs
@@ -46,6 +46,9 @@ namespace ProjectRocket.Presentation.Audio
         /// <summary>True jika musik latar sudah diminta diputar.</summary>
         private bool isMusicRequested;
 
+        /// <summary>Status apakah masukan thrust roket sedang aktif dari kontroler.</summary>
+        private bool isThrustActive;
+
         /// <summary>
         /// Meminta musik latar diputar saat objek mulai aktif.
         /// </summary>
@@ -81,6 +84,9 @@ namespace ProjectRocket.Presentation.Audio
         /// </summary>
         private void OnDisable()
         {
+            isThrustActive = false;
+            thrusterHandle.FadeOut();
+
             if (onControlInputChangedChannel != null)
             {
                 onControlInputChangedChannel.OnEventRaised -= HandleControlInputChanged;
@@ -118,15 +124,22 @@ namespace ProjectRocket.Presentation.Audio
         private void HandleControlInputChanged(RocketControlInput input)
         {
             if (input.Thrust)
             {
-                if (!thrusterHandle.IsPlaying())
+                if (!isThrustActive)
                 {
-                    thrusterHandle.Reset();
-                    RequestPlay(ThrusterEventId, thrusterHandle);
+                    isThrustActive = true;
+                    if (!thrusterHandle.IsPlaying())
+                    {
+                        thrusterHandle.Reset();
+                        RequestPlay(ThrusterEventId, thrusterHandle);
+                    }
                 }
             }
             else
             {
-                thrusterHandle.FadeOut();
+                if (isThrustActive)
+                {
+                    isThrustActive = false;
+                    thrusterHandle.FadeOut();
+                }
             }
         }
 
@@ -135,6 +148,7 @@ namespace ProjectRocket.Presentation.Audio
         /// </summary>
         private void HandleRocketDestroyed()
         {
+            isThrustActive = false;
             thrusterHandle.FadeOut();
             RequestPlay(CrashEventId, null);
         }
@@ -144,6 +158,7 @@ namespace ProjectRocket.Presentation.Audio
         /// </summary>
         private void HandleLevelCompleted()
         {
+            isThrustActive = false;
             thrusterHandle.FadeOut();
             RequestPlay(WinEventId, null);
         }
```

---

## 5. Verification Method

1. **Compilation Check**:
   ```powershell
   dotnet build ProjectRocket.Presentation.csproj
   ```
   Must complete with 0 errors and 0 warnings (no CS0618 regarding `FindObjectsSortMode`).

2. **Inspection Check**:
   - Verify `MobileNavigationUtility.cs` line 84 has no `FindObjectsSortMode`.
   - Verify `LevelCameraFitter.cs` line 669 has no `FindObjectsSortMode`.
   - Verify `AudioPlayer.cs` contains `isThrustActive` edge guard.

3. **Behavioral / Test Verification**:
   - Run EditMode tests:
     ```powershell
     dotnet test ProjectRocket.Tests.EditMode.csproj
     ```
   - Verify non-functional constraints: no changes made to scene files, font assets, or input feel.
