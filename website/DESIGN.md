---
name: AxView website
description: You and your agent look at the same view, side by side.
# Each value comes from src/styles/global.css.
colors:
  ground: '#141519'
  surface: '#1E1F23'
  raised: '#2B2D33'
  border: '#36383F'
  text: '#E8E9EC'
  muted: '#A6A9B2'
  accent: '#7CC4FF'
  button: '#1D5FBF'
  button-bright: '#2A6FD3'
  bad: '#FF9B7A'
  good: '#9FE8B5'
typography:
  display:
    fontFamily: 'Inter, sans-serif'
    fontWeight: 720
  body:
    fontFamily: 'Inter, sans-serif'
    fontSize: 17px
  code:
    fontFamily: 'JetBrains Mono, monospace'
    fontSize: 14px
---

# Design of the website

This design is for the page only. The [design of AxView](../DESIGN.md) has the logo and the colors of the windows.

## Story

AxView exists for two reasons: the author wanted a better preview, and wanted to let agents see their work.
The first screen shows both at once. A typo and its fix appear in the AxView window and in the output that an agent reads.

## Hierarchy

- The headline is the largest text. The product is the largest object. The controls come last.
- The page is dark only. Its colors are the colors of the AxView window. The pictures of the demo app are the brightest objects.
- One accent color, blue. The filled blue marks the main button and, brighter, the selected option. The light blue marks the flags.
- A headline stands alone, with no supporting sentence. Plain facts are only in the lists.

## Pictures

- Show real captures of the latest release, with the demo app in [demo/Ferry](demo/Ferry). Never draw a window.
- The output in a terminal block is real too. Only the file path is shorter, the JSON escapes are plain characters, and the exit code is written as `exit 1`.
- Never cut off a view or a control.
- Do not use material from the promotional film.

## Motion

- The typo and the fix alternate until the visitor chooses one. On a small screen, where the two sides are stacked, they do not alternate. A clip plays only in view and has a button.
- Nothing moves when the visitor asks for reduced motion.

## Decision log

- 2026-12-26, approved: you and your agent, side by side (mockup G1).
- 2026-12-26, rejected: frames of the promotional film as pictures.
- 2026-12-26, rejected: one page for each feature, with controls (first version of the showcase).
- 2026-12-26, rejected: one window that plays all features (mockup D).
- 2026-12-26, rejected: large command names on colored posters, in four palettes (mockup E).
- 2026-12-26, rejected: a work session that the scroll moves (mockup F).
- 2026-12-26, rejected: the reason for AxView as the headline (mockup G2).
- 2026-12-26, rejected: the product first, with four features to select (mockup G3).
- 2026-12-28, approved: the page is dark, with the colors of the AxView window. It replaces the light page with a blue accent.
