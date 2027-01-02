<div align="center">

<img src="docs/images/icon.svg" alt="" width="104" height="104">

# AxView

**Live preview for Avalonia AXAML files, for you and your coding agent.**

[![release](https://img.shields.io/github/v/release/daniel-kindl/axview?sort=semver&label=release&color=1D5FBF)](https://github.com/daniel-kindl/axview/releases/latest)
[![verify](https://img.shields.io/github/actions/workflow/status/daniel-kindl/axview/verify.yml?branch=main&label=verify&logo=githubactions&logoColor=white)](https://github.com/daniel-kindl/axview/actions/workflows/verify.yml)
[![website](https://img.shields.io/website?url=https%3A%2F%2Fdaniel-kindl.github.io%2Faxview%2F&label=website)](https://daniel-kindl.github.io/axview/)
[![license](https://img.shields.io/github/license/daniel-kindl/axview?color=1D5FBF)](LICENSE)
<br>
[![Avalonia 11 and 12](https://img.shields.io/badge/Avalonia-11%20%7C%2012-8B44AC?logo=avaloniaui&logoColor=white)](https://avaloniaui.net)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Linux, macOS and Windows](https://img.shields.io/badge/platform-Linux%20%7C%20macOS%20%7C%20Windows-444D56)](#install)
[![MCP server](https://img.shields.io/badge/MCP-server-444D56?logo=modelcontextprotocol&logoColor=white)](docs/mcp.md)

[Website](https://daniel-kindl.github.io/axview/) · [Install](#install) · [Quick start](#quick-start) · [Documentation](#documentation) · [Changelog](CHANGELOG.md)

<img src="docs/images/preview.png" alt="The AxView preview window. The file list is at the left, the toolbar is at the top, and a list of departures is in the preview area. The panel at the right shows the values of the selected text." width="900">

</div>

## Features

- **Live.** Save the AXAML file, and the preview shows the change. Change C# code, and AxView builds the app and starts the preview again.
- **Your Avalonia.** The preview runs on the runtime, the Avalonia version and the styles of your app.
- **Safe to break.** An error shows below the preview. The last good preview stays.
- **Inspect.** Click an element to see its line, size, colors and font.
- **Each size and theme.** Phone, tablet and desktop, light and dark, zoom from 25 % to 400 %.
- **Control gallery.** The common controls in each state, with your styles.
- **Snapshots for CI.** Write PNG files, find layout problems, and compare with saved pictures.
- **Ready for agents.** An MCP server gives an agent a picture and a report of a view.

## Install

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), and an Avalonia 11 or 12 project on .NET 8 or later.

1. Download the `bin` archive of the [latest release](https://github.com/daniel-kindl/axview/releases/latest), and unpack it.
2. Add the folder to `PATH`. It has the `axview` command for Linux, macOS and Windows.

<details>
<summary>Install as a .NET tool</summary>

The release also has a .NET tool package, `axview.<version>.nupkg`. It is not on NuGet yet. Install it from the folder of the download:

```sh
dotnet tool install --global axview --source <folder>
```

</details>

To build AxView from the source, see [CONTRIBUTING.md](CONTRIBUTING.md).

## Quick start

Build your app one time, then open a view:

```sh
dotnet build
axview
```

Run it in the folder of your project, or name a view: `axview Views/MainView.axaml`.
Change the file and save it. A library without a desktop app [also works](docs/how-it-works.md#libraries-without-a-desktop-app).

![A new title shows in the preview after the save. A save with an error shows the error panel, and the last good preview stays. The fix brings the preview back.](docs/images/live-reload.gif)

### Click an element, and see its line

![In inspect mode, a light frame follows the pointer. A click on a time opens the panel with its line, size, color and font size.](docs/images/inspect.gif)

### Try each size

![The preview size changes from Fit to Phone, Tablet, and Desktop. The view changes its layout at each width.](docs/images/sizes.gif)

### See your styles on the common controls

![The control gallery. The Buttons section has rows for the style classes of the app, Button .primary and Button .quiet. Then the gallery scrolls through the other sections.](docs/images/gallery.gif)

## Snapshots and CI

```sh
# One view, in four pictures
axview Views/MainView.axaml --snapshot main.png --size Phone,Tablet --theme Light,Dark

# Each view of the project, with a check for cut text, low contrast and small targets
axview Views/MainView.axaml --snapshot-all shots --check

# Each view that does not look like its saved picture
axview Views/MainView.axaml --snapshot-all shots --compare saved
```

![Three snapshots of one view, at the Phone, Tablet, and Desktop sizes.](docs/images/sizes-snapshots.png)

The [exit code](docs/snapshots.md#exit-codes) tells a script what AxView found.

## Agents

Give your agent eyes. For example, in Claude Code:

```sh
claude mcp add axview -- axview --mcp
```

The agent can then get a picture, an error report and the visual tree of a view. See [MCP server](docs/mcp.md).

## Documentation

| Page | Content |
|---|---|
| [Preview window](docs/preview-window.md) | The toolbar, keyboard shortcuts, design data, the control gallery, and the settings. |
| [Snapshots and checks](docs/snapshots.md) | All command options, the layout check, the comparison, and the exit codes. |
| [MCP server](docs/mcp.md) | The tools for agents and their parameters. |
| [How AxView works](docs/how-it-works.md) | Libraries without a desktop app, NuGet packages, and the copy of the app output. |
| [Contributing](CONTRIBUTING.md) | Build AxView, run the checks, and the rules for a change. |
| [Changelog](CHANGELOG.md) | The notable changes of each version. |

## Help

Report a problem or ask a question in a [GitHub issue](https://github.com/daniel-kindl/axview/issues).
Report a vulnerability in private, as [SECURITY.md](SECURITY.md) tells you.

## License

[MIT](LICENSE)
