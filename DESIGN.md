---
colors:
  brand-ink: "#14213D"
  brand-cyan: "#4CC9F0"
  brand-white: "#FFFFFF"
  light:
    accent: "#1D5FBF"
    border: "#D6D6D6"
    muted-text: "#616161"
    warning: "#9D5D00"
    error: "#C42B1C"
    stage: "#E8E8E8"
    card: "#FFFFFF"
  dark:
    accent: "#7CC4FF"
    border: "#404040"
    muted-text: "#A6A6A6"
    warning: "#C77700"
    error: "#E0493E"
    stage: "#141414"
    card: "#2B2B2B"
spacing: { extra-small: 2px, small: 4px, medium: 8px, large: 12px, extra-large: 24px }
font-size: { small: 11px, normal: 12px, heading: 18px, title: 28px }
radius: { card: 4px, pill: 9px }
---

# AxView design

## Logo

The logo is the axis monogram. The right leg of the A is also the first stroke of the x.
The second stroke of the x has another color.

- [icon.svg](docs/images/icon.svg): the app icon, on the ink tile. The A is white and the second stroke is cyan. Use it at 16 px and larger.
- [mark-light.svg](docs/images/mark-light.svg) and [mark-dark.svg](docs/images/mark-dark.svg): the mark without the tile, for a light and a dark background. The A is ink on light and white on dark. The second stroke has the accent color of the chrome, because cyan is too light on white.
- Write the name as `AxView`.

`src/Protocol/AppIcon.cs` draws the same geometry for the windows. Change both together.

## Colors

The brand colors are only for the app icon and the marks. They do not follow the theme variant.
The chrome uses the light and the dark colors of `src/Protocol/ChromeStyle.cs`.
The accent marks the selection. The chrome stays neutral, so that it does not compete with the preview.

## Decision log

- 2026-12-23, approved: the axis monogram, with ink, cyan, and a blue accent.
- 2026-12-23, rejected: the bracket eye (`< >` with a pupil), in plum and coral.
- 2026-12-23, rejected: close and play (`/>` as a play button), in teal and yellow.
- 2026-12-23, superseded: the letters "Ax" on a plum square.
