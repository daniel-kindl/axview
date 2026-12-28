import assert from 'node:assert/strict';
import type { Server } from 'node:http';
import { after, before, test } from 'node:test';
import { chromium, type Browser, type BrowserContextOptions, type Page } from 'playwright';
import { serve } from './site.ts';

// Each side of the breakpoint, the narrowest phone and a wide screen.
const WIDTHS = [320, 390, 640, 820, 821, 1024, 1280, 1440, 1920, 2560];

let browser: Browser;
let server: Server;
let url: string;

before(async () => {
  ({ server, url } = await serve());
  // CI uses the Chrome of the runner image. Without CHROME, Playwright uses its own Chromium.
  const chrome = process.env['CHROME'];
  browser = await chromium.launch(chrome === undefined ? {} : { executablePath: chrome });
});

after(async () => {
  await browser.close();
  server.close();
});

async function open(
  width: number,
  height = 900,
  options: BrowserContextOptions = {},
): Promise<Page> {
  const page = await browser.newPage({
    viewport: { width, height },
    reducedMotion: 'reduce',
    ...options,
  });
  await page.goto(url, { waitUntil: 'load' });
  if (options.javaScriptEnabled !== false) await page.evaluate(() => document.fonts.ready);
  return page;
}

const button = (page: Page, name: string) => page.getByRole('button', { name, exact: true });

void test('the page loads each file, and only from its own host', async () => {
  const page = await browser.newPage();
  const problems: string[] = [];
  page.on('request', (request) => {
    if (!request.url().startsWith(url)) problems.push(`other host: ${request.url()}`);
  });
  page.on('response', (response) => {
    if (!response.ok()) problems.push(`${String(response.status())}: ${response.url()}`);
  });
  page.on('pageerror', (error) => problems.push(error.message));
  await page.goto(url);
  for (const image of await page.locator('img:visible').all()) {
    await image.scrollIntoViewIfNeeded();
    await image.evaluate((element: HTMLImageElement) => element.decode());
  }
  assert.deepEqual(problems, []);
  await page.close();
});

void test('no text is cut off at any width', async () => {
  for (const width of WIDTHS) {
    const page = await open(width);
    for (const moment of ['Save a typo', 'Fix it']) {
      await button(page, moment).click();
      const problems = await page.evaluate(() => {
        const found: string[] = [];
        const limit = document.documentElement.clientWidth;
        if (document.documentElement.scrollWidth > limit) found.push('the page scrolls sideways');
        for (const element of document.querySelectorAll(
          'h1, h2, h3, p, li, a, button, pre, code',
        )) {
          const name = element.textContent.trim().slice(0, 30);
          const panel = element.closest('[data-panel]')?.getBoundingClientRect();
          const range = document.createRange();
          range.selectNodeContents(element);
          for (const box of range.getClientRects()) {
            const right = panel?.right ?? limit;
            const bottom = panel?.bottom ?? Infinity;
            if (box.left < (panel?.left ?? 0) || box.right > right || box.bottom > bottom) {
              found.push(`cut off: ${name}`);
            }
          }
        }
        return [...new Set(found)];
      });
      assert.deepEqual(problems, [], `${moment} at ${String(width)} px`);
    }
    await page.close();
  }
});

void test('the first screen shows the headline, the download and both sides', async () => {
  const page = await open(1440, 900);
  for (const name of ['h1', '[data-get]', '[data-side="you"]', '[data-side="agent"]']) {
    const box = await page.locator(name).first().boundingBox();
    assert.ok(box !== null && box.y >= 0 && box.y + box.height <= 900, name);
  }
  await page.close();
});

void test('you and the agent see the same typo and the same fix', async () => {
  for (const width of [390, 1440]) {
    const page = await open(width);
    const agent = page.locator('[data-side="agent"]');
    const you = page.locator('[data-side="you"] img:visible');
    const height = (await agent.boundingBox())?.height;
    assert.match(await agent.innerText(), /exit 1[\s\S]*RenderFailed[\s\S]*"Line": 20/);
    assert.match((await you.getAttribute('alt')) ?? '', /error/i);

    await button(page, 'Fix it').click();
    assert.match(await agent.innerText(), /exit 0/);
    assert.doesNotMatch(await agent.innerText(), /RenderFailed/);
    assert.ok(await agent.getByRole('img').isVisible());
    assert.doesNotMatch((await you.getAttribute('alt')) ?? '', /error/i);
    assert.equal(await button(page, 'Fix it').getAttribute('aria-pressed'), 'true');
    assert.equal((await agent.boundingBox())?.height, height, 'the panel changes its height');
    await page.close();
  }
});

void test('the size and the theme change the picture and the command', async () => {
  const page = await open(1440);
  const command = page.locator('[data-command]');
  const picture = page.locator('[data-stage] img:not([hidden])');
  const seen = new Set<string>();
  for (const size of ['Desktop', 'Tablet', 'Phone']) {
    for (const theme of ['Light', 'Dark']) {
      await button(page, size).click();
      await button(page, theme).click();
      assert.equal(await picture.count(), 1);
      await picture.evaluate((element: HTMLImageElement) => element.decode());
      seen.add(await picture.evaluate((element: HTMLImageElement) => element.currentSrc));
      assert.match(
        await command.innerText(),
        new RegExp(`^\\$ axview .* --size ${size} --theme ${theme}$`),
      );
      const alt = (await picture.getAttribute('alt')) ?? '';
      assert.match(alt, new RegExp(`${size}.*${theme}`, 'i'));
    }
  }
  assert.equal(seen.size, 6);
  await page.close();
});

void test('the typo and the fix alternate until the visitor chooses one', async () => {
  const page = await browser.newPage({
    viewport: { width: 1440, height: 900 },
    reducedMotion: 'no-preference',
  });
  await page.clock.install();
  await page.goto(url);
  const pressed = (name: string) => button(page, name).getAttribute('aria-pressed');
  assert.equal(await pressed('Save a typo'), 'true');
  await page.clock.runFor(5000);
  assert.equal(await pressed('Fix it'), 'true');
  await button(page, 'Save a typo').click();
  await page.clock.runFor(20_000);
  assert.equal(await pressed('Save a typo'), 'true');
  await page.close();
});

void test('a clip plays in view, and its button stops it', async () => {
  const page = await open(1440, 900, { reducedMotion: 'no-preference' });
  for (const clip of await page.locator('[data-clip]').all()) {
    await clip.scrollIntoViewIfNeeded();
    const paused = (): Promise<boolean> =>
      clip.locator('video').evaluate((video: HTMLVideoElement) => video.paused);
    await clip.getByRole('button', { name: /^Pause/ }).click();
    assert.equal(await paused(), true);
    await clip.getByRole('button', { name: /^Play/ }).click();
    await clip.getByRole('button', { name: /^Pause/ }).waitFor();
    assert.equal(await paused(), false);
  }
  await page.close();
});

void test('nothing moves when the visitor asks for reduced motion', async () => {
  const page = await browser.newPage({
    viewport: { width: 1440, height: 900 },
    reducedMotion: 'reduce',
  });
  await page.clock.install();
  await page.goto(url);
  await page.clock.runFor(20_000);
  assert.equal(await button(page, 'Save a typo').getAttribute('aria-pressed'), 'true');
  for (const clip of await page.locator('[data-clip]').all()) {
    await clip.scrollIntoViewIfNeeded();
    await clip.getByRole('button', { name: /^Play/ }).waitFor();
    assert.equal(await clip.locator('video').evaluate((v: HTMLVideoElement) => v.paused), true);
  }
  assert.equal(await page.evaluate(() => document.getAnimations().length), 0);
  await page.close();
});

void test('without scripts the page shows one moment and no dead buttons', async () => {
  const page = await open(1440, 900, { javaScriptEnabled: false });
  assert.equal(await page.locator('button:visible').count(), 0);
  assert.equal(await page.locator('[data-side="you"] img:visible').count(), 1);
  assert.equal(await page.locator('[data-stage] img:visible').count(), 1);
  assert.ok(await page.locator('[data-command]').isVisible());
  await page.close();
});

void test('text has enough contrast', async () => {
  const page = await open(1440);
  for (const moment of ['Save a typo', 'Fix it']) {
    await button(page, moment).click();
    const problems = await page.evaluate(() => {
      const parse = (color: string): number[] => (color.match(/[\d.]+/g) ?? []).map(Number);
      const luminance = (color: string): number => {
        const [red = 0, green = 0, blue = 0] = parse(color).map((part) => {
          const value = part / 255;
          return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
        });
        return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
      };
      const found = new Set<string>();
      const names = 'h1, h2, h3, p, li, a, b, button, pre, pre span, code, footer span';
      for (const element of document.querySelectorAll(names)) {
        let behind: Element | null = element;
        let fill = 'rgb(255, 255, 255)';
        while (behind !== null) {
          const color = getComputedStyle(behind).backgroundColor;
          if (parse(color)[3] !== 0) {
            fill = color;
            break;
          }
          behind = behind.parentElement;
        }
        const one = luminance(getComputedStyle(element).color);
        const two = luminance(fill);
        const ratio = (Math.max(one, two) + 0.05) / (Math.min(one, two) + 0.05);
        if (ratio < 4.5) {
          found.add(`${element.textContent.trim().slice(0, 30)}: ${ratio.toFixed(2)}`);
        }
      }
      return [...found];
    });
    assert.deepEqual(problems, []);
  }
  await page.close();
});

void test('the selected option stands out from the other options', async () => {
  const page = await open(1440);
  const ratios = await page.evaluate(() => {
    const luminance = (element: Element): number => {
      const parts = getComputedStyle(element).backgroundColor.match(/[\d.]+/g) ?? [];
      const [red = 0, green = 0, blue = 0] = parts.map((part) => {
        const value = Number(part) / 255;
        return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
      });
      return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
    };
    return [...document.querySelectorAll('.choice')].map((choice) => {
      const selected = choice.querySelector('[aria-pressed="true"]');
      return selected === null ? 0 : (luminance(selected) + 0.05) / (luminance(choice) + 0.05);
    });
  });
  assert.equal(ratios.length, 3);
  for (const ratio of ratios) assert.ok(ratio >= 3, ratio.toFixed(2));
  await page.close();
});

void test('the report stays while the two sides are stacked', async () => {
  const page = await browser.newPage({
    viewport: { width: 390, height: 844 },
    reducedMotion: 'no-preference',
  });
  await page.clock.install();
  await page.goto(url);
  await page.clock.runFor(5_000);
  assert.equal(await button(page, 'Save a typo').getAttribute('aria-pressed'), 'true');
  await page.close();
});

void test('the button of a clip does not cover the clip on a small screen', async () => {
  const page = await open(390, 844);
  for (const clip of await page.locator('[data-clip]').all()) {
    const video = await clip.locator('video').boundingBox();
    const play = await clip.getByRole('button').boundingBox();
    assert.ok(video !== null && play !== null && play.y >= video.y + video.height);
  }
  await page.close();
});
