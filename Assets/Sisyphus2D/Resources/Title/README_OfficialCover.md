# Official title screen (v0.8)

The formal title UI is implemented in `Runtime/Presentation/SisyTitleScreen.cs`
and integrated into the current scene through `SisyHUD`. No scene rebuild,
extra scene or third start layer is required.

## Add the supplied cover art

Copy the **original user-supplied artwork** to this exact location:

```text
Assets/Sisyphus2D/Resources/Title/OfficialCover.png
```

The original uploaded PNG is **1448 x 1086**. The code loads it at runtime via
`Resources.Load<Texture2D>("Title/OfficialCover")` and displays it as a
full-screen image using `ScaleMode.ScaleAndCrop`, preserving the original
proportions. No generated image or outside asset is substituted.

**Binary art note:** This GitHub coding connector can commit text but cannot
read/upload the uploaded PNG bytes directly. The accompanying
`OfficialTitleCover_UnityImport.zip` contains the unchanged image in exactly
the required directory. Unzip the archive into the root of your Unity
project; Unity will automatically import it. The title has a readable
dark-blue fallback if the image has not yet been imported.

## Menu flow

1. Boot existing game scene -> art-led title screen with exactly two
   clickable buttons **on the right side**:
   - START / スタート / 開始
   - SETTINGS / 設定 / 設定
2. Start -> existing mode selection (Test / Challenge).
3. Back (or Escape) in mode selection -> formal title cover.
4. Settings -> existing live-language settings; Back -> title.
5. After selecting a mode, gameplay is unchanged.

Only the formal title controls are right-aligned; the original mode
selection remains a separate panel. The image's bottom-left hero and cat
are not covered by menu buttons. Button positions are dynamically calculated
for landscape aspect ratios.

## Test plan

- Confirm the new image appears and is correctly cropped at 4:3, 16:9 and
  16:10 Game View resolutions.
- Verify two buttons are on the right side without covering the hero/cat.
- Press Start; confirm neither game mode has started before choosing one.
- Press Back and Escape; both should restore the title cover.
- Open Settings, switch three languages, return, start each mode.
- Verify no new gameplay physics, ability or cooldown behavior changes.
