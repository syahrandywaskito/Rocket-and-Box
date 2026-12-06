# Technical Investigation & Handoff Report: Visual Assets, Slicing & Integration

**Agent**: Explorer 3 (Visual Assets, Slicing & Integration Specialist)  
**Date**: 2026-11-05T04:46:00Z  
**Target Milestone**: Milestone 1 (Tutorial Popup UI Production Update)

---

## 1. Observation

### 1.1 Sprite Assets & Texture Importer Settings (.meta)
Direct inspection of `.meta` files reveals:
1. `Assets/_Project/Art/UI/MainMenuButtonFrame_Solid.png.meta`:
   - Texture GUID: `9104e55f02fc9e34a8df7fe813091c3c`
   - Sprite Mode: `2` (Multiple)
   - Sub-asset Name: `MainMenuButtonFrame_Solid_0`
   - Sub-asset FileID: `-7603229048393052410`
   - Native Dimensions: `1111 x 1144` px
   - `spritePixelsToUnits`: `500`
   - 9-Slice Border in `.meta` (lines 140):
     ```yaml
     border: {x: 270, y: 298, z: 272, w: 296}
     ```
     (Left: 270 px, Bottom: 298 px, Right: 272 px, Top: 296 px).

2. `Assets/_Project/Art/UI/PlayButton_Solid.png.meta`:
   - Texture GUID: `7ff9eff1da78d664db2fd4fedad248a3`
   - Sprite Mode: `2` (Multiple)
   - Sub-asset Name: `PlayButton_Solid_0`
   - Sub-asset FileID: `-2187244270484952402`
   - Native Dimensions: `529 x 571` px
   - `spritePixelsToUnits`: `500`
   - 9-Slice Border in `.meta` (lines 140):
     ```yaml
     border: {x: 153, y: 210, z: 147, w: 151}
     ```
     (Left: 153 px, Bottom: 210 px, Right: 147 px, Top: 151 px).

3. `Assets/_Project/Art/UI/PlayButton_Solid_Pressed.png.meta`:
   - Texture GUID: `80226bab017f30a478d23c29cb35acd8`
   - Sprite Mode: `2` (Multiple)
   - Sub-asset FileID: `92493840283066462`
   - Native Dimensions: `529 x 534` px
   - `spritePixelsToUnits`: `500`
   - 9-Slice Border in `.meta`:
     ```yaml
     border: {x: 144, y: 176, z: 157, w: 153}
     ```

### 1.2 Reference Production UI Implementations
Direct inspection of `Assets/_Project/Prefabs/UI/PauseMenuScreen.prefab` and `SettingsScreen.prefab`:
- **Panel Frame Image** (`PauseMenuScreen.prefab` lines 852–861 & `SettingsScreen.prefab` lines 1180–1189):
  - `m_Sprite: {fileID: -7603229048393052410, guid: 9104e55f02fc9e34a8df7fe813091c3c, type: 3}`
  - `m_Type: 1` (`Image.Type.Sliced`)
  - `m_Color: {r: 1, g: 1, b: 1, a: 1}` (`Color.white`)
  - `m_PixelsPerUnitMultiplier: 1`
  - Dimensions: `{x: 580, y: 400}`
- **Button Image** (`PauseMenuScreen.prefab` lines 202–219):
  - `m_Sprite: {fileID: -2187244270484952402, guid: 7ff9eff1da78d664db2fd4fedad248a3, type: 3}`
  - `m_Type: 1` (`Image.Type.Sliced`)
  - `m_Color: {r: 1, g: 1, b: 1, a: 1}` (`Color.white`)
  - Dimensions: `{x: 284, y: 78}`
  - Pressed Sprite: `{fileID: 92493840283066462, guid: 80226bab017f30a478d23c29cb35acd8, type: 3}`
- **Project Standard Text Color on Solid Panels & Buttons**:
  - `m_fontColor: {r: 0.078431375, g: 0.039215688, b: 0.20392159, a: 1}` (`#140A34`, uint `4281600532`)
  - Observed across all text in `PauseMenuScreen` (lines 78, 485, 623, 963, 1539, 1712, 2016, 2779), `SettingsScreen` (lines 79, 398, 1502, 1678), and `MainMenu.unity` (lines 13980, 14360, 21202).

### 1.3 Tutorial Popup Current State in `Assets/_Project/Scenes/Game.unity`
`TutorialPopupScreen` is currently an instantiated scene object in `Assets/_Project/Scenes/Game.unity` under `UICanvas` (ID `1706495892`):
- Canvas Scaler: `ReferenceResolution = {x: 1280, y: 720}`, `ScreenMatchMode = Expand`, `ReferencePixelsPerUnit = 100`.
- `DialogPanel` (ID `2300000020`):
  - `m_SizeDelta: {x: 720, y: 520}`
  - `m_Sprite: {fileID: 10905, guid: 0000000000000000f000000000000000, type: 0}` (Unity default generic sprite)
  - `m_Color: {r: 0.12, g: 0.15, b: 0.22, a: 0.96}` (Dark blue tint)
  - `m_Type: 1`
- `AnimationDisplay` (ID `2300000030`):
  - `AnchoredPosition: {x: 0, y: 85}`, `m_SizeDelta: {x: 420, y: 260}`
  - Top = `+215`, Bottom = `-45`
- `DescriptionText` (ID `2300000040`):
  - `AnchoredPosition: {x: 0, y: -90}`, `m_SizeDelta: {x: 640, y: 90}`
  - Top = `-45`, Bottom = `-135`
  - **Spacing Flaw**: Bottom of AnimationDisplay is at `-45` and Top of DescriptionText is at `-45` -> **Zero pixels spacing (0 px gap)**!
  - Font: `FredokaOne-Regular SDF` (`guid: f80ce3a17e5119042a7791925dfb9aab`)
  - `m_fontSize: 22`
  - `m_fontColor: {r: 0.9, g: 0.92, b: 0.95, a: 1}` (Light near-white)
  - `m_overrideHtmlColors: 0`
  - `m_isRichText: 1`
- `ConfirmButton` (ID `2300000050`):
  - `AnchoredPosition: {x: 0, y: -195}`, `m_SizeDelta: {x: 200, y: 50}`
  - `m_Sprite: {fileID: 10905, ...}` (Default sprite)
  - `m_Color: {r: 0.18, g: 0.5, b: 0.8, a: 1}` (Blue tint)
  - `Text (TMP)` child: `m_fontSize: 20`, `m_fontColor: {r: 1, g: 1, b: 1, a: 1}`, `m_text: CONTINUE`

### 1.4 Tutorial Data ScriptableObjects
Direct inspection of `Assets/_Project/Data/Tutorials/`:
- `Tutorial_BasicControls.asset`: Currently Indonesian text for keyboard and touch.
- `Tutorial_CargoBox.asset`: Currently Indonesian text for keyboard and touch.

### 1.5 Unity Compilation State
Tool `unity_get_compilation_errors` executed:
- Count: 0 errors
- Unity Version: 6000.6.0f1

---

## 2. Logic Chain

1. **Sprite Slicing Mechanism**:
   - Canvas `referencePixelsPerUnit` is 100.
   - Sprites `MainMenuButtonFrame_Solid` and `PlayButton_Solid` have `spritePixelsToUnits = 500`.
   - Scale factor in UGUI sliced rendering = `100 / 500 = 0.2`.
   - `MainMenuButtonFrame_Solid` border `{270, 298, 272, 296}` scales to:
     - Horizontal borders: `270 * 0.2 = 54 px` (Left), `272 * 0.2 = 54.4 px` (Right) -> Total horizontal frame border = `108.4 px`.
     - Vertical borders: `296 * 0.2 = 59.2 px` (Top), `298 * 0.2 = 59.6 px` (Bottom) -> Total vertical frame border = `118.8 px`.
   - `PlayButton_Solid` border `{153, 210, 147, 151}` scales to:
     - Horizontal borders: `153 * 0.2 = 30.6 px` (Left), `147 * 0.2 = 29.4 px` (Right) -> Total = `60 px`.
     - Vertical borders: `151 * 0.2 = 30.2 px` (Top), `210 * 0.2 = 42.0 px` (Bottom) -> Total = `72.2 px`.
   - **Conclusion on Slicing**: Both sprites already have proper 9-slice borders saved in their `.meta` files. No texture re-import or border editing is needed in the `.meta`. Sliced mode (`Image.Type = 1`) works immediately without distortion.

2. **Button Proportions for 30px Font (R1)**:
   - Font size 30px requires sufficient height and width.
   - The vertical 9-slice border of `PlayButton_Solid` is `72.2 px` (30.2 top + 42.0 bottom due to the 3D perspective bottom drop shadow).
   - If button height were only 50 px (current), it would be less than 72.2 px, severely squishing the top and bottom borders.
   - To accommodate a 30px font and avoid border distortion, the button height must be at least `76 - 80 px` (standard `78 px` as in `PauseMenuScreen`).
   - "CONTINUE" text at 30px font width is ~160 px. Adding the 60 px horizontal border + 60 px padding gives `280 px` width.
   - Therefore, the proportional button size for 30px font is `{x: 280, y: 78}`.
   - Because the bottom shadow (42 px) is 12 px taller than the top border (30.2 px), button text must have an anchored position offset of `y: -6` to `-8 px` to be optically centered on the button face.

3. **Color Rendering & Contrast (R1, R3)**:
   - `DialogPanel` and `ConfirmButton` currently have dark blue / blue tints on generic sprites. When switching to illustrated cartoon sprites `MainMenuButtonFrame_Solid` and `PlayButton_Solid`, keeping these color tints would ruin the asset artwork. Both Image components MUST have `color: {r: 1, g: 1, b: 1, a: 1}` (`Color.white`).
   - `MainMenuButtonFrame_Solid` is a light/cream illustrated panel. Current `DescriptionText` is white/light-gray `{0.9, 0.92, 0.95, 1}`. If kept light, it will have almost zero contrast against the new light solid frame.
   - Project standard font color `#140A34` (`{r: 0.078431375, g: 0.039215688, b: 0.20392159, a: 1}`, uint `4281600532`) provides optimal readability and consistency for both `DescriptionText` and `ConfirmButton` text.
   - TMPro rich text `<color=#FF2E8A>keyword</color>`: Because `m_overrideHtmlColors: 0` is set on `DescriptionText`, TMPro will render the highlighted text in vivid `#FF2E8A` (bright magenta-red) with sharp contrast against `#140A34` body text and the cream panel.

4. **Widened Panel Dimensions & Layout Spacing (R1, R2)**:
   - Previous panel size: `720 x 520`.
   - Widening requirement: `DialogPanel` width increased to **`860 px`** (height `520 px` or `540 px`).
   - Inner usable width: `860 - 108 = 752 px`.
   - `DescriptionText` width increased from `640 px` to **`740 px`** (AnchoredPosition `x: 0`, size `{x: 740, y: 85}`).
   - To eliminate the 0 px overlap bug between `AnimationDisplay` and `DescriptionText`:
     - `AnimationDisplay`: size `{x: 440, y: 220}`, pos `{x: 0, y: 100}` (Top: +210, Bottom: -10).
     - **Gap: 20 px clean spacing**.
     - `DescriptionText`: size `{x: 740, y: 85}`, pos `{x: 0, y: -72.5}` (Top: -30, Bottom: -115).
     - **Gap: 20 px clean spacing**.
     - `ConfirmButton`: size `{x: 280, y: 78}`, pos `{x: 0, y: -174}` (Top: -135, Bottom: -213).
     - Bottom margin to panel border (-260): `47 px` (well clear of the 60px bottom frame).
   - This cleanly fulfills R1 (widened panel, 30px font proportional button) and R2 (proper spacing/padding between image illustration and text).

---

## 3. Caveats

- **No Caveats Regarding Sprites**: Both `MainMenuButtonFrame_Solid.png.meta` and `PlayButton_Solid.png.meta` already have fully defined 9-slice borders. No texture modification is needed.
- **Scene-Level vs Prefab-Level**: `TutorialPopupScreen` is currently only instantiated in `Assets/_Project/Scenes/Game.unity`. An implementer can update `Game.unity` directly and/or extract it to `Assets/_Project/Prefabs/UI/TutorialPopupScreen.prefab` for cleaner architecture, but `Game.unity` must retain the valid reference.

---

## 4. Conclusion & Technical Recommendations

### 4.1 Asset References Table
| Target Element | Property | Exact Value | Note |
|---|---|---|---|
| `DialogPanel` (Image) | `m_Sprite` | `{fileID: -7603229048393052410, guid: 9104e55f02fc9e34a8df7fe813091c3c, type: 3}` | `MainMenuButtonFrame_Solid_0` |
| `DialogPanel` (Image) | `m_Type` | `1` (`Sliced`) | Required for 9-slicing |
| `DialogPanel` (Image) | `m_Color` | `{r: 1, g: 1, b: 1, a: 1}` (`#FFFFFF`) | Remove previous dark blue tint |
| `DialogPanel` (RectTransform) | `m_SizeDelta` | `{x: 860, y: 520}` (or `{x: 860, y: 540}`) | Widened from 720 |
| `ConfirmButton` (Image) | `m_Sprite` | `{fileID: -2187244270484952402, guid: 7ff9eff1da78d664db2fd4fedad248a3, type: 3}` | `PlayButton_Solid_0` |
| `ConfirmButton` (Image) | `m_Type` | `1` (`Sliced`) | Required for 9-slicing |
| `ConfirmButton` (Image) | `m_Color` | `{r: 1, g: 1, b: 1, a: 1}` (`#FFFFFF`) | Remove previous blue tint |
| `ConfirmButton` (Button) | `m_Transition` | `2` (`SpriteSwap`) or `1` (`ColorTint`) | If SpriteSwap, pressed: `{fileID: 92493840283066462, guid: 80226bab017f30a478d23c29cb35acd8, type: 3}` |
| `ConfirmButton` (RectTransform) | `m_SizeDelta` | `{x: 280, y: 78}` | Proportional to 30px font |
| `ConfirmButton/Text (TMP)` | `m_fontAsset` | `{fileID: 11400000, guid: f80ce3a17e5119042a7791925dfb9aab, type: 2}` | `FredokaOne-Regular SDF` |
| `ConfirmButton/Text (TMP)` | `m_fontSize` | `30` | As required in R1 |
| `ConfirmButton/Text (TMP)` | `m_fontStyle` | `1` (`Bold`) | Production UI standard |
| `ConfirmButton/Text (TMP)` | `m_fontColor` | `{r: 0.078431375, g: 0.039215688, b: 0.20392159, a: 1}` (`#140A34`) | High contrast on yellow button |
| `ConfirmButton/Text (TMP)` | `m_AnchoredPosition` | `{x: 0, y: -6}` | Optical vertical centering |
| `ConfirmButton/Text (TMP)` | `m_text` | `CONTINUE` | Clean English text |
| `DescriptionText` (TMP) | `m_fontSize` | `22` | Legible body size |
| `DescriptionText` (TMP) | `m_fontColor` | `{r: 0.078431375, g: 0.039215688, b: 0.20392159, a: 1}` (`#140A34`) | High contrast on cream panel |
| `DescriptionText` (TMP) | `m_overrideHtmlColors` | `0` (`false`) | Required so `<color>` tags apply |
| `DescriptionText` (TMP) | `m_isRichText` | `1` (`true`) | Enables TMPro rich text |

### 4.2 Exact Layout Geometry (Addresses R1 & R2)
- **DialogPanel**: `Size = (860, 520)`, Pos `(0, 0)`
- **AnimationDisplay**: `Size = (440, 220)`, Pos `(0, 100)` -> Top: `+210`, Bottom: `-10`
- **Gap 1 (Illustration to Text)**: **`20 px`** clean padding (Fixes 0px overlap)
- **DescriptionText**: `Size = (740, 85)`, Pos `(0, -72.5)` -> Top: `-30`, Bottom: `-115`
- **Gap 2 (Text to Button)**: **`20 px`** clean padding
- **ConfirmButton**: `Size = (280, 78)`, Pos `(0, -174)` -> Top: `-135`, Bottom: `-213`
- **Bottom Margin to Frame Edge**: `47 px` (safe above bottom frame)

### 4.3 English Localization & TMPro Tag Specifications (R3)
Update `Assets/_Project/Data/Tutorials/`:

1. `Tutorial_BasicControls.asset`:
   - `keyboardDescription`:
     ```yaml
     keyboardDescription: 'Objective: Land on the <color=#FF2E8A>Landing Zone</color> (Blue Pad).

       Controls: <color=#FF2E8A>[W]</color> / <color=#FF2E8A>[Space]</color> to Thrust. <color=#FF2E8A>[A]</color> / <color=#FF2E8A>[D]</color> to Steer.

       Warning: Protect the rocket''s <color=#FF2E8A>Tip</color> from impact!'
     ```
   - `touchDescription`:
     ```yaml
     touchDescription: 'Objective: Land on the <color=#FF2E8A>Landing Zone</color> (Blue Pad).

       Controls: <color=#FF2E8A>Left Button</color> to Thrust. <color=#FF2E8A>Right Button</color> to Steer.

       Warning: Protect the rocket''s <color=#FF2E8A>Tip</color> from impact!'
     ```

2. `Tutorial_CargoBox.asset`:
   - `keyboardDescription`:
     ```yaml
     keyboardDescription: 'Approach the <color=#FF2E8A>Cargo Box</color> to attach the rope.

       Carry and place the Box onto the matching color <color=#FF2E8A>Switch Pad</color> to unlock the <color=#FF2E8A>Door</color>!'
     ```
   - `touchDescription`:
     ```yaml
     touchDescription: 'Approach the <color=#FF2E8A>Cargo Box</color> to attach the rope.

       Carry and place the Box onto the matching color <color=#FF2E8A>Switch Pad</color> to unlock the <color=#FF2E8A>Door</color>!'
     ```

---

## 5. Verification Method

1. **Unity Compilation Check**:
   - Call `unity_get_compilation_errors` via MCP to ensure 0 compilation errors.
2. **Inspector & YAML Verification**:
   - Verify `Assets/_Project/Scenes/Game.unity`:
     - `DialogPanel` Image sprite is `{fileID: -7603229048393052410, guid: 9104e55f02fc9e34a8df7fe813091c3c, type: 3}`, Type is `1`, Color is `(1,1,1,1)`.
     - `ConfirmButton` Image sprite is `{fileID: -2187244270484952402, guid: 7ff9eff1da78d664db2fd4fedad248a3, type: 3}`, Type is `1`, Color is `(1,1,1,1)`.
     - `ConfirmButton` RectTransform size is `(280, 78)`.
     - `ConfirmButton/Text (TMP)` font size is `30`, text is `CONTINUE`.
     - Spacing between bottom of `AnimationDisplay` and top of `DescriptionText` is `>= 20 px`.
3. **Tutorial Data Verification**:
   - Inspect `Assets/_Project/Data/Tutorials/Tutorial_BasicControls.asset` and `Tutorial_CargoBox.asset` to confirm English text containing `<color=#FF2E8A>` tags.
4. **Invalidation Conditions**:
   - Any missing sprite references (missing fileIDs) in `Game.unity`.
   - Text overlapping the illustration.
   - White text on cream panel or yellow button resulting in low contrast.
