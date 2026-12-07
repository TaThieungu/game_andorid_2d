# UI Asset Repair

Generated with the built-in image generation tool, using existing game art as references.

Saved assets:
- `Assets/Resources/Art/ui/dialog-panel-clean-v3.png`
- `Assets/Resources/Art/ui/wood-button-clean-v3.png`
- `Assets/Resources/Art/ui/speed-button-clean-v3.png`

Prompt specifications:

1. Dialog: One complete empty notification panel on genuine transparent background. Match the existing soft hand-painted wood grain, dark outlines, green leaves, turquoise gemstones and golden parchment. Remove internal buttons and vertical planks. Use uninterrupted parchment inside a continuous carved border and a wide blank title plaque. No text, icons, buttons, rectangular seams or patchwork.
2. Button: One standalone horizontal button matching the first middle button in the pause-panel reference. Carved golden-brown wood, green leaves and small cyan gemstones. Transparent outside the organic silhouette, blank unobstructed central wood. No text, background planks, surrounding panel or sliced seams.
3. Speed: One standalone blank rounded square wooden button matching the speed-control reference. Golden-brown wood grain, dark outlines, rounded beveled border and continuous blank center. Transparent exterior. No text, glyph, overlay patch, other buttons or scenery.

Implementation:
- Display the dialog and action button as complete textures, not stitched UV slices.
- Keep the title and body in separate safe areas.
- Pause text and hit targets use the same rectangles inside each painted button.
- Single-line labels explicitly disable wrapping; all labels have a clipping group.
- Cream text on wood; dark brown text on parchment.
- Speed uses a complete square face and one centered x1/x2 label.
- Sound icons are centered inside the painted disks; disabled state retains the red slash.

Verification screenshots are saved in `Builds/ui-fixed-*.png`; runtime logs use the matching filenames.
