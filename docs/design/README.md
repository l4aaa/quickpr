# Design language

QuickPR puts a lens over a pull request. The page stays quiet so that the line of code stands out. When in doubt, remove something around the code before making the code louder.

Approved on 30 December 2026. The dashboard is being restyled to it page by page.

- [preview.html](preview.html): every component and screen. Open it in a browser. It loads its two fonts from Google Fonts.
- [components.md](components.md): how to use each part.
- [tokens.css](tokens.css) and [components.css](components.css): the values and styles to build from. `web/src/tokens.css` is an exact copy of `tokens.css`: change both together.
- [reasons.md](reasons.md): why each choice was made, and how strong the support is.

## Principles

- **The code is the evidence.** In a finding, the line of code is the largest block. The message explains it and never replaces it.
- **Colour means attention.** Spend colour on what is running, failed or severe. Completed, skipped and queued reviews stay `ink-muted`.
- **Structure is felt, not seen.** Separate with space and the step from `ground` to `surface`. Use `line` only between rows. No boxes inside boxes.
- **Say that it can be wrong.** A small local model wrote the comments. Write "possible problem", never "error found".

## Colour

- `brand` fills large areas: the app bar and the sign-in page. Never use it behind a panel of data.
- The bar is ink so that blue is left for what can be clicked and what is running.
- `accent` marks what can be clicked, what is selected and what is running. One `primary` button per page.
- `signal`, the green of the lens handle, belongs to the logo and to brand areas. A chosen Helpful vote uses `positive`.
- `danger` and `caution` always come with an icon or meter and a word. No meaning rests on colour alone. In charts, Failed is also hatched.
- `danger` and `caution` differ in lightness as well as hue, so that High and Medium stay apart for red-green colour blindness. Keep them at least 8 apart in OKLab (times 100) for every simulated type, in both themes.
- Choose and change colours in OKLCH: set the lightness first, then the hue. Two colours with the same OKLCH lightness look about equally light. In HSL they do not.
- Charts use `chart-completed`, `chart-skipped` and `chart-failed`. The colour belongs to the outcome, so it never changes with the order or a filter. A chart with one series uses `chart-completed`.
- The dark theme is neutral, not navy, and has its own values. Do not derive it by inverting.

| Token | Light | Dark | Use |
| --- | --- | --- | --- |
| `ground` | `#f4f4f6` | `#101114` | Page background, behind every panel. |
| `surface` | `#ffffff` | `#191a1f` | Panels, tables, inputs, menus. |
| `surface-code` | `#f0f1f5` | `#0b0c0e` | Code blocks and inline code, inside a surface. |
| `line` | `#e3e4ea` | `#2b2d35` | Row separators and chart gridlines. Decorative only: never the sole edge of a control. |
| `line-control` | `#858a99` | `#737889` | Borders of inputs and secondary buttons, at least 3:1 on surface and ground. |
| `ink` | `#14161c` | `#eceef3` | Headings and body text on ground, surface and surface-code. |
| `ink-muted` | `#5a5f6d` | `#a4a9b7` | Secondary text, column headers, axis labels and quiet statuses on ground, surface and surface-code. |
| `brand` | `#1d1f27` | `#1d1f27` | The logo's ink. App bar and sign-in page, large areas only. |
| `brand-deep` | `#33363f` | `#25272d` | The lighter ink on brand areas: the app bar in the dark theme and the inside of the lens. |
| `app-bar` | `brand` | `brand-deep` | App bar background. In the dark theme it is lighter than the page and has a line below, so that it stays visible. |
| `on-brand` | `#ffffff` | `#ffffff` | Text and icons on brand, brand-deep and app-bar. |
| `accent` | `#1d4ed8` | `#93b4ff` | Links, selected tab, focus ring and running reviews on ground, surface, surface-code and accent-tint. Fill of the primary button. |
| `on-accent` | `#ffffff` | `#0d1a40` | Text on an accent fill. |
| `accent-tint` | `#e7edfd` | `#1d2847` | The highlighted line of code, hovered rows and pressed toggles. |
| `signal` | `#4ade80` | `#4ade80` | The green of the logo's handle. A shape on brand areas only: the live dot and the lens. Never text on a light surface. |
| `positive` | `#14713a` | `#5fe08f` | The Helpful vote when it is chosen, on surface and accent-tint. Always with its icon and word. |
| `danger` | `#94000c` | `#ff7f73` | Failed reviews, high severity and errors on ground, surface and danger-tint. Always with an icon and a word. |
| `danger-tint` | `#fdecea` | `#3a1d1b` | Background of an error message. |
| `caution` | `#8b6001` | `#fbd26b` | Medium severity on ground and surface. Always with its meter and word. |
| `chart-completed` | `#1d4ed8` | `#6b95ff` | Completed reviews, and any chart with a single series. |
| `chart-skipped` | `#8f94a3` | `#7d8292` | Skipped reviews. Grey on purpose: a skip is not news. |
| `chart-failed` | `#e2602a` | `#ec743e` | Failed reviews. |

## Type

- Inter for the interface, JetBrains Mono for code, paths, commits and globs. Ligatures are off, so that `<=` shows as the two characters that were written.
- One `title` per page. `heading` for sections and charts. `body` for anything meant to be read, at most 68 characters wide.
- `caption` at 14px is the smallest size for text. Only chart axes and legends use 13px. Sentence case everywhere. No capitals for decoration.
- Numbers in columns are right-aligned and use tabular figures.

| Style | Size | Weight | Use |
| --- | --- | --- | --- |
| display | 44px / 48px | 700 | Sign-in only. |
| title | 28px / 34px | 700 | One per page: the repository or pull request. |
| heading | 18px / 26px | 650 | Sections, charts and account names. |
| body | 16px / 25px | 400 | Messages, help and everything meant to be read. |
| label | 14px / 20px | 550 | Buttons, tabs, table cells and field labels. |
| caption | 14px / 20px | 400 | Metadata, help and column headers. The smallest size for text. |
| chart-label | 13px / 18px | 400 | Chart axes and legends only. |
| figure | 36px / 40px | 650 | The key numbers on the statistics page. |
| code | 14px / 24px | 450 | The line a finding is about. |
| code-small | 14px / 20px | 450 | File paths, commits and globs. |

## Layout

- Content is at most `page-width` wide, on `ground`, in `surface` panels with `radius-lg`.
- A repository page has a back link, a `title`, the tabs and then its content. The tabs keep their place on all three pages.
- Space from the scale only: `space-5` inside panels, `space-5` or `space-6` between them.
- Below 640px, tables become two-line rows and controls grow to 44px. The page never scrolls sideways. Code blocks do.

## States

- Hover: `accent-tint`. Focus: a solid 2px `accent` ring with a 2px gap, `on-brand` on `brand`. Selected: `accent` border on `accent-tint`.
- Only what floats casts a shadow: menus, tooltips and toasts use `shadow-float`.
- Every list has four designed states: loading, empty, failed and filled. Loading appears after one second. Empty appears only when the answer is in.
- A vote or a save is confirmed where it happened, with what it changes.
- Targets are at least 24px high and wide, or have that much space around them.
- Motion shows that something is running, nothing else. The spinner stops under reduced motion.

## Words

- Short and plain. Say what happened, then what to do: "Your feedback was not saved. Try again."
- Name the thing, not the system: "Skipped: draft", "Reviewing part 2 of 5".
- Buttons are verbs: Save, Add repositories. No exclamation marks and no emoji.

## Icons

- 16px line icons with a 1.75px stroke and round ends, in the colour of the word beside them. An icon never stands alone, except the lock with its title.
- The lens mark is [quickpr-mark.svg](quickpr-mark.svg). The circle is `brand`. In the app bar the mark stands on `app-bar` without it. Do not redraw or recolour it.

All repositories, reviews and numbers in the previews are examples.
