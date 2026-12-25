# -*- coding: utf-8 -*-
"""Builds Keyko's branded diagrams (Diagram Design skill, `keyko` profile -> light skin).
Every diagram is an editorial HTML file with inline SVG; PNGs are exported separately."""
import os, io, html

OUT = os.path.dirname(os.path.abspath(__file__))  # write next to this script
os.makedirs(OUT, exist_ok=True)

# Keyko profile tokens (light skin)
INK = "#3C2A35"; PAPER = "#FBF6F0"; PAPER2 = "#F4ECE6"; MUTED = "#6E5364"; SOFT = "#7A5F70"
ACCENT = "#A63C6E"; ACCENT_TINT = "rgba(166,60,110,0.08)"; ACCENT_TINT2 = "rgba(166,60,110,0.12)"
LINK = "#3F6FA8"; INK05 = "rgba(60,42,53,0.05)"; RULE = "rgba(60,42,53,0.14)"; DASH = "rgba(60,42,53,0.24)"
SANS = "'Geist', system-ui, sans-serif"
MONO = "'Geist Mono', ui-monospace, monospace"
SERIF = "'Instrument Serif', Georgia, serif"
G_OPTS = ('<link href="https://fonts.googleapis.com/css2?family=Instrument+Serif:ital@0;1&family=Geist:wght@400;500;600'
          '&family=Geist+Mono:wght@400;500;600&family=Noto+Serif:ital@0;1&family=Noto+Sans+KR:wght@400;500;600'
          '&family=Noto+Serif+KR:wght@400&family=Noto+Sans+TC:wght@400;500;600&family=Noto+Serif+TC:wght@400&display=swap" rel="stylesheet">')

def w_est(text, size, factor=0.62, track=0.06):
    return len(text) * size * (factor + track)

def mask(cx, cy, text, size=8.5, color=MUTED, track=0.06, bg=PAPER, weight=None, family=MONO):
    w = w_est(text, size, 0.62, track) + 12
    h = 15
    wt = f' font-weight="{weight}"' if weight else ""
    return (f'<rect x="{cx - w/2:.1f}" y="{cy - h/2:.1f}" width="{w:.1f}" height="{h}" rx="2" fill="{bg}"/>'
            f'<text x="{cx}" y="{cy + size*0.36:.1f}" fill="{color}" font-size="{size}"{wt} font-family="{family}" '
            f'text-anchor="middle" letter-spacing="{track}em">{html.escape(text)}</text>')

def line(x1, y1, x2, y2, color=MUTED, sw=1.3, marker="arrow", start=False, dash=None):
    d = f' stroke-dasharray="{dash}"' if dash else ""
    m = f' marker-end="url(#{marker})"' if marker else ""
    s = f' marker-start="url(#{marker})"' if (start and marker) else ""
    return f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{color}" stroke-width="{sw}"{d}{s}{m}/>'

def path(d, color=MUTED, sw=1.3, marker="arrow", start=False, dash=None, fill="none"):
    da = f' stroke-dasharray="{dash}"' if dash else ""
    m = f' marker-end="url(#{marker})"' if marker else ""
    s = f' marker-start="url(#{marker})"' if (start and marker) else ""
    return f'<path d="{d}" fill="{fill}" stroke="{color}" stroke-width="{sw}"{da}{s}{m}/>'

def elbow(pts, r=8):
    """Orthogonal polyline with rounded corners; pts is a list of (x,y)."""
    d = f"M{pts[0][0]},{pts[0][1]}"
    for i in range(1, len(pts) - 1):
        x0, y0 = pts[i - 1]; x1, y1 = pts[i]; x2, y2 = pts[i + 1]
        # unit vectors
        dx1 = (x1 - x0); dy1 = (y1 - y0); l1 = abs(dx1) + abs(dy1)
        dx2 = (x2 - x1); dy2 = (y2 - y1); l2 = abs(dx2) + abs(dy2)
        rr = min(r, l1 / 2, l2 / 2)
        ax = x1 - (rr if dx1 > 0 else -rr if dx1 < 0 else 0)
        ay = y1 - (rr if dy1 > 0 else -rr if dy1 < 0 else 0)
        bx = x1 + (rr if dx2 > 0 else -rr if dx2 < 0 else 0)
        by = y1 + (rr if dy2 > 0 else -rr if dy2 < 0 else 0)
        d += f" L{ax:.1f},{ay:.1f} Q{x1},{y1} {bx:.1f},{by:.1f}"
    d += f" L{pts[-1][0]},{pts[-1][1]}"
    return d

def tag_chip(x, y, text, focal=False):
    w = w_est(text, 7, 0.62, 0.18) + 12
    fill = ACCENT_TINT2 if focal else INK05
    col = ACCENT if focal else SOFT
    return (f'<rect x="{x}" y="{y}" width="{w:.1f}" height="14" rx="2" fill="{fill}"/>'
            f'<text x="{x + 6:.1f}" y="{y + 10}" fill="{col}" font-size="7" font-weight="500" font-family="{MONO}" '
            f'letter-spacing="0.16em">{html.escape(text)}</text>')

def svg_defs(slug):
    return f'''<defs>
  <pattern id="dots" width="22" height="22" patternUnits="userSpaceOnUse"><circle cx="1" cy="1" r="0.9" fill="rgba(60,42,53,0.10)"/></pattern>
  <marker id="arrow" markerWidth="8" markerHeight="6" refX="7" refY="3" orient="auto"><polygon points="0 0, 8 3, 0 6" fill="{MUTED}"/></marker>
  <marker id="arrow-accent" markerWidth="8" markerHeight="6" refX="7" refY="3" orient="auto"><polygon points="0 0, 8 3, 0 6" fill="{ACCENT}"/></marker>
  <marker id="arrow-link" markerWidth="8" markerHeight="6" refX="7" refY="3" orient="auto"><polygon points="0 0, 8 3, 0 6" fill="{LINK}"/></marker>
  <marker id="arrow-open" markerWidth="9" markerHeight="7" refX="8" refY="3.5" orient="auto"><polyline points="0 0, 8 3.5, 0 7" fill="none" stroke="{MUTED}" stroke-width="1.2"/></marker>
</defs>'''

# --------------------------------------------------------------------------- node helpers
def node(x, y, w, h, tag, name, subs=None, focal=False, name_size=13, sub_size=9.3, rx=8):
    """Standard tagged box. subs: list of sublabel strings."""
    subs = subs or []
    fill = ACCENT_TINT if focal else "#FFFFFF"
    stroke = ACCENT if focal else INK
    out = [f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{fill}" stroke="{stroke}" stroke-width="1.1"/>']
    if tag:
        out.append(tag_chip(x + 12, y + 10, tag, focal))
    n = len(subs)
    block = name_size + (4 + n * 13.5 if n else 0)
    cy = y + (h + (14 if tag else 0)) / 2  # shift content slightly below tag if tag present
    cy = y + h / 2 + (7 if tag else 0)
    top = cy - block / 2
    ny = top + name_size
    out.append(f'<text x="{x + w/2}" y="{ny:.1f}" fill="{INK}" font-size="{name_size}" font-weight="600" font-family="{SANS}" text-anchor="middle">{html.escape(name)}</text>')
    for i, s in enumerate(subs):
        sy = ny + 14 + i * 13.5
        out.append(f'<text x="{x + w/2}" y="{sy:.1f}" fill="{SOFT}" font-size="{sub_size}" font-family="{MONO}" text-anchor="middle">{html.escape(s)}</text>')
    return "\n".join(out)

def field_node(x, y, w, h, tag, name, fields, focal=False, line_h=16, size=9.2, header_h=42):
    """Entity / module card with a header strip and mono field lines."""
    fill = ACCENT_TINT if focal else "#FFFFFF"
    stroke = ACCENT if focal else INK
    out = [f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="8" fill="{fill}" stroke="{stroke}" stroke-width="1.1"/>']
    out.append(f'<path d="M{x},{y+header_h} V{y+8} Q{x},{y} {x+8},{y} H{x+w-8} Q{x+w},{y} {x+w},{y+8} V{y+header_h} Z" fill="{ACCENT_TINT2 if focal else INK05}"/>')
    out.append(f'<line x1="{x}" y1="{y+header_h}" x2="{x+w}" y2="{y+header_h}" stroke="{RULE}" stroke-width="1"/>')
    out.append(tag_chip(x + 10, y + 8, tag, focal))
    out.append(f'<text x="{x + 12}" y="{y + 36}" fill="{INK}" font-size="13.5" font-weight="600" font-family="{SANS}">{html.escape(name)}</text>')
    for i, f in enumerate(fields):
        col = MUTED if f.startswith("→") else INK
        if f.startswith("# ") or f.startswith("→ "):
            out.append(f'<text x="{x + 14}" y="{y + header_h + 20 + i * line_h:.1f}" fill="{MUTED}" font-size="{size}" font-family="{MONO}">{html.escape(f)}</text>')
        else:
            out.append(f'<text x="{x + 14}" y="{y + header_h + 20 + i * line_h:.1f}" fill="{INK}" font-size="{size}" font-family="{MONO}">{html.escape(f)}</text>')
    return "\n".join(out)

def oval(x, y, w, h, name, sub=None, focal=False, rx=24, name_size=12.5, sub_size=9.2):
    fill = ACCENT_TINT if focal else "rgba(60,42,53,0.03)"
    stroke = ACCENT if focal else "rgba(60,42,53,0.45)"
    out = [f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{fill}" stroke="{stroke}" stroke-width="1.1"/>']
    if sub:
        out.append(f'<text x="{x+w/2}" y="{y + h/2 - 5:.1f}" fill="{INK}" font-size="{name_size}" font-weight="600" font-family="{SANS}" text-anchor="middle">{html.escape(name)}</text>')
        out.append(f'<text x="{x+w/2}" y="{y + h/2 + 11:.1f}" fill="{SOFT}" font-size="{sub_size}" font-family="{MONO}" text-anchor="middle">{html.escape(sub)}</text>')
    else:
        out.append(f'<text x="{x+w/2}" y="{y + h/2 + 4:.1f}" fill="{INK}" font-size="{name_size}" font-weight="600" font-family="{SANS}" text-anchor="middle">{html.escape(name)}</text>')
    return "\n".join(out)

def callout(x, y, lines, size=14, color=MUTED, anchor="start"):
    out = []
    for i, l in enumerate(lines):
        out.append(f'<text x="{x}" y="{y + i*(size+6)}" fill="{color}" font-size="{size}" font-style="italic" font-family="{SERIF}" text-anchor="{anchor}">{html.escape(l)}</text>')
    return "\n".join(out)

def footer(w, h, left="Keyko 1.5 · docs", right="diagram-design · keyko skin"):
    return (f'<text x="56" y="{h-14}" fill="{SOFT}" font-size="8" font-family="{MONO}" letter-spacing="0.08em">{html.escape(left)}</text>'
            f'<text x="{w-56}" y="{h-14}" fill="{SOFT}" font-size="8" font-family="{MONO}" letter-spacing="0.08em" text-anchor="end">{html.escape(right)}</text>')

def svg_wrap(slug, title, desc, w, h, body, eyebrow, heading, intro=None):
    return f'''<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <title>{html.escape(title)} · Keyko diagrams</title>
  {G_OPTS}
  <style>
    *, *::before, *::after {{ box-sizing: border-box; margin: 0; padding: 0; }}
    :root {{
      --color-paper: {PAPER}; --color-ink: {INK}; --color-muted: {MUTED}; --color-soft: {SOFT}; --color-accent: {ACCENT};
      --font-sans: {SANS}; --font-serif: {SERIF}; --font-mono: {MONO};
    }}
    body {{ font-family: var(--font-sans); background: var(--color-paper); color: var(--color-ink); min-height: 100vh; display: flex; align-items: center; justify-content: center; padding: 3rem 2rem; }}
    .frame {{ max-width: 1320px; width: 100%; }}
    .diagram-container {{ width: 100%; overflow-x: auto; }}
    .eyebrow {{ font-family: var(--font-mono); font-size: 0.66rem; font-weight: 500; letter-spacing: 0.18em; text-transform: uppercase; color: var(--color-muted); margin-bottom: 0.5rem; }}
    h1 {{ font-family: var(--font-serif); font-size: clamp(1.6rem, 2.2vw + 0.8rem, 2.25rem); font-weight: 400; letter-spacing: -0.01em; line-height: 1.15; color: var(--color-ink); margin-bottom: 0.5rem; }}
    .intro {{ font-size: 0.95rem; line-height: 1.55; color: var(--color-muted); max-width: 72ch; margin-bottom: 1.4rem; }}
    svg {{ width: 100%; min-width: {w}px; display: block; }}
    @media print {{ .diagram-container {{ overflow-x: visible; }} svg {{ min-width: 0; }} }}
  </style>
</head>
<body>
  <div class="frame">
    <p class="eyebrow">{html.escape(eyebrow)}</p>
    <h1>{html.escape(heading)}</h1>
    {f'<p class="intro">{html.escape(intro)}</p>' if intro else ''}
    <div class="diagram-container">
      <svg viewBox="0 0 {w} {h}" xmlns="http://www.w3.org/2000/svg" role="img" aria-labelledby="{slug}-title {slug}-desc">
        <title id="{slug}-title">{html.escape(title)}</title>
        <desc id="{slug}-desc">{html.escape(desc)}</desc>
        {svg_defs(slug)}
        <rect width="100%" height="100%" fill="{PAPER}"/>
        <rect width="100%" height="100%" fill="url(#dots)" opacity="0.45"/>
{body}
      </svg>
    </div>
  </div>
</body>
</html>
'''

def write(slug, htmltext):
    p = os.path.join(OUT, slug + ".html")
    with io.open(p, "w", encoding="utf-8", newline="\n") as f:
        f.write(htmltext)
    print("wrote", p, len(htmltext))

# =========================================================================== 1. ARCHITECTURE
def build_architecture():
    W, H = 1280, 720
    b = []
    # ---- node geometry
    A = (56, 112, 236, 108)     # Avalonia shell
    B = (56, 328, 236, 108)     # ViewModels
    C = (404, 244, 284, 224)    # Core services (focal)
    D = (832, 96, 272, 112)     # Win32
    E = (832, 328, 272, 112)    # config
    F = (832, 512, 272, 104)    # external
    # ---- arrows (first)
    b.append("<!-- connectors -->")
    # A <-> B (vertical, x=174)
    b.append(line(174, A[1] + A[3], 174, B[1], MUTED, 1.3, "arrow", start=True))
    # B -> C (horizontal, y=382)
    b.append(line(B[0] + B[2], 382, C[0], 382, MUTED, 1.3, "arrow"))
    # C -> D (up, then right)
    b.append(path(elbow([(560, C[1]), (560, 152), (D[0], 152)]), MUTED, 1.3, "arrow"))
    # C <-> E (horizontal, y=382? E center 384) use y=392
    b.append(line(C[0] + C[2], 392, E[0], 392, MUTED, 1.3, "arrow", start=True))
    # C -> F (down, right, into F left edge at y=564)
    b.append(path(elbow([(520, C[1] + C[3]), (520, 564), (F[0], 564)]), LINK, 1.4, "arrow-link"))
    # ---- labels on masks
    b.append(mask(174, 274, "data binding", 8.5))
    b.append(mask(342, 363, "calls", 8.5))
    b.append(mask(478, 192, "P/Invoke", 8.5))
    b.append(mask(758, 373, "load / save", 8.5))
    b.append(mask(668, 548, "launch · type · send · fetch", 8.5, LINK))
    # ---- nodes
    b.append(node(*A, "DESKTOP", "Avalonia shell", ["MainWindow · editor · launcher · toasts"]))
    b.append(node(*B, "MVVM", "ViewModels & commands", ["Main · Settings · Insights · About"]))
    b.append(node(*C, "SERVICES", "Core services", [
        "HotkeyService · ActionRunner",
        "ExpansionService · SchedulerService",
        "ForegroundMonitor · ClipboardRing",
        "CliService · ToastService"], focal=True))
    b.append(node(*D, "INTEROP", "Win32 & desktop", ["RegisterHotKey · SendInput", "keyboard hook · tray · shell URIs"]))
    b.append(node(*E, "DATA", "config.json", ["profiles · shortcuts · usage", "atomic save under %APPDATA%"]))
    b.append(node(*F, "EXTERNAL", "Apps, browser & scripts", ["programs · PowerShell scripts", "HTTP webhooks · websites"]))
    b.append(callout(56, 652, ["One process, several threads: UI, hotkey pump, keyboard hook, CLI pipe, scheduler and clipboard poller.",
                               "Win32 details stay behind Interop; every shortcut action flows through ActionRunner."]))
    b.append(footer(W, H, "Keyko 1.5 · architecture"))
    body = "\n".join(b)
    write("architecture", svg_wrap("architecture", "Keyko at a glance",
        "Architecture diagram: the Avalonia shell and view models call core services, which use Win32 through interop, persist to config.json and launch external apps, browsers and scripts.",
        W, H, body, "Architecture · Diagram Design", "Keyko at a glance",
        "One desktop process, four layers. The Avalonia shell never touches Win32 directly; core services own hotkeys, actions and scheduling, and everything durable lands in one JSON file."))

# =========================================================================== 2. HOTKEY FLOW
def build_hotkey_flow():
    W, H = 960, 600
    b = []
    cx = 370
    # arrows
    b.append("<!-- arrows -->")
    b.append(line(cx, 88, cx, 112, MUTED, 1.3, "arrow"))
    b.append(line(512, 168, 600, 168, MUTED, 1.3, "arrow"))
    b.append(line(cx, 224, cx, 268, ACCENT, 1.4, "arrow-accent"))
    b.append(line(cx, 326, cx, 360, MUTED, 1.3, "arrow"))
    b.append(line(cx, 424, cx, 462, ACCENT, 1.4, "arrow-accent"))
    # labels
    b.append(mask(556, 151, "NO", 8.5))
    b.append(mask(cx, 246, "YES", 8.5, ACCENT))
    # nodes
    b.append(oval(240, 32, 260, 56, "Hotkey pressed", "WM_HOTKEY lands on the pump thread"))
    # diamond
    b.append(f'<polygon points="{cx},112 {cx+142},168 {cx},224 {cx-142},168" fill="#FFFFFF" stroke="{INK}" stroke-width="1.1"/>')
    b.append(f'<text x="{cx}" y="165" fill="{INK}" font-size="12.5" font-weight="600" font-family="{SANS}" text-anchor="middle">Allowed now?</text>')
    b.append(f'<text x="{cx}" y="181" fill="{SOFT}" font-size="9.2" font-family="{MONO}" text-anchor="middle">awake · in scope</text>')
    b.append(oval(600, 140, 248, 56, "Ignored", "paused, excluded or wrong app"))
    b.append(node(236, 268, 268, 58, None, "Resolve the shortcut", ["id → ShortcutAction in the active profile"]))
    b.append(node(236, 360, 268, 64, None, "Run the action", ["ActionRunner · placeholders expanded"], focal=True))
    b.append(oval(222, 462, 296, 58, "Done", "toast · sound · run count · daily log"))
    b.append(callout(56, 556, ["Paused, excluded and out-of-scope shortcuts are dropped before anything reaches the UI thread."]))
    b.append(footer(W, H, "Keyko 1.5 · hotkey flow"))
    write("hotkey-flow", svg_wrap("hotkey-flow", "From keypress to action",
        "Flowchart: a pressed hotkey is checked for pause, exclusion and foreground-app scope; allowed shortcuts resolve, run through ActionRunner and report a toast with stats.",
        W, H, "\n".join(b), "Flowchart · Diagram Design", "From keypress to action",
        "The pump thread only checks scope and posts the shortcut id; the UI thread resolves the active profile's shortcut, runs it, and records feedback."))

# =========================================================================== 3. SEQUENCE
def build_sequence():
    W, H = 960, 600
    b = []
    actors = [(112, 112, "You"), (336, 152, "Win32 & shell"), (568, 196, "Hotkey pump thread"), (808, 224, "UI thread · ActionRunner")]
    lifelines = {a[2]: a[0] for a in actors}
    y_top, y_bot = 84, 520
    b.append("<!-- lifelines -->")
    for cx, w, name in actors:
        b.append(f'<rect x="{cx-w/2}" y="32" width="{w}" height="44" rx="6" fill="#FFFFFF" stroke="{INK}" stroke-width="1.1"/>')
        b.append(f'<text x="{cx}" y="58" fill="{INK}" font-size="12" font-weight="600" font-family="{SANS}" text-anchor="middle">{html.escape(name)}</text>')
        b.append(f'<line x1="{cx}" y1="{y_top}" x2="{cx}" y2="{y_bot}" stroke="{DASH}" stroke-width="1" stroke-dasharray="3,3"/>')
    # activation bars
    b.append(f'<rect x="{lifelines["Win32 & shell"]-4}" y="104" width="8" height="52" fill="rgba(60,42,53,0.06)" stroke="{MUTED}" stroke-width="0.8"/>')
    b.append(f'<rect x="{lifelines["Hotkey pump thread"]-4}" y="140" width="8" height="64" fill="rgba(60,42,53,0.06)" stroke="{MUTED}" stroke-width="0.8"/>')
    b.append(f'<rect x="{lifelines["UI thread · ActionRunner"]-4}" y="204" width="8" height="188" fill="rgba(60,42,53,0.06)" stroke="{MUTED}" stroke-width="0.8"/>')
    me, win, pump, ui = 112, 336, 568, 808
    # messages
    b.append(line(me + 4, 124, win - 6, 124, MUTED, 1.3, "arrow"))                               # 1 press
    b.append(line(win + 4, 144, pump - 6, 144, MUTED, 1.3, "arrow"))                           # 2 WM_HOTKEY
    # self-message on pump (check scope)
    b.append(path(f"M {pump+6} 170 H {pump+42} V 190 H {pump+6}", MUTED, 1.2, "arrow"))       # 3 check
    b.append(line(pump + 4, 212, ui - 6, 212, MUTED, 1.3, "arrow-open", dash="5,4"))           # 4 post (async)
    # UI self-message: expand + dispatch
    b.append(path(f"M {ui+6} 248 H {ui+34} V 268 H {ui+6}", MUTED, 1.2, "arrow"))             # 5 self
    b.append(line(ui - 4, 300, win + 6, 300, ACCENT, 1.4, "arrow-accent"))                     # 6 act on OS
    b.append(line(win - 4, 336, me + 6, 336, MUTED, 1.2, "arrow", dash="5,4"))                 # 7 result
    b.append(line(ui - 4, 382, me + 6, 382, MUTED, 1.2, "arrow", dash="5,4"))                  # 8 toast
    # labels (masks above lines)
    b.append(mask((me + win) / 2, 107, "press Ctrl+Alt+E", 8.5))
    b.append(mask((win + pump) / 2, 127, "WM_HOTKEY · id 1", 8.5))
    b.append(mask(pump + 106, 174, "check paused + scope", 8.5))
    b.append(mask((pump + ui) / 2, 195, "Dispatcher.Post(action)", 8.5))
    b.append(mask(ui - 118, 252, "expand + dispatch", 8.5))
    b.append(mask((ui + win) / 2, 283, "launch · SendInput · HTTP", 8.5, ACCENT))
    b.append(mask((win + me) / 2, 319, "window opens · text lands", 8.5))
    b.append(mask((ui + me) / 2, 365, "toast + chime + save stats", 8.5))
    b.append(callout(56, 558, ["The pump thread never runs an action itself — it checks scope and hands the shortcut id to the UI thread."]))
    b.append(footer(W, H, "Keyko 1.5 · hotkey sequence"))
    write("hotkey-sequence", svg_wrap("hotkey-sequence", "A hotkey across four threads",
        "Sequence diagram: a keypress travels from the user to Win32, the hotkey pump thread checks pause and scope, posts the action to the UI thread, which calls the OS and shows a toast.",
        W, H, "\n".join(b), "Sequence · Diagram Design", "A hotkey across four threads",
        "Registration, the message pump and the cleanup all live on the hotkey thread; everything the user sees or hears happens on the UI thread."))

# =========================================================================== 4. STATE
def build_state():
    W, H = 960, 600
    b = []
    # geometry
    Armed = (140, 260, 220, 64)
    Running = (140, 84, 220, 64)
    Paused = (140, 440, 220, 64)
    Disabled = (620, 260, 232, 64)
    Conflict = (620, 408, 232, 64)
    # arrows
    b.append(f'<circle cx="48" cy="292" r="6" fill="{INK}"/>')
    b.append(line(54, 292, Armed[0], 292, MUTED, 1.3, "arrow"))
    # Armed <-> Running
    b.append(line(290, 260, 290, 148, ACCENT, 1.4, "arrow-accent"))
    b.append(line(210, 148, 210, 260, MUTED, 1.2, "arrow", dash="5,4"))
    # Armed <-> Paused
    b.append(line(210, 324, 210, 440, MUTED, 1.3, "arrow"))
    b.append(line(290, 440, 290, 324, MUTED, 1.2, "arrow", dash="5,4"))
    # Armed <-> Disabled
    b.append(line(360, 292, 620, 292, MUTED, 1.3, "arrow", start=True))
    # Armed <-> Conflict
    b.append(path(elbow([(345, 324), (345, 420), (620, 420)]), MUTED, 1.3, "arrow", start=True))
    # labels
    b.append(mask(97, 276, "register ok", 8.5))
    b.append(mask(290, 196, "hotkey pressed", 8.5, ACCENT))
    b.append(mask(210, 232, "done · stats saved", 8.5))
    b.append(mask(210, 386, "pause on", 8.5))
    b.append(mask(290, 386, "resume", 8.5))
    b.append(mask(490, 276, "toggle off / on", 8.5))
    b.append(mask(490, 402, "fix combo", 8.5))
    # nodes
    b.append(node(*Armed, None, "Armed", ["registered with Windows"]))
    b.append(node(*Running, None, "Running", ["action in flight"], focal=True))
    b.append(node(*Paused, None, "Paused", ["global pause · fires ignored"]))
    b.append(node(*Disabled, None, "Disabled", ["kept, just not armed"]))
    b.append(node(*Conflict, None, "Conflict", ["combo owned by another app"]))
    b.append(callout(56, 548, ["Paused is global. Conflict means RegisterHotKey was refused — Keyko names it in the banner and the doctor."]))
    b.append(footer(W, H, "Keyko 1.5 · shortcut states"))
    write("shortcut-states", svg_wrap("shortcut-states", "When a shortcut can fire",
        "State machine: a shortcut moves between Armed, Running, Paused, Disabled and Conflict; only the Armed state can fire a hotkey.",
        W, H, "\n".join(b), "State machine · Diagram Design", "When a shortcut can fire",
        "Five states cover every shortcut: registered and waiting, mid-action, globally paused, switched off, or blocked because Windows refused the combo."))

# =========================================================================== 5. ER / config model
def build_config_model():
    W, H = 1000, 600
    b = []
    # entities
    app_fields = [
        'Theme : "Dark" | "Light"',
        'Accent1 · Accent2 : hex',
        'GlassTintOpacity : 0.30–0.95',
        'FollowSystemTheme : bool',
        'LaunchOnStartup · StartMinimized',
        'RunAsAdmin · StartPaused',
        'ShowToasts · SoundOnLaunch',
        'SearchHotkey · PauseHotkey',
        'ProfileCycleHotkey',
        'ActiveProfile : string',
        'GlobalAppExclusions : string[]',
        'DailyLaunches : { date: count }',
        '→ Profiles : ProfileSet[]',
        '→ Shortcuts : ShortcutAction[]',
    ]
    profile_fields = ['Name : string', '→ Shortcuts : ShortcutAction[]']
    action_fields = [
        '# Id : guid (32 hex)',
        'Name · Description · Category',
        'Type : ActionType (0–9)',
        'Target : string',
        'Arguments? · WorkingDirectory?',
        'Hotkey : "Ctrl+Alt+E"?',
        'Enabled · ShowToast · Favorite',
        'AllowRepeat',
        'Abbreviation? · HttpMethod? · Body?',
        'Schedule · Interval · DailyTime',
        'OnlyInApps? · NotInApps?',
        'RunCount · LastUsedAt · CreatedAt',
    ]
    # relationship lines (no arrowheads; ER)
    b.append(f'<line x1="356" y1="136" x2="620" y2="136" stroke="{MUTED}" stroke-width="1.2"/>')
    b.append(f'<line x1="762" y1="164" x2="762" y2="244" stroke="{MUTED}" stroke-width="1.2"/>')
    b.append(f'<line x1="356" y1="388" x2="620" y2="388" stroke="{MUTED}" stroke-width="1.2"/>')
    # labels
    b.append(mask(488, 119, "has profiles", 8.5))
    b.append(mask(762, 204, "has shortcuts", 8.5))
    b.append(mask(488, 371, "active list (mirror)", 8.5))
    # cardinalities
    for (cx, cy, txt) in [(374, 122, "1"), (602, 122, "0..*"), (380, 374, "1"), (596, 374, "0..*")]:
        w = w_est(txt, 8.5, 0.62, 0.06) + 10
        b.append(f'<rect x="{cx-w/2:.1f}" y="{cy-7.5}" width="{w:.1f}" height="15" rx="2" fill="{PAPER}"/>')
        b.append(f'<text x="{cx}" y="{cy+3}" fill="{MUTED}" font-size="8.5" font-family="{MONO}" text-anchor="middle" letter-spacing="0.06em">{txt}</text>')
    for (cx, cy, txt) in [(776, 178, "1"), (784, 230, "0..*")]:
        w = w_est(txt, 8.5, 0.62, 0.06) + 10
        b.append(f'<rect x="{cx-2}" y="{cy-7.5}" width="{w:.1f}" height="15" rx="2" fill="{PAPER}"/>')
        b.append(f'<text x="{cx+3}" y="{cy+3}" fill="{MUTED}" font-size="8.5" font-family="{MONO}" letter-spacing="0.06em">{txt}</text>')
    # entity boxes
    b.append(field_node(56, 64, 300, 340, "ROOT · JSON OBJECT", "AppSettings", app_fields, focal=True))
    b.append(field_node(620, 64, 284, 100, "ENTITY", "ProfileSet", profile_fields))
    b.append(field_node(620, 244, 284, 276, "ENTITY", "ShortcutAction", action_fields))
    b.append(callout(56, 540, ["One readable JSON file at %APPDATA%\\Keyko\\config.json (override with KEYKO_CONFIG_DIR).",
                                "Enums are stored as numbers; system actions keep the kind name in Target. Stats live on the same shortcut objects."]))
    b.append(footer(W, H, "Keyko 1.5 · configuration model"))
    write("config-model", svg_wrap("config-model", "The config.json model",
        "Entity relationship diagram: AppSettings holds profiles and the live shortcut list, each ProfileSet holds shortcuts, and ShortcutAction carries trigger, action, scoping, schedule and usage fields.",
        W, H, "\n".join(b), "ER / data model · Diagram Design", "The config.json model",
        "Everything Keyko remembers is one AppSettings object: theme and behaviour settings, the active profile, the daily activity map, and the shortcut lists inside each profile."))


# =========================================================================== 6. LAUNCHER FLOW
def build_launcher_flow():
    W, H = 960, 600
    b = []
    cx = 360
    b.append(line(cx, 64, cx, 84, MUTED, 1.3, "arrow"))
    # diamonds
    b.append(f'<polygon points="{cx},84 {cx+136},134 {cx},184 {cx-136},134" fill="#FFFFFF" stroke="{INK}" stroke-width="1.1"/>')
    b.append(f'<text x="{cx}" y="131" fill="{INK}" font-size="12.5" font-weight="600" font-family="{SANS}" text-anchor="middle">Starts with &gt; ?</text>')
    b.append(f'<text x="{cx}" y="147" fill="{SOFT}" font-size="9.2" font-family="{MONO}" text-anchor="middle">hidden command mode</text>')
    b.append(f'<polygon points="{cx},224 {cx+132},272 {cx},320 {cx-132},272" fill="#FFFFFF" stroke="{INK}" stroke-width="1.1"/>')
    b.append(f'<text x="{cx}" y="269" fill="{INK}" font-size="12.5" font-weight="600" font-family="{SANS}" text-anchor="middle">Math or URL?</text>')
    b.append(f'<text x="{cx}" y="285" fill="{SOFT}" font-size="9.2" font-family="{MONO}" text-anchor="middle">12*3 · github.com</text>')
    # arrows
    b.append(line(cx, 184, cx, 224, MUTED, 1.3, "arrow"))
    b.append(line(cx + 136, 134, 600, 134, MUTED, 1.3, "arrow"))
    b.append(line(cx + 132, 272, 600, 272, MUTED, 1.3, "arrow"))
    b.append(line(cx, 320, cx, 356, MUTED, 1.3, "arrow"))
    b.append(line(cx, 436, cx, 478, ACCENT, 1.4, "arrow-accent"))
    # labels
    b.append(mask(cx, 204, "NO", 8.5))
    b.append(mask(cx, 338, "NO", 8.5))
    b.append(mask(548, 116, "YES", 8.5, ACCENT))
    b.append(mask(545, 254, "YES", 8.5, ACCENT))
    # nodes
    b.append(oval(250, 16, 220, 48, "Launcher opens", "Ctrl+Alt+Space or the tray"))
    b.append(oval(600, 104, 280, 60, "Hidden cmd /c", "the rest of the query is the command"))
    b.append(oval(600, 240, 280, 62, "Act on the result", "math copies · domain opens browser"))
    b.append(node(210, 356, 300, 80, None, "Score and rank the results", ["shortcuts · system actions · Start-menu apps", "best 14 · favourites first · web row last"], focal=True))
    b.append(oval(200, 478, 320, 58, "Enter runs the top hit", "arrows choose · Esc closes"))
    b.append(footer(W, H, "Keyko 1.5 · launcher overlay flow"))
    write("launcher-flow", svg_wrap("launcher-flow", "How the launcher answers a query",
        "Flowchart of the launcher overlay: a leading > runs a hidden command, math is evaluated, domains open in the browser, and everything else is fuzzy-ranked with a web-search fallback.",
        W, H, "\n".join(b), "Flowchart · Diagram Design", "How the launcher answers a query",
        "Special prefixes get first refusal; every other keystroke becomes a ranked shortlist of shortcuts, system actions and Start Menu apps, with a web search row as the safety net."))

# =========================================================================== 7. SYSTEM ACTIONS
def build_system_actions():
    W, H = 1000, 600
    b = []
    cards = [
        (40, "34 KINDS", "Synthesized input", ["SendInput · keybd_event", "media keys · Win combos"], False),
        (280, "16 KINDS", "Win32 & shell32", ["windows · power · clipboard", "overlays and OCR"], True),
        (520, "20 KINDS", "Shell URIs & launches", ["shell: · ms-settings:", "shutdown · terminal · control"], False),
        (760, "1 KIND", "Keyko state", ["pause / resume toggle"], False),
    ]
    # bus lines (no arrowheads)
    b.append(f'<line x1="500" y1="84" x2="500" y2="120" stroke="{MUTED}" stroke-width="1.2"/>')
    b.append(f'<line x1="140" y1="120" x2="860" y2="120" stroke="{MUTED}" stroke-width="1.2"/>')
    for x, *_ in cards:
        cx = x + 100
        b.append(line(cx, 120, cx, 160, MUTED, 1.3, "arrow"))
        b.append(f'<line x1="{cx}" y1="284" x2="{cx}" y2="352" stroke="{MUTED}" stroke-width="1.2"/>')
    b.append(f'<line x1="140" y1="352" x2="860" y2="352" stroke="{MUTED}" stroke-width="1.2"/>')
    b.append(line(500, 352, 500, 408, ACCENT, 1.4, "arrow-accent"))
    # nodes
    b.append(oval(390, 32, 220, 52, "System action fires", "Target names a SystemActionKind"))
    for x, tag, name, subs, focal in cards:
        b.append(node(x, 160, 200, 124, tag, name, subs, focal=focal))
    b.append(oval(300, 408, 400, 58, "Windows reacts", "toast · chime · run count · daily log"))
    b.append(callout(56, 520, ["All 71 kinds dispatch inside Keyko: DoSystemAction picks one of these paths from the Target string.",
                               "The tag on each card is how many kinds use that mechanism."]))
    b.append(footer(W, H, "Keyko 1.5 · system actions"))
    write("system-actions", svg_wrap("system-actions", "How the 71 system actions reach Windows",
        "Architecture diagram: system actions split into synthesized input (34 kinds), Win32 and shell32 calls (16), shell URIs and process launches (20), and one Keyko state toggle, all ending in toast and stats.",
        W, H, "\n".join(b), "Architecture · Diagram Design", "How the 71 system actions reach Windows",
        "Choose a system action and DoSystemAction routes it by Target: synthetic keys and media buttons, direct Win32 calls, or shell URIs and tiny launches — then feedback is identical."))

# =========================================================================== 8. RELEASE PIPELINE
def build_release_pipeline():
    W, H = 960, 600
    b = []
    # arrows: start -> jobs
    b.append(path(elbow([(200, 267), (226, 267), (226, 122), (272, 122)]), MUTED, 1.3, "arrow"))
    b.append(line(200, 282, 272, 282, MUTED, 1.3, "arrow"))
    b.append(path(elbow([(200, 297), (226, 297), (226, 442), (272, 442)]), MUTED, 1.3, "arrow"))
    # jobs -> attach
    b.append(path(elbow([(472, 122), (514, 122), (514, 250), (552, 250)]), MUTED, 1.3, "arrow"))
    b.append(line(472, 282, 552, 282, MUTED, 1.3, "arrow"))
    b.append(path(elbow([(472, 442), (514, 442), (514, 314), (552, 314)]), MUTED, 1.3, "arrow"))
    # attach -> released
    b.append(line(732, 282, 782, 282, ACCENT, 1.4, "arrow-accent"))
    # nodes
    b.append(oval(40, 252, 160, 60, "Push a v* tag", "or run it manually"))
    b.append(node(272, 84, 200, 76, "WINDOWS", "Windows build", ["win-x64 · self-contained", "Keyko-<ver>-win-x64.zip"]))
    b.append(node(272, 244, 200, 76, "LINUX · EXPERIMENTAL", "Linux build", ["linux-x64 · linux-arm64", "tar.gz bundle + README"]))
    b.append(node(272, 404, 200, 76, "MACOS · EXPERIMENTAL", "macOS build", ["osx-arm64 · osx-x64", "tar.gz · unsigned binary"]))
    b.append(node(552, 236, 180, 92, "GH CLI", "Attach to release", ["gh release create", "upload --clobber on retry"], focal=True))
    b.append(oval(782, 250, 156, 64, "Release published", "notes = tag message"))
    b.append(callout(56, 540, ["One annotated tag starts three workflows; the release job downloads every artifact and posts them with the tag message as notes."]))
    b.append(footer(W, H, "Keyko 1.5 · release pipeline"))
    write("release-pipeline", svg_wrap("release-pipeline", "From tag to release artifacts",
        "Process diagram: pushing a v* tag runs Windows, Linux and macOS build jobs whose zip and tar.gz artifacts are collected by a release job that creates or updates the GitHub release.",
        W, H, "\n".join(b), "Process · Diagram Design", "From tag to release artifacts",
        "One annotated tag is all it takes: each platform job publishes a self-contained single-file build, then a release job attaches the artifacts to the GitHub release."))


if __name__ == "__main__":
    build_architecture()
    build_hotkey_flow()
    build_sequence()
    build_state()
    build_config_model()
    build_launcher_flow()
    build_system_actions()
    build_release_pipeline()
