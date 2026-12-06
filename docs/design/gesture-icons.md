# Gesture icons (vector alternative to emoji)

Icons for the recognition indicator (`REQ §8`: the indicator shows the last gesture as "icon
and name"), made as an alternative to emoji, plus file-type icons for the file explorer.

**Decision (2026-12-06):** the owner chose the **outline** variant (`Icon.<name>`). The filled
variant (`Icon.<name>.filled`) stays in the dictionary.

Files:

- `app/src/HandMouse.App/Assets/GestureIcons.axaml` — `ResourceDictionary` of `StreamGeometry`
  (generated).
- `docs/design/gesture-icons-preview.svg` — every icon at 24 px and 64 px, both variants, on a
  light and a dark background. Open it in a browser (generated).
- `docs/design/tools/make_gesture_icons.py` — the generator that writes both files above.

## Style

- 24×24 design grid, about 1.5–2 units of padding, rounded caps and joins.
- Single colour, even-odd fill. The colour comes from `Foreground`, so one geometry works in the
  light and the dark theme.
- Each path starts with `M0,0Z M24,24Z` — two empty contours that draw nothing. They pin the
  geometry bounds to the whole 24×24 grid. Without them `PathIcon`, which stretches its `Data`
  to fit, would scale every icon to its own bounds and the icons would get different sizes.

## Variants

| Key | Variant | Look |
|-----|---------|------|
| `Icon.<name>` | Outline (default) | 2-unit outlines; open, light look, close to Fluent/Lucide icons |
| `Icon.<name>.filled` | Filled | solid silhouettes; finger separations and other details are cut out as thin gaps; reads better at 16–24 px and from a distance |

Arrows, motion lines and dots are the same in both variants. `low_light` is the same in both
variants (its half-filled disc already carries the meaning). The note stems and beam of `audio`
are the same in both variants; only the note heads change (rings vs. solid).

## Icons

| Name | Shows |
|------|-------|
| `open_palm` | Open palm, fingers up, thumb to the side (pause) |
| `swipe_left` | Small open palm with an arrow to the left above it |
| `swipe_right` | Small open palm with an arrow to the right above it |
| `swipe_up` | Small open palm with an upward arrow beside it |
| `swipe_down` | Small open palm with a downward arrow beside it |
| `thumbs_up` | Fist with the thumb up and a sleeve cuff (like) |
| `thumbs_down` | The same, mirrored vertically (dislike) |
| `heart` | One-hand "finger heart": index finger straight up, thumb crossing over it, other fingers curled, a small heart next to the tips |
| `zoom` | Two hands forming an L-shaped frame (top-left and bottom-right corners) with a diagonal resize arrow inside |
| `camera_on` | Webcam: round head with a lens, on a stand |
| `camera_off` | The webcam crossed out |
| `hand_present` | Small open palm inside viewfinder corners (hand detected) |
| `low_light` | Dim sun: half-filled disc with dot rays |

### File types (file explorer)

Shown at 24 px in the list view and at about 56 px as a placeholder in the grid view when a
file has no thumbnail. Checked at both sizes.

| Name | Shows | Used for |
|------|-------|----------|
| `folder` | Folder with a tab and a front-flap line | folders |
| `document` | Page with a folded corner and three text lines | PDF, DOCX |
| `image` | Picture frame with a sun and mountains | images |
| `video` | Rounded rectangle with a play triangle (solid in the outline variant, cut out in the filled one) | video |
| `audio` | Two beamed music notes | audio |

## Usage

Merge the dictionary once (for example in `App.axaml`):

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceInclude Source="avares://HandMouse/Assets/GestureIcons.axaml" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

Then:

```xml
<PathIcon Data="{StaticResource Icon.thumbs_up}" Width="24" Height="24" />
<PathIcon Data="{StaticResource Icon.heart.filled}" Width="64" Height="64"
          Foreground="{DynamicResource SystemAccentColor}" />
```

From code, by protocol gesture name:

```csharp
var key = $"Icon.{gestureName}";            // or $"Icon.{gestureName}.filled"
if (Application.Current!.TryFindResource(key, out var res) && res is Geometry g)
{
    icon.Data = g;
}
```

Recommended sizes: 16–24 px in lists and status lines (prefer the filled variant at 16 px),
48–96 px in the overlay indicator.

## Regenerate

Do not edit the path data in `GestureIcons.axaml` by hand: change the shapes in
`docs/design/tools/make_gesture_icons.py` and run it from the repository root:

```
uv run --no-project --python 3.12 --with skia-python==144.1 python docs/design/tools/make_gesture_icons.py
```

It overwrites `app/src/HandMouse.App/Assets/GestureIcons.axaml` and
`docs/design/gesture-icons-preview.svg`. The script needs `skia-python` (Skia path operations;
there is no standard-library equivalent). `uv run --with` installs it into a temporary
environment, so nothing is added to the gesture-service project. The version is pinned: with
the same version, rerunning the script gives byte-identical files, so `git diff` after a run
shows only your real changes. Then open the preview and run `dotnet build` in `app/`.

## How the icons were made

The shapes are built from simple primitives (capsules for fingers, rounded rectangles, circles,
arrows) and converted to plain filled outlines with Skia path operations (union, difference,
stroke-to-path), so the result is one `Path` per icon without strokes. A shape drawn on top of
another (the thumb over the index finger in `heart`, the slash in `camera_off`) clears a 1-unit
gap around itself.

Checked: the dictionary compiles in a copy of `HandMouse.App` (0 warnings, 0 errors), loads via
`ResourceInclude` with `{StaticResource}`, and renders correctly in Avalonia 12 headless (Skia).
