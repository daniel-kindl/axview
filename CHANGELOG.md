# Changelog

The notable changes to AxView are in this file.
The version numbers follow [semantic versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed

- The download is much smaller. The archive and the tool package have the graphics libraries of Windows, Linux and macOS on x64 and ARM64 only. On another platform, for example Alpine Linux, the start window does not open. Snapshots and the MCP server still work there.

## [1.4.0] - 2026-12-28

### Added

- `--check` looks for layout problems in a snapshot: cut text, elements outside the view, overlapping texts, low contrast, and small targets. The exit code is 6 when it finds one.
- `--size` and `--theme` take a list, for example `--size Phone,Tablet --theme Light,Dark`. AxView saves each combination in one run.
- `--culture` gives the app a culture in a snapshot, for example `--culture en,cs,ar`. A culture that writes from right to left also changes the direction of the view.
- `--compare` compares the snapshots with saved pictures, and marks the changed pixels in a `.diff.png` file. The exit code is 7 for a difference.
- The preview keeps the selected tab and the scroll position when you save the file.
- You can install AxView as a .NET tool. The release has the package. It is not on NuGet yet.
- `axview --mcp` is an MCP server for agents. An agent can get a picture, a report, and the visual tree of a view, also with one element in a state such as hover.
- The preview window has a zoom from 25 % to 400 %, also with Ctrl and the mouse wheel.
- A pin button keeps the preview window above the other windows.
- The preview window has keyboard shortcuts, for example F5 to load the file again and Ctrl+F to filter the file list.
- An inspect button. Click an element of the preview to see its type, its line in the AXAML file, its size, margin, padding, colors, font size, and corner radius. A color shows next to its value. A light frame shows the element below the pointer.
- A gear button opens the settings at the right of the window. They have the theme of the AxView window, `RunAppStartup`, and `SetDesignMode`. Before, you changed the last two only in `settings.json`.
- A button selects a light or a dark AxView window. The preview does not change.
- The file list marks the files that did not load.

### Fixed

- A change of a `.resx` file starts a build of the app, as a change of a C# file does. Before, the preview and the snapshots showed the old text.
- In the size `Fit`, the preview gets the width of the preview area, as in a window of the app. Before, a long text did not wrap, and a wide view got a scroll bar.
- A snapshot shows each animation at a fixed time, and no text caret. Before, two snapshots of the same view could be different.
- The mouse pointer does not change a snapshot. Before, a control below the pointer showed its hover look.
- The control gallery shows a fixed date and time in its pickers, not the current ones.
- The binary archive is much smaller. It no longer has the debug symbols of the Windows graphics libraries.
- In a narrow window, the toolbar puts its controls in more than one row. Before, the DataContext list covered another button.
- The binary archive has an `axview` command that runs on Linux, macOS and Windows. Before, the command was for Linux only, and it had no execute permission.
- When AxView restores a missing package, the output goes to the standard error stream. Before, it went to the standard output.
- One wrong value in `settings.json` loses only that value. Before, it reset all settings.
- A change of the code during a build gets into the preview. AxView builds one more time.
- The preview window does not take the focus after a build, when you work in another window.
- A screen reader reads the names of the lists and the fields in the toolbar and the sidebar.
- A file link that points to itself gives a clear error.

### Changed

- The preview window has a new look: files in folder groups, a flat toolbar with icons, and errors below the preview.
- The preview window stays open during a build of the app and when you open a file of another project. The next view shows at the same place. A button in the status bar cancels the build.
- The start and the build of the app show in one window. It has the place, the size, and the colors of the preview window. One click opens a recent file.
- The recent files show the day that you opened them.
- The settings show the version of AxView, and links to the website and to GitHub. The About window is gone.
- A failed build shows each error with its file and line, and the number of errors.
- The status bar shows the Avalonia version. The folder of the app output is in its tooltip.
- The logo is symmetric and sharper, and it is easier to read at a small size.

## [1.3.0] - 2026-12-25

### Added

- AxView previews the views of a library that no desktop app uses, for example the library of an Android app. It builds a small shell app for the library.

### Fixed

- `--snapshot-all` skips the app file and each style or resource file without a `Design.PreviewWith` control. Before, they failed, and the exit code was 1 for each normal app.
- A `StaticResource` of a view finds the resources in the style files of the app, for example in a `StyleInclude` theme.
- On Avalonia 11.0, an error in a dispatcher job does not stop the host. The preview and the snapshot show the error, as on later versions.
- A task that the shutdown cancels does not change the exit code of a good snapshot or of a rebuild.
- When the app does not build, a snapshot stops with exit code 4. Before, it showed the old output and could give exit code 0.
- AxView rejects an unknown option, an option without a value, a second file, and `--snapshot` or `--output` without an AXAML file. The exit code is 2. Before, it ignored them and could open the preview window instead of a snapshot.
- A broken project file does not stop AxView during a rebuild. The preview shows the error.
- When a switch to another project fails, AxView keeps the app output of `--output`.
- A load error has the correct place when a `d:DesignInstance` has more than one line.
- A rename of a C# file to another extension starts a rebuild.
- The Open button shows a file of the same project also through another path, for example `/home` and `/var/home`. Before, the preview started again and lost `--output`.
- A repository behind a symbolic link works, for example in `/home` on Fedora Atomic. Before, a build with the other path of the same repository could delete the app output or fail. When the folders do not tell which path the builds use, AxView uses the path of the last restore.
- An error in the control gallery does not stop `--snapshot-all`. The line of the gallery in `summary.txt` has the error.
- An option that starts with `-` is not a value: `--snapshot -h` gives exit code 2. Before, it wrote a file with the name `-h`. For such a file name, write `./-h`.
- On Linux, two project folders or recent files whose names differ only in case are two different items.
- The accent bar of the selected file stays visible under the pointer.
- A build of the app uses the SDK of the `global.json` of the app. Before, it used the SDK of the current folder.

### Changed

- The preview shows in about half the time. The host keeps a JIT profile in the copy of the app output, and the next start uses it.
- A save shows in the preview about 110 ms earlier.
- `--snapshot-all` renders up to eight files together. Each file still gets the full time to load its content.
  An error that occurs only one time has a line `FAIL (one of …)` in `summary.txt`.
- `--snapshot-all` renders each file only one time on a screen that is smaller than the snapshot. Before, it rendered the first file again.
- The search for the app output skips the `.git`, `node_modules`, and `obj` folders.
- AxView has a new logo, the axis monogram, and a blue accent color.
- The launcher and the tests compile against Avalonia 12.2.2.
- A push of a `v*` tag creates the GitHub release with the source and binary archives.

## [1.2.0] - 2026-12-05

### Added

- `--fit-content` crops a snapshot to the size that the view content needs.
- The preview runs in a copy of the app output. A build of the app can replace that output while the preview is open.
- `"SetDesignMode": true` in `settings.json` sets `Design.IsDesignMode`.
- AxView uses the MIT license.

### Fixed

- A snapshot uses 96 DPI at each screen scale. On Avalonia 12, a screen scale above 1 scaled one region of the content a second time.
- The host reports an exception that a background thread throws.
- The host calls `UseReactiveUI` from `ReactiveUI.Avalonia.Reactive`.
- When a C# file is newer than the app output that AxView found, AxView builds the app before it starts the host.
- AxView finds the XAML loader in the NuGet global packages folder of a `globalPackagesFolder` setting. Before, it looked only in `NUGET_PACKAGES` or `~/.nuget/packages`, and stopped with exit code 4.
- The control gallery opens at the top, and a reload keeps the scroll position. Before, the selected items in the gallery scrolled it to the end.

### Security

- The Avalonia 11 host project pins SkiaSharp 2.88.9.
- Both host projects pin Tmds.DBus.Protocol 0.95.2.
- The host does not ship those assemblies. The target app still supplies its own copies at runtime.

### Changed

- The launcher and the tests compile against Avalonia 12.2.1.
- Package versions are in `Directory.Packages.props`.
- The host tests also run on the Avalonia 11 host build.
- This repository uses the dkstack skills.
- `SECURITY.md` tells how to report a vulnerability with GitHub private vulnerability reporting.
- A task that is not done is a GitHub issue. `TODO.md` remains the historical list.

## [1.1.0] - 2026-10-06

### Added

- `--report` writes the snapshot result, the load time, the error, and the binding warnings.
- `--tree` writes the visual tree of a snapshot.
- `--size` and `--theme` set the snapshot size and the theme variant.
- The control gallery shows the common controls in each state, with the app styles and the keyed control themes.
- The preview window, the picker, the build window, and the error panel use one chrome style.
- `AxView.Host12` runs a preview for an app on Avalonia 12.
- The launcher and the tests target .NET 10 and Avalonia 12.
- A build window shows the app name, the time, and the last build line.

### Fixed

- AxView shows an error when the project folder is missing. The previous file list remains on screen.
- The launcher publish keeps the host runtimeconfig files out of the output.
- The launcher version matches the MinVer version.
- The chrome uses the Simple theme from NuGet when the app ships no theme.

## [1.0.0] - 2026-10-02

### Added

- AxView shows a live preview of one AXAML file.
- AxView loads that file again when you save it.
- The preview uses the Avalonia version and the build output of the target app.
- When a C# file changes, AxView builds the app.
- AxView then starts the preview again.
- A change to `App.axaml` or to an include file updates the preview.
- The picker keeps recent files.
- The preview window lists the AXAML files of the project.
- You can set the theme, the preview size, and the ViewModel.
- `--snapshot` and `--snapshot-all` write PNG files for scripts and CI.
- MinVer sets the version from a `v<semver>` git tag.

[Unreleased]: https://github.com/daniel-kindl/axview/compare/v1.4.0...HEAD
[1.4.0]: https://github.com/daniel-kindl/axview/compare/v1.3.0...v1.4.0
[1.3.0]: https://github.com/daniel-kindl/axview/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/daniel-kindl/axview/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/daniel-kindl/axview/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/daniel-kindl/axview/releases/tag/v1.0.0
