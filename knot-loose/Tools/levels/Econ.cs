using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using KnotLoose.Core;
// Economy check over the 200 levels. Per level, the game's casual player model (Solver.CasualWinRate's) is played
// 600 times to get: win, win with no heart lost (3 stars), and win after a second chance. Then 3,000 players of each
// type go through the levels: Saver (never spends), Coins (buys the 120-coin second chance after a loss when they can),
// Ads (takes the rewarded-video second chance once per level).
static class Econ
{
    const int Runs = 600;

    static (bool won, int lost, bool usedSc) Play(Board b, Random rng, bool secondChance)
    {
        var s = new GameSession(b);
        var tried = new bool[b.RopeCount];
        var cand = new System.Collections.Generic.List<int>();
        bool used = false;
        while (!s.Won)
        {
            if (s.Hearts <= 0)
            {
                if (secondChance && !used && s.SecondChance()) { used = true; Array.Clear(tried, 0, tried.Length); continue; }
                break;
            }
            cand.Clear();
            for (int r = 0; r < s.OnDeck.Length; r++) if (s.OnDeck[r] && !tried[r] && s.LooksFree(r)) cand.Add(r);
            if (cand.Count == 0) for (int r = 0; r < s.OnDeck.Length; r++) if (s.OnDeck[r] && !tried[r]) cand.Add(r);
            if (cand.Count == 0) break;
            int pick = cand[rng.Next(cand.Count)];
            switch (s.Pull(pick))
            {
                case PullResult.Pulled: Array.Clear(tried, 0, tried.Length); break;
                case PullResult.Ignored: case PullResult.Blocked: tried[pick] = true; break;   // Untied: the rope can go next (as Solver.CasualWinRate)
            }
        }
        return (s.Won, s.HeartsLost, used);
    }

    public static void Run(string dir)
    {
        var opts = new JsonSerializerOptions { IncludeFields = true };
        int N = 200;
        var pWin = new double[N + 1]; var p3 = new double[N + 1]; var pSc = new double[N + 1]; var knot = new bool[N + 1]; var hard = new bool[N + 1];
        for (int n = 1; n <= N; n++)
        {
            var data = JsonSerializer.Deserialize<LevelData>(File.ReadAllText(Path.Combine(dir, $"level_{n:000}.json")), opts);
            var b = new Board(data);
            var rng = new Random(n * 31);
            int w = 0, three = 0, scWin = 0, scLoss = 0;
            for (int i = 0; i < Runs; i++)
            {
                var r = Play(b, rng, false);
                if (r.won) { w++; if (r.lost == 0) three++; }
                if (Play(b, rng, true).won) scWin++;
            }
            pWin[n] = (double)w / Runs; p3[n] = w == 0 ? 0 : (double)three / w;
            // P(win | lost first, then a second chance) = (P(win with a second chance) - P(win)) / P(loss)
            double pw = (double)w / Runs, ps = (double)scWin / Runs;
            pSc[n] = pw >= 0.999 ? 1 : Math.Clamp((ps - pw) / (1 - pw), 0, 1);
            knot[n] = data.knot >= 0; hard[n] = data.hard;
        }

        Console.WriteLine("levels the casual model never wins: " + string.Join(",", Enumerable.Range(1, N).Where(n => pWin[n] == 0)));
        // daily knot: ~8 levels a day; streak grows to 7 -> average about 40 coins a day once going
        double dailyPerLevel = 40.0 / 8;
        foreach (var type in new[] { "Saver", "Coins", "Ads" })
        {
            var rng = new Random(99);
            int players = 3000;
            var coinsAt = new double[N + 1]; var attemptsAt = new double[N + 1];
            double scBought = 0, ads = 0, attemptsHard = 0, attemptsAll = 0, broke = 0, stuck = 0;
            for (int p = 0; p < players; p++)
            {
                double coins = 0;
                for (int n = 1; n <= N; n++)
                {
                    int attempts = 0;
                    while (true)
                    {
                        attempts++;
                        if (attempts > 30) { stuck++; break; }   // a level the model can't clear: counted, not looped
                        if (rng.NextDouble() < pWin[n])
                        {
                            coins += (hard[n] ? 30 : 20) + (rng.NextDouble() < p3[n] ? 10 : 0);
                            break;
                        }
                        // lost
                        bool sc = type == "Ads" || (type == "Coins" && coins >= 120);
                        if (type == "Coins" && coins < 120 && hard[n]) broke++;
                        if (sc)
                        {
                            if (type == "Coins") { coins -= 120; scBought++; } else ads++;
                            if (rng.NextDouble() < pSc[n]) { coins += hard[n] ? 30 : 20; break; }   // 1-2 stars after a second chance
                        }
                    }
                    if (knot[n]) coins += 30 + (rng.NextDouble() < 0.3 ? 25 : 0);   // first tie, sometimes mastered
                    coins += dailyPerLevel;
                    if (n == 4 || n == 6 || n == 9) { }   // free boosters, not coins
                    coinsAt[n] += coins; attemptsAt[n] += attempts;
                    attemptsAll += attempts; if (hard[n]) attemptsHard += attempts;
                }
            }
            Console.WriteLine($"== {type}: coins held at level 10/25/50/100/150/200: " +
                string.Join(" / ", new[] { 10, 25, 50, 100, 150, 200 }.Select(l => $"{coinsAt[l] / players:0}")) +
                $"; attempts per level {attemptsAll / players / N:0.00}, per hard level {attemptsHard / players / 40:0.00}, stuck {stuck / players:0.00}" +
                (type == "Coins" ? $"; second chances bought {scBought / players:0.0}, hard-level losses with < 120 coins {broke / players:0.0}" : "") +
                (type == "Ads" ? $"; rewarded videos {ads / players:0.0} (one per {N / (ads / players):0.0} levels)" : ""));
        }
        Console.WriteLine("Per-level: worst 8 by attempts (1/pWin):");
        foreach (var n in Enumerable.Range(1, N).OrderBy(n => pWin[n]).Take(8))
            Console.WriteLine($"  level {n}{(hard[n] ? " (hard)" : "")}: win {pWin[n]:0.00}, 3 stars {p3[n]:0.00}, second chance saves {pSc[n]:0.00}");
        Console.WriteLine($"Average coins per cleared level (no spending): {Enumerable.Range(1, N).Average(n => 20 + 10 * p3[n]):0.0}");
    }
}
