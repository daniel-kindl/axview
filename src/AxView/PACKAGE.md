# AxView

AxView shows a live preview of one Avalonia AXAML file of any project. When you save the file, AxView loads it again.

```sh
dotnet tool install --global axview
axview Views/MainView.axaml
```

- The preview runs on the runtime and the Avalonia version of your app: Avalonia 11 or 12, on .NET 8 or later.
- A snapshot mode writes PNG files for scripts and CI: `axview Views/MainView.axaml --snapshot main.png`.
- An MCP server gives agents a picture and a report of a view: `axview --mcp`.
- The tool needs the .NET 10 SDK. Build your app before you start the preview.

See the [documentation](https://github.com/daniel-kindl/axview#readme) for all options.
