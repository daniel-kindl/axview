<img src="docs/images/icon.svg" alt="" width="96" height="96">

# AxView

[![verify](https://img.shields.io/github/actions/workflow/status/daniel-kindl/axview/verify.yml?branch=main&label=verify)](https://github.com/daniel-kindl/axview/actions/workflows/verify.yml)
[![version](https://img.shields.io/github/v/tag/daniel-kindl/axview?sort=semver&label=version)](https://github.com/daniel-kindl/axview/tags)
[![license](https://img.shields.io/github/license/daniel-kindl/axview)](LICENSE)

AxView shows a live preview of one Avalonia AXAML file of any project.
The [website](https://daniel-kindl.github.io/axview/) shows what it does.
When you save the file, AxView loads it again.

![The AxView preview window. The file list is at the left, the toolbar is at the top, and a list of departures is in the preview area. The panel at the right shows the values of the selected text.](docs/images/preview.png)

- The preview runs on the runtime and the Avalonia version of your app (Avalonia 11 or 12).
- A change of a C# or `.resx` file of the project starts a build of the app. Then the preview starts again.
- A change of App.axaml or of a `StyleInclude` or `ResourceInclude` file updates the preview.
- An error in the file shows an error panel. The last good preview stays.
- The "Control gallery" entry of the file list shows the common controls in each state, with the app styles.
- A snapshot mode writes PNG files for scripts and CI.
- An MCP server gives agents, for example Claude Code, a picture and a report of a view.

## Requirements

- The .NET 10 SDK.
- An Avalonia 11 or 12 app or library on .NET 8 or later.
- A build of the app. AxView uses the app output in the `bin` folder of the app project.
  For a library that no desktop app uses, for example the library of a mobile app, see [Libraries without a desktop app](#libraries-without-a-desktop-app).
- Access to NuGet, or the packages in the NuGet cache. See [Packages from NuGet](#packages-from-nuget).

## Install

1. Download the `bin` archive of the [latest release](https://github.com/daniel-kindl/axview/releases/latest), and unpack it.
2. Add the folder to `PATH`. It has the `axview` command for Linux, macOS and Windows.

The release also has a .NET tool package, `axview.<version>.nupkg`. It is not on NuGet yet. Install it from the folder of the download:

```sh
dotnet tool install --global axview --source <folder>
```

## Build

```sh
git clone https://github.com/daniel-kindl/axview.git
cd axview
dotnet build
```

The launcher is `src/AxView/bin/Debug/net10.0/axview.dll`.
The build also writes the `axview` command (`axview.exe` on Windows) into the same folder.
The build copies the two host builds into the `host` and `host12` folders next to it.

### Build the .NET tool

Write the package, then install it from the folder:

```sh
pwsh ./pack.ps1 tool
dotnet tool install --global axview --prerelease --source "$PWD/artifacts"
```

Then you can use the `axview` command in each folder. To install a newer build, run `dotnet tool update` with the same options.

### Archives

To write the source archive, the binary archive and the tool package to `artifacts/`, run `./pack.ps1 all` (PowerShell 7).
The binary archive needs the .NET 10 runtime. It has the `axview` command for Linux, macOS and Windows.

## Quick start

1. If you built AxView from the source, add the launcher folder to `PATH`, for example on Linux or macOS:

   ```sh
   export PATH="$PWD/src/AxView/bin/Debug/net10.0:$PATH"
   ```

   You can also start the launcher with `dotnet src/AxView/bin/Debug/net10.0/axview.dll`.
2. Build your Avalonia app, then go to the folder of the app project.
3. Open the preview of a view:

   ```sh
   axview Views/MainView.axaml
   ```

4. Change the file and save it. The preview loads the file again.

   ![A new title shows in the preview after the save. A save with an error shows the error panel, and the last good preview stays. The fix brings the preview back.](docs/images/live-reload.gif)

To check the setup without the preview window, write a snapshot: `axview Views/MainView.axaml --snapshot main.png`.
The exit code is 0 when the snapshot is good. See [Exit codes](#exit-codes).

## Use

```text
axview [<file.axaml> [--output <app-bin-dir>] [--snapshot <file.png> [--view-model <type>] [--tree <file.json>] [--report <file.json>] | --snapshot-all <dir>]
       [--size <Fit|Phone|Tablet|Desktop|WxH>[,...]] [--theme <Default|Light|Dark>[,...]] [--culture <name>[,...]] [--fit-content] [--check] [--compare <saved.png|saved-dir>]]
axview --mcp
```

| Command | Result |
|---|---|
| `axview` | Opens the start window with the recent files. |
| `axview Views/MainView.axaml` | Opens the preview window for the file. |
| `axview Views/MainView.axaml --snapshot main.png` | Writes one PNG and exits. |
| `axview Views/MainView.axaml --snapshot-all shots` | Writes one PNG for each AXAML file of the project and exits. |
| `axview Views/MainView.axaml --snapshot main.png --size Phone --theme Dark` | Writes one PNG at the phone size in the dark variant. |
| `axview Views/MainView.axaml --snapshot main.png --size Phone,Tablet --theme Light,Dark` | Writes four PNGs, one for each size in each variant. |
| `axview Views/DialogView.axaml --snapshot dialog.png --fit-content` | Writes one PNG with only the view content, for example a modal card. |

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
| `--mcp` | Runs the [MCP server for agents](#mcp-server-for-agents). Use it without other arguments. |
| `-h`, `--help` | Show the usage. |

Use `--snapshot` or `--snapshot-all`, not both.
`--size`, `--theme`, `--culture`, `--fit-content`, `--check`, and `--compare` need `--snapshot` or `--snapshot-all`. The names can have any case.
A snapshot does not use the size and the theme of `settings.json`.
A PNG has one pixel for each device-independent pixel, at all screen scales. Thus `--size 500x300` gives a PNG of 500×300 pixels.

### Preview window

- The list at the left shows the AXAML files of the project in folder groups. A click shows the file in the same window. A file that did not load has the mark "Error".
- After a save, the preview keeps the selected tab and the scroll position. After a build of the app, it starts at the first tab.
- **Open...** opens a file of any project.
- A change of the code builds the app. The window stays open and shows the old view until the new one is ready. The cancel button in the status bar stops the build.
- The toolbar selects the theme variant (Default, Light, Dark), the preview size (Fit, Phone, Tablet, Desktop, Custom), the zoom (25 % to 400 %), and the DataContext.
- The inspect button lets you click an element of the preview. A light frame shows the element below the pointer. The panel at the right shows its type, its line in the AXAML file, its size, and its look. After a save, the panel shows the new values. The line needs a later Avalonia version than 11.0.
- The pin button keeps the window above the other windows.
- The sun button changes the AxView window between light and dark. The preview does not change. A second click makes the window follow the system again.
- An error shows below the preview, with a button that copies it. The last good view stays visible, but pale.
- The status bar shows the render time, the file, and the Avalonia version. The tooltip of the version shows the folder of the app output.

![In inspect mode, a light frame follows the pointer. A click on a time opens the panel with its line, size, color and font size.](docs/images/inspect.gif)

![The preview size changes from Fit to Phone, Tablet, and Desktop. The view changes its layout at each width.](docs/images/sizes.gif)

### Keyboard shortcuts

On macOS, use Cmd in place of Ctrl.

| Keys | Action |
|---|---|
| Ctrl + mouse wheel, Ctrl+Plus, Ctrl+Minus | Change the zoom. |
| Ctrl+0 | Show the preview at 100 %. |
| F5 | Load the shown file again. |
| Ctrl+O | Open a file. |
| Ctrl+F | Filter the file list. |
| Ctrl+B | Collapse or expand the sidebar. |
| Ctrl+I | Start or stop the inspection. |
| Escape | Clear the inspected element, or close the settings. |
| Ctrl+T | Keep the window on top, or stop that. |
| Ctrl+Comma | Open or close the settings. |

When the view in the preview uses the same keys, the view gets them. Over the preview, the mouse wheel with Ctrl always changes the zoom.

### DataContext of a preview

AxView sets the DataContext from the first of these that the file has:

1. `Design.DataContext` or `d:DataContext` (also `d:DesignInstance`).
2. `x:DataType`. AxView creates an instance of the type.

You can also select a `*ViewModel` type in the toolbar. The settings file keeps the selection for each file.

A ViewModel that needs constructor parameters gets them from design services.
Add this class to the project. It needs no reference to AxView:

```csharp
public static class AxViewDesign
{
    public static IServiceProvider CreateServices() { ... }
}
```

The factory must also set the static services that the app reads, for example `App.Services`.
Register stub services, so that the preview makes no network calls.

### Snapshot modes

`--snapshot` writes one PNG.
For example, `--size Phone`, `--size Tablet`, and `--size Desktop` give these three PNGs of one view:

![Three snapshots of one view, at the Phone, Tablet, and Desktop sizes.](docs/images/sizes-snapshots.png)

`--snapshot-all` writes the PNG of `Views/Main.axaml` to `Views/Main.png` in the folder.
It also writes `summary.txt`, with one tab-separated line for each file:

```text
ok      Views/Main.axaml
FAIL    Views/Broken.axaml    The error text, on one line
skip    App.axaml    The app file has no view.
```

A failed file does not stop the run.
AxView renders some files together. When an error occurs only one time, AxView cannot tell which file caused it.
The line then has the names of the files in the place of the path:

```text
FAIL    (one of Views/A.axaml, Views/B.axaml)    The error text, on one line
```

AxView skips the app file, and each style or resource file without a `Design.PreviewWith` control. A skipped file does not change the exit code.

A snapshot shows the end of an entrance animation. An endless animation, for example of a progress bar, always stops at the same place.
The text caret does not show, because it blinks.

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

- `ExitReason` is the name of the exit code. See the exit code table.
- `Line` and `Column` are only in the file when the error gives them.
- `Log` has each Avalonia log event of level Warning and higher, for example binding errors. They do not change the exit code.
- The host also writes the report when the ViewModel is unknown.

`--snapshot-all` also writes the control gallery to `axview-gallery.png`.
The gallery has its full size. It ignores `--size` and `--fit-content`.
The last line of `summary.txt` is for the gallery: `ok      (control gallery)`.

### Sizes and themes in one run

`--size` and `--theme` also take a list, with commas and no spaces. AxView starts one time and saves each combination:

```sh
axview Views/MainView.axaml --snapshot main.png --size Phone,Tablet --theme Light,Dark
```

- `--snapshot` puts the size and the theme in each file name: `main.Phone-Light.png`, `main.Phone-Dark.png`, `main.Tablet-Light.png`, and `main.Tablet-Dark.png`. The files of `--tree` and `--report` get the same names.
- `--snapshot-all shots` writes a folder for each combination, for example `shots/Phone-Dark`. Each folder has its own `summary.txt` and control gallery.
- The standard error has the line `axview: variant Phone-Dark` before the results of that combination.
- A view that fails in one combination does not stop the others. An error on a background thread of the app stops the run. The exit code is 1 for a render error in one of them, else 7 for a [difference](#comparison-with-saved-pictures), else 6 for a [layout problem](#layout-check).

### Languages

`--culture` shows the views in the languages of the app:

```sh
axview Views/MainView.axaml --snapshot main.png --culture en,cs,ar
```

- The app reads its `.resx` texts and formats its numbers and dates in this culture. An app that selects its language with its own code can ignore it.
- A culture that writes from right to left, for example `ar`, also gives the view that direction. The app does this in its window, and the preview of a view has no window of the app.
- A list writes `main.en.png`, `main.cs.png`, and `main.ar.png`. It combines with the sizes and the themes, for example `main.Phone-Dark-cs.png`.
- Without `--culture`, the app uses the culture of the computer.
- In a view from right to left, `X` of `--tree` counts from the right edge of the view. The places of `--check` always count from the left.

### Layout check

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

### Comparison with saved pictures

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

### Control gallery

The gallery shows the common controls with the styles of the app.
Each section has one row for each variant and one column for each state.

![The control gallery. The Buttons section has rows for the style classes of the app, Button .primary and Button .quiet. Then the gallery scrolls through the other sections.](docs/images/gallery.gif)

- The states are normal, pointer over, pressed, focus, disabled, and error.
- The gallery sets the pseudo-classes, for example `:pointerover`. Only the normal column takes input.
- Each style class of the app on a gallery control gets a row, for example `Button .primary`.
- Each control theme with a key in the app resources gets a row, for example `Button {PillButton}`.
- A control that fails in layout shows its error in its cell. The other cells stay.

The gallery cannot show a state that needs a real popup or real focus, for example an open ComboBox or a focus adorner.

### Exit codes

| Code | Meaning |
|---|---|
| 0 | The preview or the snapshot is good. |
| 1 | The snapshot shows a render error. In `--snapshot-all`, one file or more failed. |
| 2 | The options are not valid. |
| 4 | AxView cannot prepare the preview, for example because the app is not built, or because the build before a snapshot failed. |
| 6 | The snapshots are good, but `--check` found a layout problem. |
| 7 | The snapshots are good, but `--compare` found a difference from a saved picture, or no saved picture. |

## MCP server for agents

`axview --mcp` is a [Model Context Protocol](https://modelcontextprotocol.io) server on the standard input and output.
An agent starts it, asks for a view, and looks at the picture. For example, in Claude Code:

```sh
claude mcp add axview -- axview --mcp
```

| Tool | Result |
|---|---|
| `render_view` | A PNG of the view, and a JSON report with the load error and its line, the binding errors, and the layout problems of `--check`. |
| `get_visual_tree` | The visual tree of the view as JSON: the type, name, classes, bounds, and text of each element. |

Both tools have these parameters. Only `file` is necessary.

| Parameter | Meaning |
|---|---|
| `file` | The AXAML file. An absolute path is best. A relative path starts at the folder of the server. |
| `size`, `theme`, `culture`, `viewModel` | One value, as for the options `--size`, `--theme`, `--culture`, and `--view-model`. |
| `element` and `state` | Shows one element in a state: `PointerOver`, `Pressed`, `Focused`, `Disabled`, or `Error`. `element` is the `x:Name` or the text of the element. |
| `fitContent` | Crops the picture to the content of the view. Only for `render_view`. |

- The server renders each view with a new host, as `--snapshot` does. When the code of the app changed, it builds the app first.
- The server does one request at a time. It stops a view that does not render in one minute.
- The view runs with the rights of the server, as in the preview window. The server also needs a display.

## Settings

The gear button opens the settings at the right. They have the theme of the AxView window, `RunAppStartup` ("Run startup code"), and `SetDesignMode` ("Design.IsDesignMode"). A change of the last two starts the preview again. The panel also shows the version of AxView.
AxView saves the other values when you use the preview window.

AxView keeps its settings in `settings.json` next to `axview.dll`.
When that folder is not writable, or when you installed AxView as a .NET tool, the file is in the local application data folder, in `AxView`.
Each value is optional:

```json
{
  "RecentFiles": [ "/src/Ui/Views/Main.axaml" ],
  "RecentFileDays": { "/src/Ui/Views/Main.axaml": "2026-12-28" },
  "Window": { "Mode": "Maximized", "X": 10, "Y": 20, "Width": 1280, "Height": 800 },
  "Theme": "Dark",
  "Size": { "Preset": "Custom", "Width": 500, "Height": 300 },
  "Zoom": 150,
  "WindowTheme": "Dark",
  "ViewModels": { "/src/Ui/Views/Main.axaml": "Ui.ViewModels.MainViewModel" },
  "IsSidebarCollapsed": true,
  "IsStayOnTop": true,
  "IsSettingsOpen": true,
  "RunAppStartup": true,
  "SetDesignMode": true
}
```

| Key | Meaning |
|---|---|
| `RecentFiles` | The recent files of the start window, newest first. |
| `RecentFileDays` | The day that you opened each recent file last. |
| `Window` | The state and the bounds of the preview window. |
| `Theme` | The theme variant: `Default`, `Light`, or `Dark`. |
| `Size` | The preview size: `Fit`, `Phone`, `Tablet`, `Desktop`, or `Custom` with a width and a height. |
| `Zoom` | The preview zoom in percent. AxView uses the nearest zoom of its list. The default is 100. |
| `WindowTheme` | The theme variant of the AxView window: `Default`, `Light`, or `Dark`. `Default` follows the system. |
| `ViewModels` | The ViewModel type that you selected for each file. |
| `IsSidebarCollapsed` | `true` when you collapsed the sidebar of the preview window. |
| `IsStayOnTop` | `true` when the preview window stays above the other windows. |
| `IsSettingsOpen` | `true` when the preview starts again with open settings. |
| `RunAppStartup` | `true` calls `OnFrameworkInitializationCompleted` of the app. Its `ApplicationLifetime` is null. The default is `false`. |
| `SetDesignMode` | `true` sets `Design.IsDesignMode`, so that app code runs its design path. Some controls then draw nothing, for example LiveCharts. The default is `false`. |

A snapshot does not read the settings file. Thus `RunAppStartup` and `SetDesignMode` apply only to the preview window.

## Packages from NuGet

AxView gets these packages in the Avalonia version of the app:

- `Avalonia.Markup.Xaml.Loader`. Apps do not usually ship the runtime XAML loader.
- `Avalonia.Themes.Simple`, when the app ships no Fluent or Simple theme. The AxView controls use it.

AxView takes the packages from the NuGet global packages folder:

1. The folder in `NUGET_PACKAGES`, when you set it.
2. `~/.nuget/packages`.
3. The folder that `dotnet nuget locals global-packages --list` shows. Thus a `globalPackagesFolder` setting in your user or machine NuGet config applies.

When a package is missing, AxView restores it with `dotnet restore`.

## Libraries without a desktop app

The library of a mobile app often has no desktop app. AxView then builds a small shell app and runs the preview in it.
The shell app references the library, `Avalonia.Desktop`, and `Avalonia.Themes.Fluent` in the Avalonia version of the library.

- The first preview takes longer, because AxView restores and builds the shell app.
- The preview uses the `Application` class of the library. Without one, it uses the Fluent theme, the theme variant,
  and the includes of the mobile app file that point into the library.
- The library needs a target framework without a platform, for example `net10.0`. A `net10.0-android` project cannot run on a desktop.
- The shell app is in `AxView/shell` in the local application data folder. AxView writes no file into your repository, except the `bin` and `obj` folders of the build.

When the repository has a desktop app that uses the library, AxView uses only that app. Build it first.

## Copy of the app output

The preview runs in a copy of the app output. Thus a build of the app can replace the files while the preview is open.
The copy is in `AxView/shadow` in the local application data folder, for example `%LOCALAPPDATA%\AxView\shadow` on Windows.
The first start copies the full output. A later start copies only the changed files.
The folder also has a JIT profile, `axview-host.jitprofile`. It makes the next start faster.
Each app output has one copy for each AxView window that is open at the same time.
You can delete the folder when no preview is open.

## Help

- To report a problem or to ask a question, open a [GitHub issue](https://github.com/daniel-kindl/axview/issues).
- To report a vulnerability, see [SECURITY.md](SECURITY.md). Do not open a public issue for it.

## Versions and releases

[docs/RELEASE.md](docs/RELEASE.md) tells how AxView gets its version from git tags, and how to make a release.
[CHANGELOG.md](CHANGELOG.md) lists the notable changes.
Version numbers follow [semantic versioning](https://semver.org/spec/v2.0.0.html).

## License

AxView uses the [MIT license](LICENSE).

## Engineering process

The [dkstack](https://github.com/daniel-kindl/dkstack) skills govern planning, implementation, testing, review, and versions.
Start with [AGENTS.md](AGENTS.md).
Use [conventional commits](https://www.conventionalcommits.org/en/v1.0.0/) and short-lived branches.
The default branch is `main`.
A task that is not done is a GitHub issue. `TODO.md` is only the historical list.

### Projects and checks

[AGENTS.md](AGENTS.md) has the project facts for people and agents:

- [Product](AGENTS.md#product): the launcher, the two host builds, the host protocol sources, and the two test projects.
- [Verification](AGENTS.md#verification): build, run, test, coverage, the format check, and how to find the cause of a failure.
- [Checks](AGENTS.md#checks): the checks before a task is done, for example a snapshot of a real view after a host change.

[ADR 0001](docs/adr/0001-host-protocol-as-linked-source.md) and [ADR 0002](docs/adr/0002-one-host-build-per-avalonia-major-version.md) give the reasons for the project layout.
Read [docs/agents/CODING.md](docs/agents/CODING.md) before you change C# code.

On Linux, install the fontconfig library, for example the `libfontconfig1` package. CI installs it before the tests.

GitHub Actions runs restore, build, test, and the format check in [verify.yml](.github/workflows/verify.yml) on each pull request and on each push to `main`.
The required check is `verify`.
The workflow can only read the repository contents.

### Packages

Package versions are in `Directory.Packages.props`.
The build stops when NuGet audit reports a high or critical advisory.
Dependabot checks NuGet packages, GitHub Actions, and the npm packages of the website each week.
[dependabot.yml](.github/dependabot.yml) lists the updates that Dependabot does not make, with the reasons. For example, the Avalonia 11 host stays on the Avalonia 11.0 API.

## More documents

- [GLOSSARY.md](GLOSSARY.md): the words of the project.
- [docs/adr](docs/adr): the architecture decisions.
- [DESIGN.md](DESIGN.md): the logo, the colors, and the spacing.
- [AGENTS.md](AGENTS.md): the rules for agents that change the code.
