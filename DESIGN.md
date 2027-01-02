---
colors:
  brand-ink: "#14213D"
  brand-cyan: "#4CC9F0"
  brand-white: "#FFFFFF"
  light:
    window: "#F7F7F8"
    text: "#1B1C20"
    field: "#FFFFFF"
    hover: "#E9EAED"
    selected-row: "#D8E6F8"
    accent: "#1D5FBF"
    primary: "#1D5FBF"
    primary-hover: "#174E9F"
    border: "#D3D5DA"
    muted-text: "#5C606B"
    warning: "#9D5D00"
    error: "#A92A17"
    error-panel: "#FCE6E2"
    stage: "#E9EAED"
    card: "#FFFFFF"
  dark:
    accent: "#7CC4FF"
    primary: "#1D5FBF"
    primary-hover: "#174E9F"
    window: "#1E1F23"
    text: "#E8E9EC"
    field: "#141519"
    hover: "#2B2D33"
    selected-row: "#1B3F66"
    border: "#36383F"
    muted-text: "#A6A9B2"
    warning: "#A86500"
    error: "#FF9A8A"
    error-panel: "#3A1F1D"
    stage: "#141519"
    card: "#2B2D33"
spacing: { extra-small: 2px, small: 4px, medium: 8px, large: 12px, extra-large: 24px }
font-size: { small: 11px, normal: 12px, body: 13px, heading: 18px, title: 22px }
size: { control: 28px }
radius: { card: 4px, pill: 9px }
---

# AxView design

## Logo

The logo is the axis monogram. The right leg of the A is also the first stroke of the x.
The second stroke of the x has another color. It cuts through the leg with a gap on each side, and all ends are flat.

- [icon.svg](docs/images/icon.svg): the app icon, on the ink tile. The A is white and the second stroke is cyan. Use it at 16 px and larger.
- [mark-light.svg](docs/images/mark-light.svg) and [mark-dark.svg](docs/images/mark-dark.svg): the mark without the tile, for a light and a dark background. The A is ink on light and white on dark. The second stroke has the accent color of the chrome, because cyan is too light on white.
- Write the name as `AxView`.

`src/Chrome/AppIcon.cs` draws the same geometry for the windows. Change both together.

## Colors

The brand colors are only for the app icon and the marks. They do not follow the theme variant.
The chrome uses the light and the dark colors of `src/Chrome/ChromeStyle.cs`.
The accent marks the selection. The chrome stays neutral, so that it does not compete with the preview.

## Preview window

- The file list is at the left, the toolbar at the top, the errors below the preview, and the status bar at the bottom.
- The files are in groups, one for each folder. A row has one line.
- Controls are flat and `size.control` high. An icon in front of a list says what the list selects.
- The inspect panel is at the right. It shows only when an element is selected. A frame in the accent color marks the element. A thin frame with a light fill marks the element below the pointer.
- A build of the app does not close the window. It shows a thin moving bar over the preview, and "Building" with a cancel button in the status bar.
- The window has its own light or dark variant. The preview does not follow it.

## Settings

- The settings are a panel at the right, at the place of the inspect panel. AxView has no dialog of its own.
- The panel has only the values that have no control in the toolbar, the window theme, and the facts about AxView.
- A row has its label at the left, its control at the right, and a line below it. A muted title starts each section.
- A change applies at once.

## Start and build

- The start window and the build of the app have the place, the size, and the variant of the preview window. Thus the user sees one window.
- The content is in a column of 440 px in the middle. The status bar is at the bottom.
- The start has one primary button and the recent files. A first start has no list and no hint.
- The build shows the app name, the time, a thin moving bar, the last three lines of the output, and a cancel button.
- A failed build shows each error as two lines: the message, then the file with its line. The status bar shows the number of errors.

## Decision log

- 2027-01-02, the owner: no button for the window theme in the toolbar. The theme is only in the settings.
- 2026-12-28, approved: the settings and the facts about AxView in a panel at the right, and a light frame around the element below the pointer in inspect mode.
- 2026-12-28, rejected: a settings dialog and an About dialog, and a settings page in place of the preview.
- 2026-12-28, approved: one window for start, build, preview, and errors.
- 2026-12-28, approved: the refined layout of version 1.3.0: files in folder groups, a flat toolbar with icons, the errors below the preview, and one-line rows.
- 2026-12-28, rejected: three panes, a caption below the preview, a contact sheet, and a proof sheet.
- 2026-12-28, approved: the cut axis monogram: symmetric, flat ends, no crossbar, and a gap around the second stroke.
- 2026-12-23, approved: the axis monogram, with ink, cyan, and a blue accent. Its first drawing, with round ends and a crossbar, is superseded.
- 2026-12-23, rejected: the bracket eye (`< >` with a pupil), in plum and coral.
- 2026-12-23, rejected: close and play (`/>` as a play button), in teal and yellow.
- 2026-12-23, superseded: the letters "Ax" on a plum square.
