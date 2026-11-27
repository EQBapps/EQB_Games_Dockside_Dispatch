"""Plays the playable ad in headless Edge and saves screenshots of each scenario (for checking by eye).

    python Tools/promo/test_playable.py <out_dir>

Scenarios: start (the hint), a blocked tap (heart lost, the blocker flashes), a rope sliding out, a full win (the end
card) and three blocked taps (out of hearts), on a phone; the start screen in landscape and on a tablet.
"""
import os, subprocess, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
PREVIEW = os.path.join(ROOT, "store", "ads", "playable", "preview.html")
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"

# JS run with the game's test hook: api.tap(x, y), api.ropes, api.px(point), api.free(rope), api.state()
MID = "function mid(r){ var p = r.pts[Math.floor(r.pts.length/2)]; return api.px(p); }"
BLOCKED = "function blocked(){ return api.ropes.filter(function(r){ return r.onDeck && !api.free(r); })[0]; }"
SCENARIOS = {
    "start": ("", 1800),
    "blocked": ("setTimeout(function(){ var m = api.px(blocked().pts[0]); api.tap(m[0], m[1]); }, 800);", 1150),
    "pulling": ("setTimeout(function(){ var r = api.ropes.filter(function(r){ return r.onDeck && api.free(r); })[0]; var m = mid(r); api.tap(m[0], m[1]); }, 800);", 1250),
    "won": ("var k = 0; var iv = setInterval(function(){ var r = api.ropes.filter(function(r){ return r.onDeck && api.free(r); })[0];"
            " if (!r) { clearInterval(iv); return; } var m = mid(r); api.tap(m[0], m[1]); }, 450);", 9000),
    "lost": ("[700, 1400, 2100].forEach(function(t){ setTimeout(function(){ var m = api.px(blocked().pts[0]); api.tap(m[0], m[1]); }, t); });", 3600),
}


def page(js):
    html = open(PREVIEW, encoding="utf-8").read()
    # headless Edge doesn't run animation frames on virtual time: drive them from timers, which it does run
    hook = ("<script>window.requestAnimationFrame = function(cb){ return setTimeout(function(){ cb(performance.now()); }, 16); };"
            "window.__KL_TEST = function(api){ " + MID + BLOCKED + js + " };</script>")
    return html.replace("<title>", hook + "\n<title>", 1)


def shoot(html_path, png, w, h, budget):
    # Edge's window can't be narrower than about 500 px: phones are shown in an iframe of the right size.
    frame = html_path.replace(".html", "_frame.html")
    open(frame, "w", encoding="utf-8").write(
        f'<html><body style="margin:0;background:#222"><iframe src="{os.path.basename(html_path)}" '
        f'style="border:0;width:{w}px;height:{h}px;display:block"></iframe></body></html>')
    prof = os.path.join(os.path.dirname(png), "_edge_profile")
    if os.path.exists(png): os.remove(png)
    subprocess.run([EDGE, "--headless=new", "--disable-gpu", f"--user-data-dir={prof}", "--hide-scrollbars",
                    f"--window-size={max(w, 520)},{h}", f"--virtual-time-budget={budget}", f"--screenshot={png}",
                    "file:///" + frame.replace("\\", "/")], capture_output=True, timeout=120)
    end = time.time() + 20
    while not os.path.exists(png) and time.time() < end: time.sleep(0.5)
    return os.path.exists(png)


if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    runs = [(n, 360, 640) for n in SCENARIOS] + [("start", 800, 450), ("won", 800, 450), ("start", 768, 1024), ("lost", 768, 1024)]
    for name, w, h in runs:
        js, budget = SCENARIOS[name]
        p = os.path.join(out, f"{name}_{w}x{h}.html")
        open(p, "w", encoding="utf-8").write(page(js))
        ok = shoot(p, p.replace(".html", ".png"), w, h, budget)
        print(name, w, h, "ok" if ok else "NO SCREENSHOT")
