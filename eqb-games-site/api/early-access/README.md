# Early-access sign-ups

The form in the site's "Play our games first" section (`#early-access`) posts to `/api/early-access`. nginx passes it
to this small Node service (no dependencies) on 127.0.0.1:3400, which:

1. checks the address and the abuse guards (honeypot, time on page, 5 an hour per IP, 300 emails a day, one
   thank-you per address);
2. appends the sign-up to `/var/lib/eqb-games-signup/signups.jsonl` (email, first name, games, device, time);
3. adds the address to the Resend audience **EQB Games early access**, so invitations can later go out as a Resend
   broadcast, with Resend's unsubscribe link;
4. sends the thank-you email from `hello@games.eqbsolutions.com` (domain verified in Resend), replies to
   `contact@eqbsolutions.com`.

## On the server

| What | Where |
|---|---|
| Code | `/opt/eqb-games-signup/server.mjs` |
| Service | `eqb-games-signup.service` (systemd, `DynamicUser`) |
| Secrets | `/etc/eqb-games-signup.env` (root, mode 600): `RESEND_API_KEY`, `RESEND_AUDIENCE_ID` |
| Sign-ups | `/var/lib/eqb-games-signup/signups.jsonl` (systemd keeps it under `/var/lib/private/`) |
| nginx | `location = /api/early-access` in `deploy/games.eqbsolutions.com.nginx` |

```sh
sudo journalctl -u eqb-games-signup -n 50          # what it did
sudo cat /var/lib/private/eqb-games-signup/signups.jsonl   # the list
curl -s https://games.eqbsolutions.com/api/early-access/health
```

To remove someone ("reply remove"): delete their lines from `signups.jsonl`, delete the contact in the Resend
audience, then `sudo systemctl restart eqb-games-signup`.

The key is never in git or in the page. To rotate it: create a new key in Resend (sending access is enough, plus
audience access for the contact list), put it in `/etc/eqb-games-signup.env`, restart the service, delete the old key.
