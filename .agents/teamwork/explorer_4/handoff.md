# Technical Investigation & Handoff Report: PC Button Icons & TMPro Sprite Integration

**Agent**: Explorer 4 (PC Button Icons & TMPro Sprite Specialist)  
**Date**: 2026-11-05T05:00:00Z  
**Working Directory**: `E:\Unity Project\Project-Rocket\.agents\teamwork\explorer_4\`  
**Scope Reference**: `E:\Unity Project\Project-Rocket\.agents\teamwork\orchestrator_1\SCOPE.md` Feature 6  

---

## 1. Observation

### 1.1 Icon Assets in `Assets/_Project/Art/Icon/`
Direct inspection of files and their `.meta` files:
1. `Assets/_Project/Art/Icon/IconButton_W.png`
   - GUID: `ed32dfd18066e7c4887a78766290a372`
   - Dimensions: `391 x 416` px
   - `textureType: 8` (Sprite 2D and UI)
   - `spriteMode: 2` (Multiple)
   - Sub-sprite: `name: IconButton_W_0`, `internalID: 1979331404140277259`, `rect: {x: 0, y: 0, width: 391, height: 416}`
2. `Assets/_Project/Art/Icon/IconButton_A.png`
   - GUID: `85485278f16f8974eb2c0d64111ba42b`
   - Dimensions: `391 x 416` px
   - `textureType: 8`, `spriteMode: 2`
   - Sub-sprite: `name: IconButton_A_0`, `internalID: -1056349803060244029`
3. `Assets/_Project/Art/Icon/IconButton_D.png`
   - GUID: `3f177d7738128334d8e9fd122546e34f`
   - Dimensions: `391 x 416` px
   - `textureType: 8`, `spriteMode: 2`
   - Sub-sprite: `name: IconButton_D_0`, `internalID: -6964593138344023591`
4. `Assets/_Project/Art/Icon/IconButton_ArrowUp.png`
   - GUID: `bbf66817dd0a91e4b80b11aced32aed2`
   - Dimensions: `391 x 416` px
   - `textureType: 8`, `spriteMode: 2`
   - Sub-sprite: `name: IconButton_ArrowUp_0`, `internalID: 8218376248062480294`
5. `Assets/_Project/Art/Icon/IconButton_ArrowLeft.png`
   - GUID: `40fd4359b96e5554c929ac2e43336c73`
   - Dimensions: `391 x 416` px
   - `textureType: 8`, `spriteMode: 2`
   - Sub-sprite: `name: IconButton_ArrowLeft_0`, `internalID: -1933835584892418896`
6. `Assets/_Project/Art/Icon/IconButton_ArrowRight.png`
   - GUID: `f3483729d2a150f45a1a9489a9957ff3`
   - Dimensions: `391 x 416` px
   - `textureType: 8`, `spriteMode: 2`
   - Sub-sprite: `name: IconButton_ArrowRight_0`, `internalID: -6910470958256339424`

*Key Note*: All 6 icon textures are already imported as `textureType: 8` (Sprite). However, each sub-sprite in the `.meta` has a `_0` suffix (e.g. `IconButton_W_0`).

### 1.2 TMPro Sprite Asset State in Project
1. Search across entire `Assets/` and `Packages/` for `TMP_SpriteAsset`:
   - Found: **0** existing `TMP_SpriteAsset` assets.
2. `Assets/TextMesh Pro/Resources/TMP Settings.asset`:
   - Line 39: `m_defaultSpriteAsset: {fileID: 11400000, guid: c41005c129ba4d66911b75229fd70b45, type: 2}`
   - At runtime, `TMPro.TMP_Settings.defaultSpriteAsset` is **null** because GUID `c41005c129ba4d66911b75229fd70b45` does not exist in the project.
   - Line 40: `m_defaultSpriteAssetPath: Sprite Assets/`.
3. `DescriptionText` component in `Assets/_Project/Scenes/Game.unity` (lines 3808–3943):
   - Line 3893: `m_spriteAsset: {fileID: 0}` (None assigned).
   - Line 3925: `m_isRichText: 1`.
   - Line 3895: `m_overrideHtmlColors: 0`.

### 1.3 Tutorial UI Architecture & Input Bindings
1. `Assets/_Project/Scripts/Presentation/UI/TutorialPopupScreen.cs`:
   - Line 135: `descriptionText.text = currentTutorial.GetDescription(currentScheme);`.
   - No dedicated image/cue GameObjects exist on `TutorialPopupScreen`. The sole mechanism for showing tutorial descriptions and cues is `descriptionText` (`TextMeshProUGUI`).
2. `Assets/_Project/Scripts/App/Input/KeyboardInputSource.cs`:
   - Lines 23-25:
     ```csharp
     bool isThrustPressed = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed || keyboard.spaceKey.isPressed;
     bool isLeftPressed = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
     bool isRightPressed = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
     ```
   - Thrust: `W` or `Up Arrow` (or Space).
   - Steer Left: `A` or `Left Arrow`.
   - Steer Right: `D` or `Right Arrow`.
   - This matches 1:1 with the 6 icon buttons provided by the user.

---

## 2. Logic Chain

1. **Inline TMPro Sprite Tags vs Dedicated UI Image GameObjects**:
   - *Observation*: `TutorialPopupScreen.cs` contains only `popupContainer`, `animationDisplay`, `descriptionText`, and `confirmButton`. No cue icon slots exist in the script or in `Game.unity`.
   - *Reasoning*: Implementing dedicated UI Image slots would require modifying C# scripts (`TutorialPopupScreen.cs`, `TutorialData.cs`), breaking separation of concerns and requiring scene rewiring. Using TMPro `<sprite name="...">` tags inside `DescriptionText` works immediately without changing any C# scripts.

2. **Single Atlas Texture vs Loose Fallback Sprite Assets**:
   - *Observation*: `TMP_SpriteAsset.cs` (line 46) defines `Texture spriteSheet` and a single `Material material` with the `TextMeshPro/Sprite` shader. In `TMP_Text.cs` (lines 8393, 8383-8415), when TMP renders sprites from fallback sprite assets (separate textures), it creates additional `TMP_SubMeshUI` child objects with separate materials and extra draw calls.
   - *Reasoning*:
     - *Approach 1 (Single Atlas Texture - Recommended)*: Packing the 6 icon textures into `PCButtonIcons_Atlas.png` allows creating a single `TMP_SpriteAsset` (`PCButtonIcons_Atlas.asset` or `PCButtonIcons.asset`). All 6 icons share 1 texture and 1 material. Zero extra sub-meshes are generated, yielding optimal rendering performance and zero asset maintenance friction.
     - *Approach 2 (Loose Fallback Assets)*: Generating 6 separate `TMP_SpriteAsset`s and chaining them via `fallbackSpriteAssets` works, but creates 6 assets, 6 textures, and multiple runtime sub-meshes.
     - *Decision*: Approach 1 is the primary recommended route. Approach 2 is documented as a zero-new-texture alternative.

3. **Sprite Naming & Tag Consistency**:
   - *Observation*: When imported as Sprite Multiple, Unity appended `_0` to the sprite names (`IconButton_W_0`).
   - *Reasoning*: In the atlas or `.meta`, naming the sprite slices without the `_0` suffix (`IconButton_W`, `IconButton_A`, `IconButton_D`, `IconButton_ArrowUp`, `IconButton_ArrowLeft`, `IconButton_ArrowRight`) makes the TMPro tags clean and human-readable: `<sprite name="IconButton_W">`.

4. **Integration with `Game.unity` and `TMP Settings.asset`**:
   - *Observation*: `DescriptionText.m_spriteAsset` is `{fileID: 0}`, and `TMP_Settings.defaultSpriteAsset` is null.
   - *Reasoning*: Assigning `PCButtonIcons_Atlas.asset` directly to `DescriptionText.m_spriteAsset` ensures the tutorial popup text immediately resolves the sprites. Additionally, assigning it to `m_defaultSpriteAsset` in `Assets/TextMesh Pro/Resources/TMP Settings.asset` ensures global fallback across any UI text in the project.

5. **Wording & Formatting for `Tutorial_BasicControls.asset`**:
   - *Observation*: `KeyboardInputSource.cs` binds `W` / `Up` to Thrust, and `A` / `D` / `Left` / `Right` to Steer.
   - *Reasoning*: Presenting WASD and Arrow Keys in `keyboardDescription` provides complete instruction for PC players:
     `Controls: <sprite name="IconButton_W"> / <sprite name="IconButton_ArrowUp"> to <color=#FF2E8A>Thrust</color>. <sprite name="IconButton_A"> / <sprite name="IconButton_D"> or <sprite name="IconButton_ArrowLeft"> / <sprite name="IconButton_ArrowRight"> to <color=#FF2E8A>Steer</color>.`

---

## 3. Recommended Implementation Plan for Worker 1

### 3.1 Step 1: Build Atlas Texture & `TMP_SpriteAsset` via C# Automation

Worker 1 can execute the following snippet via `unity_execute_code` (or in an Editor script):

```csharp
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using TMPro.EditorUtilities;

public static class PCButtonIconAtlasBuilder
{
    public static void Execute()
    {
        string[] iconNames = {
            "IconButton_W",
            "IconButton_A",
            "IconButton_D",
            "IconButton_ArrowUp",
            "IconButton_ArrowLeft",
            "IconButton_ArrowRight"
        };

        string iconDir = "Assets/_Project/Art/Icon/";
        List<Texture2D> textures = new List<Texture2D>();
        foreach (string name in iconNames)
        {
            byte[] bytes = File.ReadAllBytes(iconDir + name + ".png");
            Texture2D tex = new Texture2D(2, 2);
            tex.LoadImage(bytes);
            tex.name = name;
            textures.Add(tex);
        }

        Texture2D atlas = new Texture2D(1024, 1024, TextureFormat.RGBA32, false);
        Rect[] uvRects = atlas.PackTextures(textures.ToArray(), 8, 2048);

        string atlasPath = iconDir + "PCButtonIcons_Atlas.png";
        File.WriteAllBytes(atlasPath, atlas.EncodeToPNG());
        AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(atlasPath) as TextureImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        List<SpriteMetaData> metaList = new List<SpriteMetaData>();
        for (int i = 0; i < uvRects.Length; i++)
        {
            SpriteMetaData meta = new SpriteMetaData();
            meta.name = iconNames[i];
            meta.rect = new Rect(
                uvRects[i].x * atlas.width,
                uvRects[i].y * atlas.height,
                uvRects[i].width * atlas.width,
                uvRects[i].height * atlas.height
            );
            meta.alignment = (int)SpriteAlignment.Center;
            meta.pivot = new Vector2(0.5f, 0.5f);
            metaList.Add(meta);
        }

        importer.spritesheet = metaList.ToArray();
        AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceUpdate);

        // Generate TMP_SpriteAsset from atlas
        Texture2D loadedAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);
        var createMethod = typeof(TMP_SpriteAssetMenu).GetMethod("CreateSpriteAssetFromSelectedObject", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        createMethod.Invoke(null, new object[] { loadedAtlas });
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
```

*Generated Asset Path*: `Assets/_Project/Art/Icon/PCButtonIcons_Atlas.asset` (Type: `TMP_SpriteAsset`).

### 3.2 Step 2: Wire `TMP_SpriteAsset` in `Game.unity` and `TMP Settings.asset`

1. In `Assets/_Project/Scenes/Game.unity`:
   - Target component: `DescriptionText` (`TextMeshProUGUI`, fileID `2300000043`, line 3893).
   - Change:
     ```yaml
     m_spriteAsset: {fileID: 11400000, guid: <PCButtonIcons_Atlas_GUID>, type: 2}
     ```
2. In `Assets/TextMesh Pro/Resources/TMP Settings.asset`:
   - Line 39:
     ```yaml
     m_defaultSpriteAsset: {fileID: 11400000, guid: <PCButtonIcons_Atlas_GUID>, type: 2}
     ```

### 3.3 Step 3: Update `Tutorial_BasicControls.asset`

Target File: `Assets/_Project/Data/Tutorials/Tutorial_BasicControls.asset`

```yaml
mechanicId: RocketControlsAndGoal
keyboardDescription: 'Goal: Land on the <color=#FF2E8A>Landing Zone</color> (Blue Pad).

  Controls: <sprite name="IconButton_W"> / <sprite name="IconButton_ArrowUp"> to <color=#FF2E8A>Thrust</color>. <sprite name="IconButton_A"> / <sprite name="IconButton_D"> or <sprite name="IconButton_ArrowLeft"> / <sprite name="IconButton_ArrowRight"> to <color=#FF2E8A>Steer</color>.

  Warning: Protect the rocket <color=#FF2E8A>Tip</color> from impact!'
touchDescription: 'Goal: Land on the <color=#FF2E8A>Landing Zone</color> (Blue Pad).

  Controls: <color=#FF2E8A>[Left Button]</color> to <color=#FF2E8A>Thrust</color>. <color=#FF2E8A>[Right Buttons]</color> to <color=#FF2E8A>Steer</color>.

  Warning: Protect the rocket <color=#FF2E8A>Tip</color> from impact!'
```

---

## 4. Caveats

1. **Sprite Sizing in Inline Text**: At font size 22px (`DescriptionText`), inline sprites automatically scale to the font's line height (~26px), rendering sharply. If the designer desires slightly larger icons, the tag can use `<sprite name="IconButton_W" scale=1.2>` or `TMP_SpriteCharacter.scale = 1.2f`.
2. **Space Key Omission**: While Space is an alternate thrust key in `KeyboardInputSource.cs`, no spacebar icon was provided in `Assets/_Project/Art/Icon/`. Displaying `W` and `Arrow Up` covers the primary thrust buttons cleanly.
3. **Tutorial_CargoBox Scope**: `Tutorial_CargoBox.asset` only teaches the cargo latching and color-matching mechanic, which is proximity-triggered by rocket movement. It does not re-explain rocket steering, so button icons are neither needed nor expected in `Tutorial_CargoBox.asset`.

---

## 5. Conclusion

1. The 6 button icons in `Assets/_Project/Art/Icon/` are already imported as Sprites (`textureType: 8`).
2. TextMesh Pro currently has no active sprite assets in the project; `TMP Settings.asset` references a missing GUID.
3. Tutorial popup has no separate icon Image components; it relies entirely on TMPro rich text in `DescriptionText`.
4. Generating `PCButtonIcons_Atlas.png` + `PCButtonIcons_Atlas.asset` combines all 6 icons into a single, high-performance `TMP_SpriteAsset`.
5. Wiring `PCButtonIcons_Atlas.asset` to `DescriptionText.m_spriteAsset` and updating `Tutorial_BasicControls.asset` completely resolves Feature 6 with zero C# script changes and 100% backward compatibility.

---

## 6. Verification Method

1. **Asset Creation Verification**:
   Inspect `Assets/_Project/Art/Icon/PCButtonIcons_Atlas.asset` using `view_file` or Unity MCP. Verify that `spriteCharacterTable` contains 6 entries: `IconButton_W`, `IconButton_A`, `IconButton_D`, `IconButton_ArrowUp`, `IconButton_ArrowLeft`, `IconButton_ArrowRight`.
2. **Unity Compilation Check**:
   Call MCP tool `unity_get_compilation_errors` with `{ severity: "error" }`. Result must be `count: 0`.
3. **Scene YAML Verification**:
   Check line 3893 of `Assets/_Project/Scenes/Game.unity` to verify `m_spriteAsset` references `PCButtonIcons_Atlas.asset`.
4. **Data Verification**:
   Verify `Assets/_Project/Data/Tutorials/Tutorial_BasicControls.asset` contains the proposed `keyboardDescription` with `<sprite name="...">` tags and `<color=#FF2E8A>` tags.
5. **Runtime In-Game Verification**:
   In Unity Editor, load Level 1 in `Assets/_Project/Scenes/Game.unity`, trigger the tutorial popup, and visually confirm that the button icons render inline, crisp and properly aligned with the English text.
