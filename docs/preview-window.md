# Preview window

[Errors and builds](#save-build-and-errors) · [Inspect](#inspect-an-element) · [Shortcuts](#keyboard-shortcuts) · [DataContext](#datacontext-of-a-preview) · [Control gallery](#control-gallery) · [Settings](#settings)

`axview <file.axaml>` opens the preview of the file. `axview` alone opens the start window with the recent files.
AxView uses the app output in the `bin` folder of the app project, so build the app first.

| Part | What it does |
|---|---|
| File list | Shows the AXAML files of the project in folder groups. A click shows the file in the same window. A file that did not load has the mark "Error". |
| Folder button | Opens a file of any project. |
| Theme, size, zoom, DataContext | The lists in the toolbar. The theme is Default, Light or Dark. The size is Fit, Phone, Tablet, Desktop or Custom. The zoom goes from 25 % to 400 %. |
| Inspect button | Lets you click an element of the preview. See [Inspect an element](#inspect-an-element). |
| Pin button | Keeps the window above the other windows. |
| Sun button | Changes the AxView window between light and dark. The preview does not change. A second click makes the window follow the system again. |
| Gear button | Opens the [settings](#settings). |
| Status bar | Shows the render time, the file, and the Avalonia version. The tooltip of the version shows the folder of the app output. |

![The preview size changes from Fit to Phone, Tablet, and Desktop. The view changes its layout at each width.](images/sizes.gif)

## Save, build and errors

- After a save, the preview keeps the selected tab and the scroll position.
- A change of a C# or `.resx` file builds the app. The window stays open and shows the old view until the new one is ready. Then the preview starts at the first tab. The cancel button in the status bar stops the build.
- A change of App.axaml or of a `StyleInclude` or `ResourceInclude` file updates the preview.
- An error shows below the preview, with a button that copies it. The last good view stays visible, but pale.

## Inspect an element

A light frame shows the element below the pointer. Click it to see its type and its line in the AXAML file, and these values:

- Layout: the size, the alignment, the margin, the padding, and the place in a `Grid`, a `DockPanel` or a `Canvas`.
- Look: the colors, the border, the corner radius, and the opacity.
- Text: the font, its size and weight, the alignment, and the wrapping.
- Element: the style classes, and the type of the DataContext.

A value without an effect does not show, for example an opacity of 1.
After a save, the panel shows the new values. The line needs a later Avalonia version than 11.0.

![In inspect mode, a light frame follows the pointer. A click on a time opens the panel with its line, size, color and font size.](images/inspect.gif)

## Keyboard shortcuts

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

## DataContext of a preview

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

## Control gallery

Click "Control gallery" in the file list. The gallery shows the common controls with the styles of the app.
Each section has one row for each variant and one column for each state.

![The control gallery. The Buttons section has rows for the style classes of the app, Button .primary and Button .quiet. Then the gallery scrolls through the other sections.](images/gallery.gif)

- The states are normal, pointer over, pressed, focus, disabled, and error.
- The gallery sets the pseudo-classes, for example `:pointerover`. Only the normal column takes input.
- Each style class of the app on a gallery control gets a row, for example `Button .primary`.
- Each control theme with a key in the app resources gets a row, for example `Button {PillButton}`.
- A control that fails in layout shows its error in its cell. The other cells stay.

The gallery cannot show a state that needs a real popup or real focus, for example an open ComboBox or a focus adorner.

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

A [snapshot](snapshots.md) does not read the settings file. Thus `RunAppStartup` and `SetDesignMode` apply only to the preview window.
