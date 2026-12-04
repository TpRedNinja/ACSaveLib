using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AcSaveLib.Games.Acbfr;
using AcSaveLib.Names;
using AcSaveLib.Stream;

/// <summary>CLI verbs for Black Flag Resynced: acbfr &lt;file&gt; summary|tree [depth] [name]|flat|unknown</summary>
public static class AcbfrCli
{
    public static int Run(string[] args)
    {
        var save = AcbfrSaveFile.Load(args[1]);
        switch (args[2])
        {
            case "summary":
                Console.WriteLine($"header id: {save.HeaderId}");
                Console.WriteLine($"key:   {BitConverter.ToString(save.Key)}");
                Console.WriteLine($"containers: {save.Containers.Count} [{string.Join(", ", save.Containers.Select(c => c.Length))}]");
                Console.WriteLine($"top level items: {save.Root.Count}");
                if (!save.Header.IsOptions)
                {
                    var q = save.Quests; var ex = save.Exploration; var pr = save.Progression;
                    Console.WriteLine($"quests: {q.Quests.Count} (completed {q.CompletedCount})");
                    Console.WriteLine($"territories: {ex.Territories.Count}  locations: {ex.Locations.Count} (completed {ex.CompletedLocations})");
                    Console.WriteLine($"characters: {pr.Characters.Count}  current 0x{pr.CurrentCharacter:x}");
                    foreach (var c in pr.Characters) Console.WriteLine($"  0x{c.Character:x}: items {c.Items.Count}+{c.GainedItems.Count} skills {c.AcquiredSkills.Count} points {c.AcquiredSkillPoints} loadout {c.Loadout.Count}");
                    var g = save.GameData;
                    Console.WriteLine($"accomplishments: {g.Accomplishments.Count} (completed {g.Accomplishments.Count(a => a.Completed)})  notoriety entries: {g.Notoriety.Count}");
                    Console.WriteLine($"season: 0x{g.Season:x} progression {g.SeasonProgression}  mode {g.SeasonProgressionMode}  world logic objects: {g.WorldLogicCompletions.Sum(w => w.CompletedObjects.Count)}  icons: {g.IconOwners.Count}");
                    Console.WriteLine($"distance: {g.Statistics.PlayerCumulatedDistance}  ran {g.Statistics.PlayerRanCumulatedDistance}  rode {g.Statistics.PlayerRodeCumulatedDistance}  swam {g.Statistics.PlayerSwamCumulatedDistance}");
                }
                else
                {
                    var o = save.Options;
                    Console.WriteLine($"option values: {o.OptionValueCount}  accomplishments: {o.Accomplishments.Count}  unlocked dlc ids: {string.Join(",", o.UnlockedDlcIds)}");
                    Console.WriteLine($"boot flow: video {o.LastSeenVideoVersion}  first time done {o.FirstTimeUserExperienceDone}  prologue done {o.NarrativePrologueDone}");
                }
                var h = save.Header;
                Console.WriteLine($"options: {h.IsOptions}  build: {h.BuildVersion}  modified: {DateTimeOffset.FromUnixTimeSeconds(h.FileModifiedTime):u}");
                Console.WriteLine($"time played: {h.TimePlayed}  global: {h.GlobalTimePlayed}  app: {h.AppPlayTime}");
                Console.WriteLine($"iteration: {h.CurrentIteration}  saves: {h.TotalSaveCount}  builds: {h.BuildHistory.Count}");
                foreach (var d in h.DlcDependencies) Console.WriteLine($"dlc: {d.PackageId} {d.Name}");
                if (h.HasMetadata)
                    Console.WriteLine($"chapter {h.CurrentChapter}  level {h.PlayerLevel}  power {h.PlayerPower}  knowledge {h.KnowledgeLevel}  difficulty 0x{h.DifficultyMode:x}  '{h.LocationValue}'  '{h.TrackedQuestValue}'");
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
