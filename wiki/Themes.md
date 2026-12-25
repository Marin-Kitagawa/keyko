# Themes

Keyko ships with **seven pastel themes** plus the original **Classic** (Dark / Light) look. Switching happens live in **Settings → Appearance**: tap a theme tile and every open window re-skins immediately — no restart, no lost shortcuts.

![The theme picker in Settings → Appearance](screenshots/settings-themes.png)

## Choosing a theme

1. Open **Settings** (sidebar, the gear in the title bar, or `Ctrl+,`).
2. Under **Appearance**, tap one of the theme tiles: Vanity Desk, Ribbon Scrapbook, Cherry Ribbon, Pillowfort, Strawberry Milk Café, Wildflower Press, Bubblegum Chrome, or Classic.
3. The choice is saved at once as `"Skin"` in `config.json`.
4. Optional: pick one of the ten **Accent override** swatches below the tiles to replace the theme's signature gradient. (Dark/Light, follow-system and Glass tint are Classic-only options.)

| Theme | `Skin` id | Personality | Signature details |
| --- | --- | --- | --- |
| **Vanity Desk** | `vanity` | Powder-soft ivory, blush and rose (default) | Raised porcelain keycaps, rose glass tint |
| **Ribbon Scrapbook** | `scrapbook` | Cream paper, butter chips, sticker labels | Paper-coloured surfaces, butter active chips, label keycaps |
| **Cherry Ribbon** | `cherry` | Dark cherry sidebar, blush paper, wine accents | Deep cherry navigation panel with cream text, wine chips |
| **Pillowfort** | `pillowfort` | Pastel lavender sky, blossom and mint | Pill-shaped keycaps and buttons, puffy radii |
| **Strawberry Milk Café** | `cafe` | Warm milk, strawberry and cream | Chunkier card radii, strawberry chips, thick keycaps |
| **Wildflower Press** | `wildflower` | Cottagecore ivory, sage/moss and honey | Moss active navigation pill, honey keycaps |
| **Bubblegum Chrome** | `bubblegum` | Lilac Y2K gloss, bubblegum and aqua | Embossed pill keycaps, 2px glossy card borders |
| **Classic** | `classic` | The original glass: Dark or Light | Sun/moon title-bar toggle, ten accents, follow-system-theme |

## Gallery

<table>
<tr>
<td width="50%"><img src="screenshots/themes/vanity.png" alt="Vanity Desk theme"><br><b>Vanity Desk</b></td>
<td width="50%"><img src="screenshots/themes/scrapbook.png" alt="Ribbon Scrapbook theme"><br><b>Ribbon Scrapbook</b></td>
</tr>
<tr>
<td><img src="screenshots/themes/cherry.png" alt="Cherry Ribbon theme"><br><b>Cherry Ribbon</b></td>
<td><img src="screenshots/themes/pillowfort.png" alt="Pillowfort theme"><br><b>Pillowfort</b></td>
</tr>
<tr>
<td><img src="screenshots/themes/cafe.png" alt="Strawberry Milk Cafe theme"><br><b>Strawberry Milk Café</b></td>
<td><img src="screenshots/themes/wildflower.png" alt="Wildflower Press theme"><br><b>Wildflower Press</b></td>
</tr>
<tr>
<td><img src="screenshots/themes/bubblegum.png" alt="Bubblegum Chrome theme"><br><b>Bubblegum Chrome</b></td>
<td><b>Classic</b><br>The original dark and light glass look. Toggle Dark/Light with the sun/moon button in the title bar or under Settings → Appearance; enable <i>Follow the Windows dark/light setting</i> to switch automatically.</td>
</tr>
</table>

The design directions behind the themes are visible in `design-mockups-v3.html` (open it in a browser) and previewed in `screenshots/mockups-v3/`.

## What a theme changes

- **Palette and backdrop** — each pastel theme paints its own opaque pastel gradient backdrop (`Base1`→`Base3`) behind the chrome, plus text roles, cards, inputs, chips, keycaps, borders, scrollbars and status colours. The desktop acrylic material is kept for **Classic**; light tints over the desktop acrylic read gray, so pastel themes never use it.
- **Accent** — each theme brings its own primary-button gradient and an automatic foreground colour (white on deep accents, dark plum on light pastels).
- **Details** — per-theme radii and keycap treatments, plus these special cases: the dark cherry sidebar on Cherry Ribbon, moss active navigation on Wildflower Press, glossy 2px card borders on Bubblegum Chrome.
- **Fonts stay the same everywhere** — Parisienne headings, Pristina body, Ruthie meta, Tangerine keycaps (see [Credits](Credits)).

## Accent override and Classic-only options

- **Accent override** — the ten accent swatches work on every theme and on Classic. Selecting a theme resets `Accent1` / `Accent2` to that theme's signature accent; choosing a swatch afterwards overrides only the gradient while keeping the theme's palette. If a custom accent is very light, Keyko automatically switches primary-button text to a dark ink for contrast.
- **Classic-only options** — Dark/Light, *Follow the Windows dark/light setting* and the **Glass tint** slider (0.30–0.95 acrylic tint opacity) appear only while **Classic** is selected. The pastel themes are single-look light palettes with their own opaque gradient backdrop, so the title-bar sun/moon button and these three controls are hidden for them. Your Classic choices are remembered for when you switch back.

## In `config.json`

```json
{
  "Skin": "cherry",
  "Theme": "Dark",
  "Accent1": "#A33359",
  "Accent2": "#7E2F49",
  "GlassTintOpacity": 0.88
}
```

- `Skin` accepts `vanity`, `scrapbook`, `cherry`, `pillowfort`, `cafe`, `wildflower`, `bubblegum` or `classic`. `Theme`, `FollowSystemTheme` and `GlassTintOpacity` are read by Classic only; `Accent1` / `Accent2` apply to every theme.
- A config written before themes existed has no `Skin` key: Keyko adopts **Vanity Desk** and its default accent and tint automatically on first load.
- Hand-editing is fine — run `Keyko.exe reload` or restart to apply. Full field list: [Configuration reference](Configuration-Reference).

## Adding a theme (developers)

1. Add a `SkinDefinition` to `src/Keyko/Services/Skins.cs` (colours are ARGB hex strings; `PreviewA` / `PreviewB` / `PreviewInk` drive the Settings tile).
2. Optional flourishes: add `Window.skin-<id> …` style rules at the bottom of `src/Keyko/Themes/Glass.axaml`.
3. The Settings picker, preview tile, CLI-visible config and persistence pick the new skin up automatically.
4. Run `Keyko.exe --selftest` and open Settings to check contrast and the tile preview.
