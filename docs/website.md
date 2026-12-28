# Website

`website/` is the public page at <https://daniel-kindl.github.io/axview/>, a static Astro site.
It is separate from the AxView build and from its full check. The [website design](../website/DESIGN.md) gives its look.
A push to `main` that changes the website deploys it.

## Change it

The Node.js version is in [.node-version](../.node-version).

```sh
cd website
npm ci
npx playwright install chromium-headless-shell
npm run check
```

`npm run check` runs the type check, the lint, the format check, the build and the tests (about 20 s).
The tests open the built page in Chromium, or in the browser that `CHROME` names.
`npm run dev` serves the page while you change it.

## Update it for a release

The page describes the latest release. When a release changes a window, an output or a feature on the page, change the text and make the pictures again.

1. Build the demo app: `dotnet build` in `website/demo/Ferry`.
2. In that folder, make the snapshots. The names of the files in `website/src/assets/screens` give the view, the size and the theme. For example, `desktop-dark.webp` is `axview Views/DeparturesView.axaml --snapshot desktop-dark.png --size Desktop --theme Dark`.
3. Record the preview window in its dark theme for `window-*`, `preview-*` and the clips. For the typo, remove the last quote of `Text="Gate"` in `Views/TicketView.axaml`, and save. For the C# clip, change the times in `ViewModels/TicketViewModel.cs`.
4. Convert the pictures to WebP and the clips to WebM (VP9). Make `website/public/social.png` (1200×630) again when the window or the headline changes.
5. Correct the outputs and the `alt` texts in `website/src`.
6. Do the install steps of the page with the archive of the release.
