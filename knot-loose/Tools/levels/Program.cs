using System;
// Knot Loose level tools: the game's Core code (rules, generator, solver, curriculum) outside Unity.
//   dotnet run -c Release -- bake <LevelsDir> <from> <to>        re-bake levels (deterministic per level number)
//   dotnet run -c Release -- rates <LevelsDir> <n,n,...>         casual win rate vs target (3,000 plays each)
//   dotnet run -c Release -- econ <LevelsDir>                    economy check: 3 kinds of player through 200 levels
//   dotnet run -c Release -- adexport <LevelsDir> <n> <out.json>  one plain level for the playable ad
//   dotnet run -c Release -- knot <index> [out.json]             check a knot definition; dump it for a renderer
//   dotnet run -c Release -- cutstats <knot> <level>             how many random cuts of a knot are legal, valid, solvable
// <LevelsDir> is KnotLoose/Assets/_Game/Resources/Levels. Levels 1-25 were baked in Unity with older code: don't re-bake
// them casually.
static class Program
{
    static void Main(string[] a)
    {
        switch (a.Length > 0 ? a[0] : "")
        {
            case "bake": Bake.Run(a[1], int.Parse(a[2]), int.Parse(a[3])); break;
            case "rates": Rates.Run(a[1], a[2]); break;
            case "econ": Econ.Run(a[1]); break;
            case "adexport": AdExport.Run(a[1], int.Parse(a[2]), a[3]); break;
            case "cutstats": CutStats.Run(int.Parse(a[1]), int.Parse(a[2])); break;
            case "knot": Knot.Run(int.Parse(a[1]), a.Length > 2 ? a[2] : null); break;
            default: Console.WriteLine("bake | rates | econ | adexport | knot (see Program.cs)"); break;
        }
    }
}
