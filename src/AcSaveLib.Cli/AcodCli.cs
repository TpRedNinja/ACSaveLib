using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AcSaveLib.Games.Acod;
using AcSaveLib.Names;
using AcSaveLib.Stream;

/// <summary>CLI verbs for Odyssey: acod &lt;file&gt; summary|models|header|tree [depth] [name]|flat|unknown</summary>
public static class AcodCli
{
    public static int Run(string[] args)
    {
        var save = AcodSaveFile.Load(args[1]);
        switch (args[2])
        {
            case "summary":
                Console.WriteLine($"title: {save.Title}");
                Console.WriteLine($"header id: {save.HeaderId}");
                { var h = save.Header; Console.WriteLine($"header: options={h.IsOptions} modified={DateTimeOffset.FromUnixTimeSeconds(h.FileModifiedTime):u} gameVersion={h.GameVersion} changelists code={h.CodeChangelist} data={h.DataChangelist} sound={h.SoundChangelist}"); if (h.MetaData is { } m) Console.WriteLine($"meta data: level {m.PlayerLevel}, time played {m.TimePlayed}, global time played {m.GlobalTimePlayed}, playthrough id {m.PlaythroughId}, location line {m.Location.OasisLineId}, tracked quest line {m.TrackedQuest.OasisLineId}, rich presence line {m.RichPresence.OasisLineId}, can change portal {m.CanChangePortal}, has player boat {m.HasAcquiredPlayerBoat}, selected character 0x{m.SelectedCharacter:X}, world 0x{m.World:X}"); Console.WriteLine($"dlc dependencies: {h.DlcDependencies.Count}"); foreach (var d in h.DlcDependencies) Console.WriteLine($"  {d.PackageId,3} line {d.NameLineId} {d.Name}"); }
                Console.WriteLine($"key:   {BitConverter.ToString(save.Key)}");
                Console.WriteLine($"containers: {save.Containers.Count} [{string.Join(", ", save.Containers.Select(c => c.Length))}]");
                break;
            case "models":
                if (save.IsOptions) PrintOptions(save.Options);
                else PrintGame(save.Game);
                break;
            case "header":
                foreach (var h in save.HeaderProperties) Console.WriteLine($"{h.Key:x8} {h.Name} = {(h.Text ?? h.Value.ToString())}");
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
                Walk(save.Root); Walk(save.HeaderProperties);
                foreach (var kv in unknown) Console.WriteLine($"{kv.Key:x8}  x{kv.Value}");
                Console.WriteLine($"{unknown.Count} unknown keys");
                break;
            }
        }
        return 0;
    }

    static void PrintOptions(AcodOptionsData o)
    {
        Console.WriteLine($"subtitles {o.DisplaySubtitles}, subtitle characters {o.DisplaySubtitlesCharacter}, font size {o.SubtitlesFontSize}, subtitles background {o.SubtitlesBackground}");
        Console.WriteLine($"languages: last console 0x{o.LastConsoleLanguage:X}, sound 0x{o.SoundLanguage:X}, subtitles 0x{o.SubtitlesLanguage:X}, text 0x{o.TextLanguage:X}");
        Console.WriteLine($"volume: music {o.MusicVolume}, voice {o.VoiceVolume}, sound fx {o.SoundFxVolume}; vibration {o.Vibration}");
        Console.WriteLine($"camera: sensitivity {o.CameraHorizontalAxisSensitivity}/{o.CameraVerticalAxisSensitivity}, invert {o.InvertCameraHorizontalAxis}/{o.InvertCameraVerticalAxis}, invert aiming {o.InvertAimingCameraHorizontalAxis}/{o.InvertAimingCameraVerticalAxis}, inserts {o.CameraInserts}");
        Console.WriteLine($"display: brightness {o.Brightness}, hdr {o.EnableHdr} (paper white {o.HdrPaperWhite}, max luminance {o.HdrMaxLuminance}), safe frame {o.SafeFrameModifier}, blood {o.Blood}");
        Console.WriteLine($"controls: pad preset {o.PadControlSchemePresetIndex}, km toggles crouch {o.KmCrouchToggle} shield {o.KmShieldToggle} walk {o.KmWalkToggle} aim {o.KmAimToggle}, aim assist 0x{o.AimAssistOption:X}, guided mode {o.GuidedMode}");
        Console.WriteLine($"hud: preset 0x{o.HudPreset:X}, updates {o.EnableHudUpdates}, oxygen gauge {o.EnableUnderwaterOxygenGauge}, target lock {o.EnableTargetLock}, detection feedback {o.EnableDetectionFeedback}, enemy proximity {o.EnableEnemyProximityFeedback}, damage numbers {o.ShowDamageDealtNumber}, photo mode {o.PhotoMode}");
        Console.WriteLine($"ui profile: title screen accessed {o.TitleScreenPreviouslyAccessed}, first boot complete {o.FirstBootFlowComplete}");
        Console.WriteLine($"uplay: actions {o.UplayActions}, ulc rewards {o.UplayUlcRewards}, welcome {o.UplayWelcomeDone}, welcome back {o.UplayWelcomeBackDone}, last news seen {o.LastNewsSeen}; accomplishments {o.AccomplishmentCount}");
    }

    static void PrintGame(AcodGameData g)
    {
        Console.WriteLine($"playthrough iteration {g.PlaythroughIteration}, eligible for new game plus {g.IsEligibleForNewGamePlus}, difficulty enum {g.DifficultyMode}");
        Console.WriteLine($"location \"{g.Location}\", tracked quest \"{g.TrackedQuestName}\"");
        Console.WriteLine($"world 0x{g.World:X}, player portal 0x{g.PlayerPortal:X}, dynamic portal 0x{g.DynamicPlayerPortal:X}, override portal 0x{g.OverridePortal:X}, transition profile 0x{g.TransitionProfile:X}, time of day {g.TimeOfDay}");
        Console.WriteLine($"game stats: eagle time {g.PlayerUsedEagleCumulatedTime}, swam {g.PlayerSwamCumulatedDistance}, rode {g.PlayerRodeCumulatedDistance}, ran {g.PlayerRanCumulatedDistance}");
        Console.WriteLine($"accomplishments: {g.Accomplishments.Count} ({g.Accomplishments.Count(a => a.Completed)} completed)");
        Console.WriteLine($"inventory items: {g.InventoryItems.Count}, item locks: {g.ItemLocks.Count}, world states: {g.WorldStates.Count} ({g.WorldStates.Count(w => w.Active)} active), tutorials: {g.Tutorials.Count} ({g.Tutorials.Count(t => t.WasPlayed)} played)");
        Console.WriteLine($"statistics: player {g.PlayerStatistics.Count}, hero {g.HeroStatistics.Count}; discovered icons {g.DiscoveredIcons.Count}; present day file entries {g.NewPresentDayFileEntries.Count}");
        foreach (var w in g.Exploration) Console.WriteLine($"exploration world 0x{w.World:X}: {w.DiscoveredTerritories.Count} territories, {w.SynchronizedRhps.Count} synchronized RHPs, {w.LocationCount} locations");
        Console.WriteLine($"progression: initialized {g.Progression.DataInitialized}, selected character 0x{g.Progression.SelectedProgressionCharacter:X}, unicity counter {g.Progression.InventoryItemUnicityCounter}");
        foreach (var c in g.Progression.Characters) Console.WriteLine($"  character 0x{c.Character:X}: loadout {c.Loadout.Count}, inventory {c.Inventory.Count}, perk challenges {c.PerkChallenges.Count} ({c.PerkChallenges.Count(x => x.Unlocked)} unlocked)");
        Console.WriteLine($"quest flows: {g.QuestFlows.Count}, quests: {g.QuestFlows.Sum(f => f.Quests.Count)}");
        foreach (var f in g.QuestFlows) Console.WriteLine($"  flow 0x{f.QuestFlow:X}: {f.Quests.Count} quests, {f.CompletedCheckpointCount} completed / {f.InProgressCheckpointCount} in progress checkpoints, tracked 0x{f.TrackedQuest:X}");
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
