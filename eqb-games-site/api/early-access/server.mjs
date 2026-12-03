// EQB Games early-access sign-ups: POST /api/early-access from games.eqbsolutions.com.
//
// Keeps each sign-up in a JSON-lines file, adds the address to a Resend audience (so later news can go out with
// Resend's own unsubscribe link), and sends one thank-you email through Resend. No dependencies: Node 22's http,
// fetch and fs. The Resend key lives only in /etc/eqb-games-signup.env on the server, never in the page or in git.
//
// Abuse guards: a hidden honeypot field, a minimum time on the page, a size cap on the body, 5 sign-ups an hour per
// address (nginx passes X-Real-IP), 300 thank-you emails a day in all, and at most one thank-you per email address
// (signing up again only updates the record), so the form can't be used to flood someone's inbox.

import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import crypto from "node:crypto";

const PORT = Number(process.env.PORT || 3400);
const DATA_DIR = process.env.STATE_DIRECTORY || process.env.DATA_DIR || "./data";
const FILE = path.join(DATA_DIR, "signups.jsonl");
const KEY = process.env.RESEND_API_KEY || "";
const AUDIENCE = process.env.RESEND_AUDIENCE_ID || "";
const FROM = process.env.MAIL_FROM || "EQB Games <hello@games.eqbsolutions.com>";
const REPLY_TO = process.env.MAIL_REPLY_TO || "contact@eqbsolutions.com";
const SITE = "https://games.eqbsolutions.com";
const DAILY_MAIL_CAP = Number(process.env.DAILY_MAIL_CAP || 300);

const GAMES = { "knot-loose": "Knot Loose", "dockside-dispatch": "Dockside Dispatch" };
const DEVICES = { android: "Android", iphone: "iPhone or iPad", both: "Android and iPhone/iPad" };

fs.mkdirSync(DATA_DIR, { recursive: true });

// Who has signed up already (lower-case email -> true), rebuilt from the file at start.
const known = new Set();
if (fs.existsSync(FILE)) {
  for (const line of fs.readFileSync(FILE, "utf8").split("\n")) {
    try { const r = JSON.parse(line); if (r.email) known.add(r.email); } catch { /* skip a torn line */ }
  }
}

const hits = new Map();   // ip -> [timestamps]
let mailDay = "", mailCount = 0;

function rateLimited(ip) {
  const now = Date.now(), hour = 3600_000;
  const list = (hits.get(ip) || []).filter(t => now - t < hour);
  list.push(now);
  hits.set(ip, list);
  if (hits.size > 5000) for (const [k, v] of hits) if (now - v[v.length - 1] > hour) hits.delete(k);
  return list.length > 5;
}

function mailBudget() {
  const today = new Date().toISOString().slice(0, 10);
  if (today !== mailDay) { mailDay = today; mailCount = 0; }
  return mailCount < DAILY_MAIL_CAP;
}

const EMAIL_RE = /^[^\s@<>()",;:\\[\]]{1,64}@[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)+$/;

function clean(s, max) {
  return String(s ?? "").replace(/[\u0000-\u001f\u007f<>]/g, "").replace(/\s+/g, " ").trim().slice(0, max);
}

function esc(s) {
  return s.replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}

async function resend(pathname, body, idem) {
  const res = await fetch("https://api.resend.com" + pathname, {
    method: "POST",
    headers: { Authorization: `Bearer ${KEY}`, "Content-Type": "application/json", ...(idem ? { "Idempotency-Key": idem } : {}) },
    body: JSON.stringify(body),
    signal: AbortSignal.timeout(10_000),
  });
  if (!res.ok) throw new Error(`${pathname} ${res.status} ${(await res.text()).slice(0, 300)}`);
  return res.json();
}

function thankYou(name, games, device) {
  const hi = name ? `Hi ${name},` : "Hi there,";
  const list = games.map(g => GAMES[g]);
  const which = list.length === 2 ? `${list[0]} and ${list[1]}` : list[0];
  const android = device === "android" || device === "both";
  const text = [
    hi,
    "",
    `Thanks for signing up to play our games early. You're on the list for ${which}.`,
    "",
    "What happens next:",
    "- When a game opens for early access or a public test, we'll email you an invitation with a link.",
    android ? "- On Android, the invitation works with the Google account on your phone, so the test version installs from Google Play like any other app." : "- iPhone and iPad tests come through Apple's TestFlight app; we'll send the link when one opens.",
    "- Tell us what you think: just reply to any of our emails.",
    "",
    "Until then, stay tuned to EQB Games:",
    "Website: " + SITE,
    "Instagram: https://www.instagram.com/eqb.games",
    "YouTube: https://www.youtube.com/@EQBGames",
    "Facebook: https://www.facebook.com/people/EQB-Games/61597229904061/",
    "",
    "Knot Loose is out now on Google Play: https://play.google.com/store/apps/details?id=com.eqbbusiness.knotloose",
    "Dockside Dispatch is out now on Google Play: https://play.google.com/store/apps/details?id=com.eqbbusiness.docksidedispatch",
    "",
    "The EQB Games team",
    "EQB Business Solutions Private Limited, Hyderabad, India",
    "",
    "You're getting this because this address was entered in the early-access form on games.eqbsolutions.com. If that wasn't you, or you'd rather not hear from us, reply \"remove\" and we'll delete it.",
  ].join("\n");

  const btn = (href, label) => `<a href="${href}" style="display:inline-block;margin:0 6px 8px 0;padding:9px 16px;border-radius:999px;background:#271a5e;color:#f7f2ff;text-decoration:none;font-weight:600;font-size:14px">${label}</a>`;
  const html = `<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta name="color-scheme" content="light"><title>You're on the list</title></head>
<body style="margin:0;padding:0;background:#f4f1fb">
<div style="display:none;max-height:0;overflow:hidden">You're on the list for ${esc(which)}. We'll email you when early access opens.</div>
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f4f1fb"><tr><td align="center" style="padding:24px 12px">
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:#ffffff;border-radius:18px;overflow:hidden;font-family:Segoe UI,Roboto,Helvetica,Arial,sans-serif;color:#2a2240;line-height:1.55">
<tr><td align="center" style="background:#1c1246;padding:26px 24px 20px"><a href="${SITE}"><img src="${SITE}/assets/img/email/eqb-games-logo.png" width="130" alt="EQB Games" style="display:block;border:0;width:130px;height:auto"></a></td></tr>
<tr><td style="padding:28px 28px 8px;font-size:16px">
<h1 style="margin:0 0 14px;font-size:24px;line-height:1.2;color:#1c1246">You're on the list!</h1>
<p style="margin:0 0 14px">${esc(hi)}</p>
<p style="margin:0 0 14px">Thanks for signing up to play our games early. You're on the list for <b>${esc(which)}</b>.</p>
${games.includes("knot-loose") ? `<table role="presentation" cellpadding="0" cellspacing="0" style="margin:6px 0 18px;background:#fff7e0;border-radius:14px;width:100%"><tr><td width="76" style="padding:14px 0 14px 14px;vertical-align:top"><img src="${SITE}/assets/img/email/knot-loose-icon.png" width="64" height="64" alt="" style="display:block;border-radius:14px"></td><td style="padding:14px 14px 14px 12px;font-size:15px"><b>Knot Loose</b>, our new game, is out now on Google Play and coming soon to the App Store: untangle the ropes, then tie the real knots you just undid. 200 levels, 24 sailor's knots, and Kamo the seagull deckhand. <a href="https://play.google.com/store/apps/details?id=com.eqbbusiness.knotloose&amp;referrer=utm_source%3Dearly-access-email%26utm_medium%3Demail" style="color:#2f5bd9;font-weight:600">Get it on Google Play</a></td></tr></table>` : ""}
<p style="margin:0 0 8px;font-weight:600;color:#1c1246">What happens next</p>
<ul style="margin:0 0 16px;padding-left:20px">
<li style="margin-bottom:6px">When a game opens for early access or a public test, we'll email you an invitation with a link.</li>
<li style="margin-bottom:6px">${android ? "On Android, the invitation works with the Google account on your phone, so the test version installs from Google Play like any other app." : "iPhone and iPad tests come through Apple's TestFlight app; we'll send the link when one opens."}</li>
<li>Tell us what you think: just reply to any of our emails.</li>
</ul>
<p style="margin:0 0 12px">Until then, stay tuned to EQB Games:</p>
<p style="margin:0 0 18px">${btn("https://www.instagram.com/eqb.games", "Instagram")}${btn("https://www.youtube.com/@EQBGames", "YouTube")}${btn("https://www.facebook.com/people/EQB-Games/61597229904061/", "Facebook")}</p>
<table role="presentation" cellpadding="0" cellspacing="0" style="margin:0 0 20px;background:#f4f1fb;border-radius:14px;width:100%"><tr><td width="76" style="padding:14px 0 14px 14px;vertical-align:top"><img src="${SITE}/assets/img/email/dockside-icon.png" width="64" height="64" alt="" style="display:block;border-radius:14px"></td><td style="padding:14px 14px 14px 12px;font-size:15px">Can't wait? <b>Dockside Dispatch</b>, our container-sorting puzzle, is out now. <a href="https://play.google.com/store/apps/details?id=com.eqbbusiness.docksidedispatch&amp;referrer=utm_source%3Dearly-access-email" style="color:#5b3fd1;font-weight:600">Get it on Google Play</a></td></tr></table>
<p style="margin:0 0 4px">The EQB Games team</p>
</td></tr>
<tr><td style="padding:18px 28px 26px;font-size:12px;color:#6b6385;border-top:1px solid #ece8f6">
EQB Business Solutions Private Limited, 4th Floor, Unispace Business Centre, Patrika Nagar, HiTech City, Hyderabad 500081, India.<br><br>
You're getting this because this address was entered in the early-access form on <a href="${SITE}" style="color:#6b6385">games.eqbsolutions.com</a>. If that wasn't you, or you'd rather not hear from us, reply "remove" and we'll delete it.
</td></tr></table>
</td></tr></table></body></html>`;
  return { subject: "You're on the EQB Games early-access list", text, html };
}

async function handle(req, res, ip) {
  const chunks = [];
  let size = 0;
  for await (const c of req) { size += c.length; if (size > 4096) return reply(res, 413, { ok: false, error: "Too large." }); chunks.push(c); }
  const raw = Buffer.concat(chunks).toString("utf8");
  let f;
  if ((req.headers["content-type"] || "").includes("application/json")) {
    try { f = JSON.parse(raw); } catch { return reply(res, 400, { ok: false, error: "Bad request." }); }
  } else {
    const p = new URLSearchParams(raw);
    f = Object.fromEntries(p);
    f.games = p.getAll("games");
  }
  const wantsJson = (req.headers.accept || "").includes("application/json");

  // Bots: the honeypot is filled, or the form went back faster than a person can type. Say thanks, do nothing.
  const elapsed = Number(f.t || 0);
  if (clean(f.website, 200) || (elapsed && elapsed < 2500)) return done(res, wantsJson);

  const email = clean(f.email, 254).toLowerCase();
  if (!EMAIL_RE.test(email)) return fail(res, wantsJson, 422, "Please check your email address.");
  // Letters only (any script), so the greeting can't carry a link into someone else's inbox.
  let name = clean(f.name, 40);
  if (!/^[\p{L}\p{M}][\p{L}\p{M} .'-]*$/u.test(name)) name = "";
  let games = (Array.isArray(f.games) ? f.games : [f.games]).filter(g => g in GAMES);
  if (!games.length) games = ["knot-loose"];
  games = [...new Set(games)];
  const device = f.device in DEVICES ? f.device : "android";

  if (rateLimited(ip)) return fail(res, wantsJson, 429, "Too many sign-ups from here. Please try again in an hour.");

  const isNew = !known.has(email);
  const record = { at: new Date().toISOString(), email, name, games, device, source: clean(f.source, 40) || "site", update: !isNew };
  fs.appendFileSync(FILE, JSON.stringify(record) + "\n");
  known.add(email);

  if (KEY && isNew) {
    if (AUDIENCE) {
      resend(`/audiences/${AUDIENCE}/contacts`, { email, first_name: name || undefined, unsubscribed: false })
        .catch(e => console.error("audience:", e.message));
    }
    if (mailBudget()) {
      mailCount++;
      const m = thankYou(name, games, device);
      const idem = "ea-" + crypto.createHash("sha256").update(email).digest("hex").slice(0, 32);
      resend("/emails", { from: FROM, to: [email], reply_to: REPLY_TO, subject: m.subject, html: m.html, text: m.text,
                          tags: [{ name: "kind", value: "early_access_welcome" }] }, idem)
        .then(r => console.log("sent", r.id))
        .catch(e => console.error("email:", e.message));
    } else {
      console.error("daily mail cap reached; no thank-you for a new sign-up");
    }
  }
  console.log(isNew ? "new sign-up" : "repeat sign-up", games.join(","), device);
  return done(res, wantsJson);
}

function done(res, wantsJson) {
  if (wantsJson) return reply(res, 200, { ok: true });
  res.writeHead(303, { Location: "/?early-access=thanks#early-access" }).end();
}

function fail(res, wantsJson, code, error) {
  if (wantsJson) return reply(res, code, { ok: false, error });
  res.writeHead(303, { Location: "/?early-access=error#early-access" }).end();
}

function reply(res, code, obj) {
  res.writeHead(code, { "Content-Type": "application/json", "Cache-Control": "no-store" }).end(JSON.stringify(obj));
}

http.createServer((req, res) => {
  const ip = String(req.headers["x-real-ip"] || req.socket.remoteAddress || "");
  if (req.method === "GET" && req.url === "/api/early-access/health") return reply(res, 200, { ok: true, mail: Boolean(KEY) });
  if (req.method !== "POST" || !req.url.startsWith("/api/early-access")) return reply(res, 404, { ok: false });
  handle(req, res, ip).catch(e => { console.error(e); reply(res, 500, { ok: false, error: "Something went wrong. Please try again." }); });
}).listen(PORT, "127.0.0.1", () => console.log(`early-access on 127.0.0.1:${PORT}, ${known.size} sign-ups so far`));
