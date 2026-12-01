using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AcSaveLib.Games.Acm;
using AcSaveLib.Names;
using AcSaveLib.Stream;

/// <summary>CLI verbs for Mirage: acm &lt;file&gt; summary|tree [depth] [name]|flat|unknown</summary>
public static class AcmCli
{
    public static int Run(string[] args)
    {
        var save = AcmSaveFile.Load(args[1]);
        switch (args[2])
        {
            case "summary":
                Console.WriteLine($"header id: {save.HeaderId}");
                Console.WriteLine($"key:   {BitConverter.ToString(save.Key)}");
                Console.WriteLine($"containers: {save.Containers.Count} [{string.Join(", ", save.Containers.Select(c => c.Length))}]");
                var h = save.Header;
                Console.WriteLine($"header: version {h.Version}, modified {h.FileModifiedTime} ({DateTimeOffset.FromUnixTimeSeconds(h.FileModifiedTime):u}), options {h.IsOptions}, DLC {h.DlcDependencies.Count}");
                if (save.Game is { } gr && gr.ReplayMissions.Count > 0) Console.WriteLine($"replay missions: {gr.ReplayMissions.Count} ({gr.ReplayMissions.Count(m => m.IsCompleted)} completed), challenges: {gr.ReplayChallenges.Count}");
                if (save.Game is { } g && g.HasGameData)
                {
                    Console.WriteLine($"meta: level {h.PlayerLevel}, power {h.PlayerPower}, time played {h.TimePlayed}, global {h.GlobalTimePlayed}, difficulty {h.DifficultyMode}, location line {h.Location.OasisLineId}");
                    Console.WriteLine($"iteration {g.PlaythroughIteration}, kills {g.KillCount}, conflicts {g.ConflictCount}, permadeath {g.IsPermaDeathSave}");
                    Console.WriteLine($"accomplishments: {g.Accomplishments.Count} ({g.Accomplishments.Count(a => a.Completed)} completed)");
                    Console.WriteLine($"territories: {g.Territories.Count} ({g.Territories.Count(t => t.Discovered)} discovered), locations: {g.Locations.Count}, RHPs: {g.RhpCount}, intels: {g.IntelCount}");
                    Console.WriteLine($"quests: {g.QuestOperators.Count} ({g.QuestOperators.Count(q => q.Status == 4)} completed)");
                    Console.WriteLine($"progression: power {g.Progression.ProgressionPower}, characters {g.Progression.Characters.Count}, collected items {g.Progression.CollectedItems.Count}");
                    foreach (var c in g.Progression.Characters)
                        Console.WriteLine($"  character {c.Character:X}: skills {c.AcquiredSkills.Count}, points {c.AcquiredSkillPoints}, inventory {c.Inventory.Count}, max life {c.MaxLife}, xp {c.Xp}");
                }
                if (save.Options is { } o)
                    Console.WriteLine($"options: subtitles {o.DisplaySubtitles}, master {o.MasterVolume}, music {o.MusicVolume}, brightness {o.Brightness}, hdr {o.EnableHdr}, difficulty {o.DifficultyMode}");
                break;
            case "tree":
            {
                int depth = args.Length > 3 ? int.Parse(args[3]) : 2;
                string? filter = args.Length > 4 ? args[4] : null;
                foreach (var n in save.Root) if (filter == null || n.Name == filter) Dump(n, 0, depth);
                break;
            }
            case "flat":
            {
                void Flat(IEnumerable<Node> ns, string path)
                {
                    foreach (var n in ns)
                    {
                        string p = path + "/" + n.Name;
                        if (n.Kind == NodeKind.Object) Flat(n.Children, p);
                        else if (n.Kind == NodeKind.Array && n.ElementSize == 0)
                            for (int i = 0; i < n.Elements.Count; i++) Flat(n.Elements[i].Children, $"{p}[{i}]");
                        else Console.WriteLine($"{p} = {(n.Text != null ? "\"" + n.Text + "\"" : n.Kind == NodeKind.Array ? "packed[" + n.Packed.Count + "]" : n.Kind == NodeKind.Raw ? "raw " + n.Bytes.Length : n.Value.ToString())}");
                    }
                }
                Flat(save.Root, "");
                break;
            }
            case "unknown":
            {
                var unknown = new SortedDictionary<uint, int>();
                void Walk(IEnumerable<Node> ns)
                {
                    foreach (var n in ns)
                    {
                        if (!PropertyNames.IsKnown(n.Key)) { unknown.TryGetValue(n.Key, out var c0); unknown[n.Key] = c0 + 1; }
                        Walk(n.Children);
                        foreach (var e in n.Elements) { if (!PropertyNames.IsKnown(e.Key)) { unknown.TryGetValue(e.Key, out var c1); unknown[e.Key] = c1 + 1; } Walk(e.Children); }
                    }
                }
                Walk(save.Root);
                foreach (var kv in unknown) Console.WriteLine($"{kv.Key:x8}  x{kv.Value}");
                Console.WriteLine($"{unknown.Count} unknown keys");
                break;
            }
        }
        return 0;
    }

    static void Dump(Node n, int depth, int maxDepth)
    {
        string pad = new string(' ', depth * 2);
        switch (n.Kind)
        {
            case NodeKind.Value when n.Text != null: Console.WriteLine($"{pad}{n.Name} = \"{n.Text}\""); break;
            case NodeKind.Value: Console.WriteLine($"{pad}{n.Name} = {n.Value}{(n.Value > 9999 ? $" (0x{n.Value:X})" : "")}"); break;
            case NodeKind.Raw: Console.WriteLine($"{pad}{n.Name} RAW {n.Bytes.Length}B"); break;
            case NodeKind.Object:
                Console.WriteLine($"{pad}{n.Name} {{object}}");
                if (depth < maxDepth) foreach (var c in n.Children) Dump(c, depth + 1, maxDepth);
                break;
            case NodeKind.Array:
                if (n.ElementSize > 0) { Console.WriteLine($"{pad}{n.Name}[{n.Packed.Count}] packed: {string.Join(" ", n.Packed.Take(12).Select(v => v.ToString("X")))}"); break; }
                Console.WriteLine($"{pad}{n.Name}[{n.Elements.Count}]");
                if (depth < maxDepth)
                    foreach (var e in n.Elements) { Console.WriteLine($"{pad}  - {e.Name}"); foreach (var c in e.Children) Dump(c, depth + 2, maxDepth); }
                break;
        }
    }
}
