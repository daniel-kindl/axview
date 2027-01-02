# How AxView works

## Libraries without a desktop app

The library of a mobile app often has no desktop app. AxView then builds a small shell app and runs the preview in it.
The shell app references the library, `Avalonia.Desktop`, and `Avalonia.Themes.Fluent` in the Avalonia version of the library.

- The first preview takes longer, because AxView restores and builds the shell app.
- The preview uses the `Application` class of the library. Without one, it uses the Fluent theme, the theme variant,
  and the includes of the mobile app file that point into the library.
- The library needs a target framework without a platform, for example `net10.0`. A `net10.0-android` project cannot run on a desktop.
- The shell app is in `AxView/shell` in the local application data folder. AxView writes no file into your repository, except the `bin` and `obj` folders of the build.

When the repository has a desktop app that uses the library, AxView uses only that app, and builds it when it has no output.
When more than one app uses the library and none has a build, AxView lists them. Build the one that the preview must use.

## Packages from NuGet

AxView gets these packages in the Avalonia version of the app:

- `Avalonia.Markup.Xaml.Loader`. Apps do not usually ship the runtime XAML loader.
- `Avalonia.Themes.Simple`, when the app ships no Fluent or Simple theme. The AxView controls use it.

AxView takes the packages from the NuGet global packages folder:

1. The folder in `NUGET_PACKAGES`, when you set it.
2. `~/.nuget/packages`.
3. The folder that `dotnet nuget locals global-packages --list` shows. Thus a `globalPackagesFolder` setting in your user or machine NuGet config applies.

When a package is missing, AxView restores it with `dotnet restore`.

## Copy of the app output

The preview runs in a copy of the app output. Thus a build of the app can replace the files while the preview is open.
The copy is in `AxView/shadow` in the local application data folder, for example `%LOCALAPPDATA%\AxView\shadow` on Windows.
The first start copies the full output. A later start copies only the changed files.
The folder also has a JIT profile, `axview-host.jitprofile`. It makes the next start faster.
Each app output has one copy for each AxView window that is open at the same time.
You can delete the folder when no preview is open.
