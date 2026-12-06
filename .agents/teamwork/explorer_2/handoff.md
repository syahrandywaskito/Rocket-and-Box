# Handoff Report — Explorer 2 (Script & Data Architecture Specialist)

## 1. Observation

### 1.1 Script & Architecture Files
- **`Assets/_Project/Scripts/Data/Tutorial/TutorialData.cs`**:
  - Defines the `TutorialData : ScriptableObject` asset (lines 9-64):
    ```csharp
    [SerializeField] private string mechanicId = "NewMechanic";
    [TextArea(2, 4)] [SerializeField] private string keyboardDescription;
    [TextArea(2, 4)] [SerializeField] private string touchDescription;
    [SerializeField] private Sprite[] animationFrames;
    [SerializeField] private float framesPerSecond = 8f;
    [SerializeField] private string transformAnimationPreset;
    public string MechanicId => mechanicId;
    public string GetDescription(ControlScheme scheme) =>
        scheme == ControlScheme.Touch ? touchDescription : keyboardDescription;
    ```
- **`Assets/_Project/Scripts/Presentation/UI/TutorialPopupScreen.cs`**:
  - Handles the UI popup screen logic (lines 15-223):
    - Subscribes to `onTutorialRequestedChannel` (`TutorialDataEventChannel`) and `onControlSchemeChangedChannel`.
    - Updates description on line 135:
      ```csharp
      descriptionText.text = currentTutorial.GetDescription(currentScheme);
      ```
    - `descriptionText` is `TextMeshProUGUI` (line 27).
    - Dismisses via `confirmButton.onClick` (line 40) or Keyboard Enter / NumpadEnter / Escape (line 195).
    - In `Game.unity`, `confirmButton` text is not modified dynamically by script; it is driven statically by the child `Text (TMP)` component.
- **`Assets/_Project/Scripts/App/Tutorial/TutorialTrigger.cs`**:
  - Triggers tutorial when level loads (lines 51-75):
    - Checks `saveService.IsTutorialSeen(tutorial.MechanicId)`.
    - Raises `onTutorialRequestedChannel.RaiseEvent(tutorial)`.
- **`Assets/_Project/Scripts/Data/Save/SaveData.cs`**:
  - Line 26: `public List<string> seenTutorialIds = new List<string>();`.
  - Saved IDs match `mechanicId`. Modifying `mechanicId` will invalidate player progress.

### 1.2 Data Assets
- Only two `TutorialData` ScriptableObjects exist in the project:
  1. **`Assets/_Project/Data/Tutorials/Tutorial_BasicControls.asset`**:
     - GUID: `d1caae1e03fe3cf40bf853e1eb80817c`
     - Referenced in: `Assets/_Project/Data/Levels/LevelData_01.asset`
     - `mechanicId`: `RocketControlsAndGoal`
     - Current `keyboardDescription`:
       ```yaml
       keyboardDescription: 'Tujuan: Mendarat di Landing Zone (Pad Biru).

         Kontrol: [W] / [Spasi] untuk Thrust. [A] / [D] untuk Belok.

         Perhatian: Lindungi Tip (ujung atas) roket dari benturan!'
       ```
     - Current `touchDescription`:
       ```yaml
       touchDescription: 'Tujuan: Mendarat di Landing Zone (Pad Biru).

         Kontrol: Tombol Kiri untuk Thrust. Tombol Kanan untuk Belok.

         Perhatian: Lindungi Tip (ujung atas) roket dari benturan!'
       ```
  2. **`Assets/_Project/Data/Tutorials/Tutorial_CargoBox.asset`**:
     - GUID: `509aec29c75767d4896d0e5f45e1e3c3`
     - Referenced in: `Assets/_Project/Data/Levels/LevelData_03.asset`
     - `mechanicId`: `CargoBoxAndSwitch`
     - Current `keyboardDescription`:
       ```yaml
       keyboardDescription: 'Dekati Box untuk mengaitkannya dengan tali.

         Bawa dan letakkan Box ke Switch Pad yang warnanya cocok untuk membuka Pintu!'
       ```
     - Current `touchDescription`:
       ```yaml
       touchDescription: 'Dekati Box untuk mengaitkannya dengan tali.

         Bawa dan letakkan Box ke Switch Pad yang warnanya cocok untuk membuka Pintu!'
       ```

### 1.3 UI Instance & TextMeshPro Configuration
- **Scene Location**: `Assets/_Project/Scenes/Game.unity` (lines 3521-4250).
- **`DescriptionText` (GameObject ID: 2300000040, TextMeshProUGUI Component ID: 2300000043)**:
  - Font Asset: `FredokaOne-Regular SDF.asset` (GUID: `f80ce3a17e5119042a7791925dfb9aab`).
  - Rich Text Setting (line 3925): `m_isRichText: 1` (Active/True).
  - HTML Color Override (line 3895): `m_overrideHtmlColors: 0` (Allows `<color=...>` tags to take precedence).
  - Word Wrapping (line 3916): `m_TextWrappingMode: 1` (Enabled).
  - Current font size: `22px`.
- **`ConfirmButton` (GameObject ID: 2300000050, Button Component ID: 2300000054)**:
  - Child `Text (TMP)` (Component ID: 2300000058):
    - Current text: `CONTINUE` (line 4131).
    - Current font size: `20px` (line 4158).
    - Rich Text Setting (line 4184): `m_isRichText: 1`.

---

## 2. Logic Chain

1. **Rich Text Support**:
   - `TutorialPopupScreen.cs` assigns the string directly to `descriptionText.text` without stripping or sanitizing tags.
   - `DescriptionText` has `m_isRichText: 1` and `m_overrideHtmlColors: 0`.
   - Therefore, any TMPro tag such as `<color=#FF2E8A>...</color>` will render in rich red/magenta immediately upon assignment without script changes.
2. **Preserving Identity**:
   - `SaveData.seenTutorialIds` stores `mechanicId`.
   - In `Tutorial_BasicControls.asset`, `mechanicId` is `RocketControlsAndGoal`.
   - In `Tutorial_CargoBox.asset`, `mechanicId` is `CargoBoxAndSwitch`.
   - These IDs MUST remain unchanged to prevent breaking save data compatibility.
3. **Control Cues & Icon Substitution**:
   - Requirement R3 states: "tulisan tombol/cue tekan nantinya akan diganti dengan image icon oleh pengguna".
   - Control prompt cues (e.g. `[W]`, `[Space]`, `[A]`, `[D]`, `[Left Button]`, `[Right Buttons]`) are wrapped in brackets `[...]` and highlighted as single units.
   - When the user swaps these textual cues with TMPro sprite tags (e.g. `<sprite name="key_w">`) or icon graphics, the sentence syntax remains natural and spacing does not break.
4. **Button Text**:
   - Button text `CONTINUE` is concise, standard in Project-Rocket UI, and uppercase.
   - Per Requirement R1, font size should be upgraded from 20px to 30px with proportional button resizing.

---

## 3. Caveats

- **Animation Frames**: Both `Tutorial_BasicControls` and `Tutorial_CargoBox` currently have empty `animationFrames: []`. The UI shows a blank image or placeholder sprite if assigned. Spacing between illustration area and text must be maintained regardless of whether animation frames are present.
- **Single Prefab vs Scene Object**: Currently `TutorialPopupScreen` is embedded directly in `Game.unity` (not saved as a prefab variant in `Assets/_Project/Prefabs/UI/`). If Explorer 1 or Implementer decides to turn it into a prefab at `Assets/_Project/Prefabs/UI/TutorialPopupScreen.prefab`, the data and script bindings remain 100% identical.
- **Case Sensitivity**: Color tags in TMPro are case-insensitive, but adhering strictly to `<color=#FF2E8A>...</color>` matches PRD and SCOPE requirements.

---

## 4. Conclusion & Proposed Content

### 4.1 Proposed Content for `Assets/_Project/Data/Tutorials/Tutorial_BasicControls.asset`

```yaml
mechanicId: RocketControlsAndGoal
keyboardDescription: 'Goal: Land on the <color=#FF2E8A>Landing Zone</color> (Blue Pad).

  Controls: <color=#FF2E8A>[W]</color> / <color=#FF2E8A>[Space]</color> to <color=#FF2E8A>Thrust</color>. <color=#FF2E8A>[A]</color> / <color=#FF2E8A>[D]</color> to <color=#FF2E8A>Steer</color>.

  Warning: Protect the rocket <color=#FF2E8A>Tip</color> from impact!'
touchDescription: 'Goal: Land on the <color=#FF2E8A>Landing Zone</color> (Blue Pad).

  Controls: <color=#FF2E8A>[Left Button]</color> to <color=#FF2E8A>Thrust</color>. <color=#FF2E8A>[Right Buttons]</color> to <color=#FF2E8A>Steer</color>.

  Warning: Protect the rocket <color=#FF2E8A>Tip</color> from impact!'
```

#### Detailed Breakdown:
- **Objects highlighted**: `<color=#FF2E8A>Landing Zone</color>`, `<color=#FF2E8A>Tip</color>`
- **Controls highlighted**: `<color=#FF2E8A>[W]</color>`, `<color=#FF2E8A>[Space]</color>`, `<color=#FF2E8A>[A]</color>`, `<color=#FF2E8A>[D]</color>` (Keyboard) / `<color=#FF2E8A>[Left Button]</color>`, `<color=#FF2E8A>[Right Buttons]</color>` (Touch)
- **Key actions highlighted**: `<color=#FF2E8A>Thrust</color>`, `<color=#FF2E8A>Steer</color>`

---

### 4.2 Proposed Content for `Assets/_Project/Data/Tutorials/Tutorial_CargoBox.asset`

```yaml
mechanicId: CargoBoxAndSwitch
keyboardDescription: 'Approach the <color=#FF2E8A>Box</color> to attach the rope.

  Deliver the <color=#FF2E8A>Box</color> to the matching <color=#FF2E8A>Switch Pad</color> to open the <color=#FF2E8A>Door</color>!'
touchDescription: 'Approach the <color=#FF2E8A>Box</color> to attach the rope.

  Deliver the <color=#FF2E8A>Box</color> to the matching <color=#FF2E8A>Switch Pad</color> to open the <color=#FF2E8A>Door</color>!'
```

#### Detailed Breakdown:
- **Objects highlighted**: `<color=#FF2E8A>Box</color>`, `<color=#FF2E8A>Switch Pad</color>`, `<color=#FF2E8A>Door</color>`
- Identical for Keyboard and Touch since cargo hooking is proximity-triggered by rocket positioning.

---

### 4.3 Proposed Button Text & Configuration
- **Target Component**: Child `Text (TMP)` under `ConfirmButton`.
- **Text**: `CONTINUE`
- **Font Size**: `30px` (increased from 20px).
- **Font Asset**: `FredokaOne-Regular SDF.asset` (kept intact).
- **Alignment**: Middle Center (`HorizontalAlignment: Center`, `VerticalAlignment: Middle`).

---

## 5. Verification Method

1. **Unity Compilation Check**:
   - Run MCP tool `unity_get_compilation_errors` with `{ severity: "error" }`.
   - Expected output: `count: 0`.
2. **Text & Rich Text Inspection**:
   - Inspect YAML files:
     ```powershell
     Get-Content "Assets\_Project\Data\Tutorials\Tutorial_BasicControls.asset"
     Get-Content "Assets\_Project\Data\Tutorials\Tutorial_CargoBox.asset"
     ```
   - Verify that `<color=#FF2E8A>` tags and matching `</color>` tags are closed and properly escaped if needed.
3. **Runtime In-Game Verification**:
   - Open `Assets/_Project/Scenes/Game.unity`.
   - Enter Play mode or trigger Tutorial 1 (Level 1) and Tutorial 2 (Level 3).
   - Verify that:
     1. Text appears in English.
     2. Words inside `<color=#FF2E8A>...</color>` render in vivid red/magenta.
     3. Button displays `CONTINUE` at 30px font size.
     4. Closing tutorial via button click or Enter key works smoothly.
