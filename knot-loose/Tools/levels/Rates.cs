using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using KnotLoose.Core;
// Win-rate measures for baked levels: the builder's seed, the bake log's seed, and a big run over many seeds.
static class Rates
{
    public static void Run(string dir, string levels)
    {
        var opts = new JsonSerializerOptions { IncludeFields = true };
        foreach (int n in levels.Split(',').Select(int.Parse))
        {
            var data = JsonSerializer.Deserialize<LevelData>(File.ReadAllText(Path.Combine(dir, $"level_{n:000}.json")), opts);
            var b = new Board(data);
            double a = Solver.CasualWinRate(b, 300, n), c = Solver.CasualWinRate(b, 300, 7);
            double big = Enumerable.Range(1, 10).Average(s => Solver.CasualWinRate(b, 300, 1000 + s));
            Console.WriteLine($"level {n}: target {Curriculum.TargetWinRate(n):0.00}  seed=level {a:0.00}  seed=7 {c:0.00}  3000 runs {big:0.00}  links {data.LinkCount} hard {data.hard}");
        }
    }
}
