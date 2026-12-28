# MCP server for agents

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
