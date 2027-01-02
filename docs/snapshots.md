# Snapshots and checks

[All views](#all-views-of-a-project) · [Report and tree](#report-and-visual-tree) · [Sizes and themes](#sizes-and-themes-in-one-run) · [Languages](#languages) · [Layout check](#layout-check) · [Comparison](#comparison-with-saved-pictures) · [Options](#options) · [Exit codes](#exit-codes)

A snapshot shows a view without the preview window. Use it in scripts and in CI.

| Command | Result |
|---|---|
| `axview Views/MainView.axaml --snapshot main.png` | One PNG. |
| `axview Views/MainView.axaml --snapshot-all shots` | One PNG for each AXAML file of the project. |
| `axview Views/MainView.axaml --snapshot main.png --size Phone --theme Dark` | One PNG at the phone size in the dark variant. |
| `axview Views/MainView.axaml --snapshot main.png --size Phone,Tablet --theme Light,Dark` | Four PNGs, one for each size in each variant. |
| `axview Views/DialogView.axaml --snapshot dialog.png --fit-content` | One PNG with only the view content, for example a modal card. |

- A PNG has one pixel for each device-independent pixel, at all screen scales. Thus `--size 500x300` gives a PNG of 500×300 pixels.
- A snapshot shows the end of an entrance animation. An endless animation, for example of a progress bar, always stops at the same place.
- The text caret does not show, because it blinks.
- A snapshot does not read `settings.json`.

## All views of a project

`--snapshot-all` writes the PNG of `Views/Main.axaml` to `Views/Main.png` in the folder.
It also writes `summary.txt`, with one tab-separated line for each file:

```text
ok      Views/Main.axaml
FAIL    Views/Broken.axaml    The error text, on one line
skip    App.axaml    The app file has no view.
ok      (control gallery)
```

- A failed file does not stop the run.
- AxView skips the app file, and each style or resource file without a `Design.PreviewWith` control. A skipped file does not change the exit code.
- The [control gallery](preview-window.md#control-gallery) goes to `axview-gallery.png` in its full size. It ignores `--size` and `--fit-content`.
- AxView renders some files together. When an error occurs only one time, AxView cannot tell which file caused it. The line then has the names of the files in the place of the path: `(one of Views/A.axaml, Views/B.axaml)`.

## Report and visual tree

`--report` writes the result of the `--snapshot` run:

```json
{
  "File": "/src/Ui/Views/Main.axaml",
  "ExitReason": "RenderFailed",
  "LoadMilliseconds": 85.2,
  "Error": "XmlException: Unexpected end of file. Line 2, position 3.",
  "Line": 2,
  "Column": 3,
  "Log": [
    { "Level": "Warning", "Area": "Binding", "Source": "TextBlock#lblTitle", "Message": "An error occurred binding ..." }
  ]
}
```

- `ExitReason` is the name of the exit code. See [Exit codes](#exit-codes).
- `Line` and `Column` are only in the file when the error gives them.
- `Log` has each Avalonia log event of level Warning and higher, for example binding errors. They do not change the exit code.
- The host also writes the report when the ViewModel is unknown.

`--tree` writes the visual tree of the `--snapshot` view, for agents and scripts.
The file is one line of JSON, with one object for each visual:

```json
{"Type":"TextBlock","Name":"lblTitle","Classes":["title"],"X":0,"Y":0,"Width":500,"Height":19,
 "IsVisible":true,"Text":"Hello","DataContext":"Ui.ViewModels.MainViewModel","Children":[]}
```

- `X`, `Y`, `Width`, and `Height` are relative to the view, in device-independent pixels.
- `Classes` also has the pseudo-classes, for example `:disabled`.
- `Text` is the text of a `TextBlock` or a `TextBox`.
- `DataContext` is the full type name. It is only on the view and on each visual where the DataContext changes.
- A value that is null is not in the file.

A failed load writes no tree. Use `jq` to make the file easier to read.

## Sizes and themes in one run

`--size` and `--theme` also take a list, with commas and no spaces. AxView starts one time and saves each combination:

```sh
axview Views/MainView.axaml --snapshot main.png --size Phone,Tablet --theme Light,Dark
```

- `--snapshot` puts the size and the theme in each file name: `main.Phone-Light.png`, `main.Phone-Dark.png`, `main.Tablet-Light.png`, and `main.Tablet-Dark.png`. The files of `--tree` and `--report` get the same names.
- `--snapshot-all shots` writes a folder for each combination, for example `shots/Phone-Dark`. Each folder has its own `summary.txt` and control gallery.
- The standard error has the line `axview: variant Phone-Dark` before the results of that combination.
- A view that fails in one combination does not stop the others. An error on a background thread of the app stops the run. The exit code is 1 for a render error in one of them, else 7 for a [difference](#comparison-with-saved-pictures), else 6 for a [layout problem](#layout-check).

## Languages

`--culture` shows the views in the languages of the app:

```sh
axview Views/MainView.axaml --snapshot main.png --culture en,cs,ar
```

- The app reads its `.resx` texts and formats its numbers and dates in this culture. An app that selects its language with its own code can ignore it.
- A culture that writes from right to left, for example `ar`, also gives the view that direction. The app does this in its window, and the preview of a view has no window of the app.
- A list writes `main.en.png`, `main.cs.png`, and `main.ar.png`. It combines with the sizes and the themes, for example `main.Phone-Dark-cs.png`.
- Without `--culture`, the app uses the culture of the computer.
- In a view from right to left, `X` of `--tree` counts from the right edge of the view. The places of `--check` always count from the left.

## Layout check

`--check` looks for layout problems in the views of `--snapshot` and `--snapshot-all`:

```sh
axview Views/MainView.axaml --snapshot-all shots --size Phone --check
```

| Rule | Problem |
|---|---|
| `CutText` | A part of a text does not show. A text with `TextTrimming` or `MaxLines` is good, because you asked for the cut. |
| `OutsideView` | A text or an input control is not fully in the view, and the user cannot scroll to it. |
| `OverlappingText` | Two texts are at the same place. |
| `LowContrast` | The contrast is less than WCAG 2.2 AA needs: 4.5:1, or 3:1 for a large text. |
| `SmallTarget` | An input control is smaller than 24×24, the smallest target of WCAG 2.2 AA. |

- A problem gives the exit code 6. A render error gives the exit code 1, also when there is a problem.
- `--snapshot` writes each problem to the standard error, and in `Findings` of the `--report` file.
- `--snapshot-all` writes each problem to `summary.txt`, below the line of its file:

  ```text
  ok      Views/Main.axaml
  check   Views/Main.axaml    CutText    TextBlock#lblTitle    0,0 60x19    A long title    A part of the text does not show.
  ```

- The place and the size are relative to the view, in device-independent pixels.
- The check reads the visual tree, not the pixels. It gives no contrast problem for a text on an image or a gradient, or in a disabled control.
- The check does not look at the control gallery, or at input controls in a control template.
- The check gives no overlap or contrast problem for a text below an image or a gradient, and no overlap problem for a text at an angle.
- An element with no width or no height gives no problem, because a closed pane looks the same.
- The placeholder of a `TextBox` counts as a text. The text that the user types does not.

## Comparison with saved pictures

`--compare` finds each view that does not look like before. First save the pictures, for example in the Git repository of the app:

```sh
axview Views/MainView.axaml --snapshot-all saved
```

Then compare the views with them, for example in CI:

```sh
axview Views/MainView.axaml --snapshot-all shots --compare saved
```

- A difference gives the exit code 7. A view without a saved picture also gives it. A render error gives the exit code 1.
- `summary.txt` has a line for each difference, below the line of its file:

  ```text
  ok      Views/Main.axaml
  diff    Views/Main.axaml    56 of 1024000 pixels are different, in 10,20 8x9.
  ```

- `Views/Main.diff.png` in the `shots` folder shows the changed pixels in red.
- `--snapshot` compares one PNG, for example `--snapshot main.png --compare saved/main.png`. It writes the difference to the standard error, and to `Difference` of the `--report` file.
- A color channel can differ by 2 of 255, because a graphics card can round a color. Each larger change counts.
- To accept the changes, save the pictures again with the first command.
- With more than one size, theme, or culture, each variant has its own saved pictures. Use the same options for both commands.
- Save the pictures on the operating system that compares them, with the same fonts. A text looks different on another system.
- A view that shows the time or random data is different in each run.

## Command line

```text
axview [<file.axaml|folder> [--output <app-bin-dir>] [--snapshot <file.png> [--view-model <type>] [--tree <file.json>] [--report <file.json>] | --snapshot-all <dir>]
       [--size <Fit|Phone|Tablet|Desktop|WxH>[,...]] [--theme <Default|Light|Dark>[,...]] [--culture <name>[,...]] [--fit-content] [--check] [--compare <saved.png|saved-dir>]]
axview --mcp
```

### Options

| Option | Meaning |
|---|---|
| `--output <app-bin-dir>` | Use this app output. Without it, AxView finds the output: a Debug output wins, then the most recent build. When a C# or `.resx` file is newer than the found output, AxView builds the app first. |
| `--snapshot <file.png>` | Write a PNG of the file, then exit. |
| `--view-model <type>` | Set the DataContext of a `--snapshot` to a new instance of this ViewModel type (full name). |
| `--tree <file.json>` | With `--snapshot`, also write the visual tree of the view to a JSON file. |
| `--report <file.json>` | With `--snapshot`, also write the result, the load time, the error, and the binding errors to a JSON file. |
| `--snapshot-all <dir>` | Write a PNG of each AXAML file of the project and `summary.txt` into the folder, then exit. |
| `--size <size>` | Set the size of each snapshot: `Fit`, `Phone` (390×844), `Tablet` (820×1180), `Desktop` (1920×1080), or a width and height, for example `500x300`. `Fit` is 1280×800. Commas give more than one size. See [Sizes and themes in one run](#sizes-and-themes-in-one-run). |
| `--theme <variant>` | Set the theme variant of each snapshot: `Default` (the variant of the app), `Light`, or `Dark`. Commas give more than one variant. |
| `--culture <name>` | Give the app this culture in each snapshot, for example `cs` or `en-US`. Commas give more than one culture. See [Languages](#languages). |
| `--fit-content` | Crop each snapshot to the size that the view content needs. The content gets the `--size` as its available size. |
| `--check` | Look for layout problems in each snapshot. See [Layout check](#layout-check). |
| `--compare <path>` | Compare each snapshot with a saved picture: a PNG for `--snapshot`, a folder for `--snapshot-all`. See [Comparison with saved pictures](#comparison-with-saved-pictures). |
| `--mcp` | Runs the [MCP server for agents](mcp.md). Use it without other arguments. |
| `-h`, `--help` | Show the usage. |

Use `--snapshot` or `--snapshot-all`, not both.
`--size`, `--theme`, `--culture`, `--fit-content`, `--check`, and `--compare` need `--snapshot` or `--snapshot-all`. The names can have any case.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | The preview or the snapshot is good. |
| 1 | The snapshot shows a render error. In `--snapshot-all`, one file or more failed. |
| 2 | The options are not valid. |
| 4 | AxView cannot prepare the preview, for example because the app is not built, or because the build before a snapshot failed. |
| 6 | The snapshots are good, but `--check` found a layout problem. |
| 7 | The snapshots are good, but `--compare` found a difference from a saved picture, or no saved picture. |
