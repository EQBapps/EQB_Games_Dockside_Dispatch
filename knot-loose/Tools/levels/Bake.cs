using System;
using System.IO;
using System.Text.Json;
using KnotLoose.Core;
static class Bake
{
    public static void Run(string dir, int from, int to)
    {
        var opts = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
        for (int n = from; n <= to; n++)
        {
            var level = Curriculum.Build(n);
            File.WriteAllText(Path.Combine(dir, $"level_{n:000}.json"), JsonSerializer.Serialize(level, opts));
            var b = new Board(level);
            Console.WriteLine($"{n}: {level.Validate() ?? "valid"}, {level.ropes.Count} ropes, solvable {Solver.Solve(b).Solvable}, win {Solver.CasualWinRate(b, 300, 7):0.00}/{Curriculum.TargetWinRate(n):0.00}{(level.knot >= 0 ? $", knot {level.knot}" : "")}");
        }
    }
}
