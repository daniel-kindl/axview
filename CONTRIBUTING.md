# Contributing

## Build

You need the .NET 10 SDK. On Linux, also install the fontconfig library, for example the `libfontconfig1` package.

```sh
git clone https://github.com/daniel-kindl/axview.git
cd axview
dotnet build
```

The build writes the `axview` command (`axview.exe` on Windows) and `axview.dll` into `src/AxView/bin/Debug/net10.0`.
The two host builds are in the `host` and `host12` folders next to it.
Start the preview of a view:

```sh
dotnet src/AxView/bin/Debug/net10.0/axview.dll <file.axaml>
```

## Check

Run the full check before you open a pull request:

```sh
dotnet restore --locked-mode
dotnet build --no-restore
dotnet test --no-build
dotnet format --no-restore --verify-no-changes --severity info
```

On Linux and macOS, `./check.sh` runs the same commands, with the tests and the format check at the same time.

A warning is an error in the build.
CI runs the same checks and the package checks in [verify.yml](.github/workflows/verify.yml) on each pull request. The required check is `verify`.
[AGENTS.md](AGENTS.md#verification) has the faster checks for one part, and tells how to find the cause of a failure.

## Change

- Read [docs/agents/CODING.md](docs/agents/CODING.md) before you change C# code, and [DESIGN.md](DESIGN.md) before you change the look.
- Use a short-lived branch from `main`, and [conventional commits](https://www.conventionalcommits.org/en/v1.0.0/).
- A task that is not done is a [GitHub issue](https://github.com/daniel-kindl/axview/issues). `TODO.md` is only the historical list.
- The [dkstack](https://github.com/daniel-kindl/dkstack) skills govern planning, implementation, testing, review, and versions.

| To learn about | Read |
|---|---|
| The projects of the solution | [AGENTS.md](AGENTS.md#product) |
| The reasons for the project layout | [ADR 0001](docs/adr/0001-host-protocol-as-linked-source.md) and [ADR 0002](docs/adr/0002-one-host-build-per-avalonia-major-version.md) |
| The words of the project | [GLOSSARY.md](GLOSSARY.md) |
| The website | [docs/website.md](docs/website.md) |
| Versions and releases | [docs/RELEASE.md](docs/RELEASE.md) |

## Packages

Package versions are in `Directory.Packages.props`.
The build stops when NuGet audit reports a high or critical advisory.
Dependabot checks NuGet packages, GitHub Actions, and the npm packages of the website each week.
[dependabot.yml](.github/dependabot.yml) lists the updates that Dependabot does not make, with the reasons. For example, the Avalonia 11 host stays on the Avalonia 11.0 API.

## Archives and the .NET tool

The script needs PowerShell 7. It writes to `artifacts/`.

```sh
pwsh ./pack.ps1 all    # the source archive, the binary archive and the tool package
pwsh ./pack.ps1 tool   # only the tool package
```

To install the tool package from the folder:

```sh
dotnet tool install --global axview --prerelease --source "$PWD/artifacts"
```

To install a newer build, run `dotnet tool update` with the same options.
