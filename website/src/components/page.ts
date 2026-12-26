const MOMENT_MS = 4500;

const calm = matchMedia('(prefers-reduced-motion: reduce)');
// The breakpoint of global.css where the two sides are stacked.
const stacked = matchMedia('(max-width: 820px)');

function press(buttons: readonly HTMLButtonElement[], chosen: string): void {
  for (const button of buttons)
    button.setAttribute('aria-pressed', String(button.value === chosen));
}

/** The typo and the fix alternate until the visitor chooses one of them. */
function startMoments(root: HTMLElement): void {
  const buttons = [...root.querySelectorAll('button')];
  const show = (moment: string): void => {
    root.dataset['moment'] = moment;
    press(buttons, moment);
  };
  const timer = calm.matches
    ? undefined
    : setInterval(() => {
        // One side is out of view then, and the text would change under the reader.
        if (stacked.matches) return;
        show(root.dataset['moment'] === 'typo' ? 'fixed' : 'typo');
      }, MOMENT_MS);
  for (const button of buttons) {
    button.addEventListener('click', () => {
      clearInterval(timer);
      show(button.value);
    });
  }
}

/** The size and the theme select the snapshot, and the command shows them. */
function startCases(root: HTMLElement): void {
  const chosen = new Map([
    ['size', 'Desktop'],
    ['theme', 'Light'],
  ]);
  const show = (): void => {
    const size = chosen.get('size') ?? '';
    const theme = chosen.get('theme') ?? '';
    for (const picture of root.querySelectorAll<HTMLElement>('[data-case]')) {
      picture.hidden = picture.dataset['case'] !== `${size} ${theme}`;
    }
    for (const [option, value] of chosen) {
      const word = root.querySelector(`[data-value="${option}"]`);
      if (word !== null) word.textContent = value;
    }
  };
  for (const group of root.querySelectorAll<HTMLElement>('[data-option]')) {
    const buttons = [...group.querySelectorAll('button')];
    for (const button of buttons) {
      button.addEventListener('click', () => {
        chosen.set(group.dataset['option'] ?? '', button.value);
        press(buttons, button.value);
        show();
      });
    }
  }
}

/** A clip plays while it is in view, unless the visitor stopped it or asked for reduced motion. */
function startClip(root: HTMLElement): void {
  const video = root.querySelector('video');
  const button = root.querySelector('button');
  if (video === null || button === null) return;
  let wanted = !calm.matches;
  const play = (): void => {
    // The browser can refuse to play, for example to save power. The poster and the button stay.
    video.play().catch(() => undefined);
  };
  const label = (): void => {
    const action = video.paused ? 'Play' : 'Pause';
    button.textContent = action;
    button.setAttribute('aria-label', `${action}: ${button.dataset['name'] ?? ''}`);
  };
  video.addEventListener('play', label);
  video.addEventListener('pause', label);
  button.addEventListener('click', () => {
    wanted = video.paused;
    if (wanted) play();
    else video.pause();
  });
  new IntersectionObserver((entries) => {
    const visible = entries.at(-1)?.isIntersecting ?? false;
    if (visible && wanted) play();
    else video.pause();
  }).observe(root);
}

for (const root of document.querySelectorAll<HTMLElement>('[data-moment]')) startMoments(root);
for (const root of document.querySelectorAll<HTMLElement>('[data-cases]')) startCases(root);
for (const root of document.querySelectorAll<HTMLElement>('[data-clip]')) startClip(root);
