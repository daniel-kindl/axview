# Versions and releases

AxView uses [MinVer](https://github.com/adamralph/minver).
MinVer gives the version from the latest git tag in the history of HEAD.
The version obeys [SemVer 2.0](https://semver.org).

## Tags

Put `v` before the version. Use an annotated tag.

| Tag | Use |
|---|---|
| `v1.3.0-beta.1` | A feature build for a test. |
| `v1.3.0-rc.1` | A release candidate. |
| `v1.3.0` | A release. |
| `v1.2.1` | A hotfix of `v1.2.0`. |

- Put a dot before the number of a pre-release: `rc.10` comes after `rc.2`. `rc10` comes before `rc2`.
- Pre-release words sort in alphabetical order: `alpha` < `beta` < `rc`. A release comes after all its pre-releases.
- Do not move or delete a tag after you push it.

## Versions between tags

| HEAD | Version |
|---|---|
| On the tag `v1.2.0` | `1.2.0` |
| 3 commits after `v1.2.0` | `1.2.1-alpha.0.3` |
| 2 commits after `v1.3.0-rc.1` | `1.3.0-rc.1.2` |
| No tag in the history | `0.0.0-alpha.0.<commit count>` |
| No git work tree, for example the source archive | `0.0.0-source` |

The settings panel and the names of the binary archive and of the tool package show this version.

## Make a release

1. Make sure that `dotnet test` passes on HEAD.
2. Move the `Unreleased` entries of `CHANGELOG.md` to a section for the version, through a pull request.
3. Tag the merge commit: `git tag -a v1.3.0 -m "AxView 1.3.0"`.
4. Push the tag: `git push origin v1.3.0`.

The tag push starts the [release workflow](../.github/workflows/release.yml).
The workflow builds and tests the tag, and runs `./pack.ps1 all`.
Then it creates the GitHub release with the archives and the .NET tool package.
It does not publish the package on NuGet.
The release notes are the `CHANGELOG.md` section of the version.
A tag with a pre-release part, for example `v1.3.0-rc.1`, gives a pre-release.

To release a tag that you pushed before, start the workflow by hand: `gh workflow run release.yml -f tag=v1.3.0`.

To write the same files on your computer, run `./pack.ps1 all`. The script needs PowerShell 7.

## Publish the .NET tool on NuGet

A version on NuGet is permanent. You can hide it, but not delete it.

1. Download `axview.<version>.nupkg` from the GitHub release.
2. Try it: `dotnet tool install axview --tool-path /tmp/axview --version <version> --source <folder of the package>`.
3. Push it with your NuGet API key: `dotnet nuget push axview.<version>.nupkg --source https://api.nuget.org/v3/index.json --api-key <key>`.
4. After the first publish, change the install steps in `README.md`: the `--source` option is not necessary any more.

## Make a hotfix

1. Make a branch from the release tag: `git switch -c hotfix/1.2.1 v1.2.0`.
2. Fix the problem, and commit.
3. Tag the fix `v1.2.1`, and make the release.
4. Merge the hotfix branch into `main`.

## Clone for a build

MinVer needs the full history and the tags.
A shallow clone gives `0.0.0-alpha.0.1`. In CI, fetch all history, for example `fetch-depth: 0`.
