# Launcher overlay

Press the search hotkey (default `Ctrl+Alt+Space`) or choose **Quick search…** from the tray. The overlay is a borderless, topmost, focus-taking glass panel that closes on `Esc` or after running a result.

| Query shape | What the launcher does |
| --- | --- |
| `> command` | Runs `cmd /c command` hidden and closes. Example: `> ipconfig` or `> shutdown /a`. |
| Arithmetic | A hand-written recursive-descent parser evaluates addition, subtraction, multiplication, division, modulo (`%`), powers (`^`), parentheses, unary signs, constants `pi`, `e`, `tau`, and the functions `sqrt`, `cbrt`, `abs`, `round`, `floor`, `ceil`, `sin`, `cos`, `tan`, `ln` / `log`, `log10`. Enter copies the formatted result (up to 10 decimal places) and shows a toast. Division by zero, malformed input and plain words are rejected; loose input like `7 zip` is left to search. |
| URL or domain | Anything starting with `http(s)://` or matching a bare domain such as `github.com` or `example.com/path` gets an **Open …** row that launches the default browser (https is prepended when missing). |
| Anything else | Fuzzy-ranks enabled shortcuts by name, description, category, hotkey, abbreviation and target; then system actions by name; then Start Menu `.lnk` apps found under the user and common Start Menu folders. A **Search the web for “…”** row (Google) is always offered as a fallback. |

Ranking highlights: exact name 140, prefix 120, substring 80–100, word-start initials 60, ordered subsequence 20–35; favourites get `25 and launch count up to +20; system actions −5 and apps −8 relative to their match. The best 14 rows are shown, selected row outlined, double-click or +Enter` runs it.

Search shortcuts show their hotkey and category; system actions say **System action** (and run through the same `ActionRunner` with a toast); apps show **App**.
