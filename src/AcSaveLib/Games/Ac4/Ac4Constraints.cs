using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AcSaveLib.Games.Ac4
{
    /// <summary>What the game data says about one mission constraint (optional objective or failure condition).</summary>
    public sealed class Ac4ConstraintInfo
    {
        /// <summary>The ConstraintID stored in the save (the InstanceID of the constraint in the game data).</summary>
        public ulong ConstraintId { get; init; }
        public ulong MissionId { get; init; }
        /// <summary>Internal mission name (for example SQ02M10_Havana).</summary>
        public string MissionName { get; init; } = "";
        /// <summary>True for the optional objectives (full sync); false for constraints that only decide failure.</summary>
        public bool Optional { get; init; }
        /// <summary>OasisLineID of the objective text, 0 when the constraint has no text.</summary>
        public int TextLine { get; init; }
        /// <summary>English objective text (counted objectives keep their %d/%d placeholders).</summary>
        public string Text { get; init; } = "";
        /// <summary>ConditionIDs as stored in the save under ConditionData.</summary>
        public List<ulong> ConditionIds { get; init; } = new();
        public string ConditionKinds { get; init; } = "";
        public string Details { get; init; } = "";
    }

    /// <summary>
    /// Lookup for the 138 constraints of the main story missions of sequences 2 to 12, built from ACViewer exports of the
    /// missions (embedded resource ac4_constraints.tsv). Side missions (contracts, Templar hunts) are not in the table.
    /// </summary>
    public static class Ac4Constraints
    {
        private static Dictionary<ulong, Ac4ConstraintInfo>? byId;

        public static IReadOnlyCollection<Ac4ConstraintInfo> All => Load().Values;

        public static bool TryGet(ulong constraintId, out Ac4ConstraintInfo? info) => Load().TryGetValue(constraintId, out info);

        public static IEnumerable<Ac4ConstraintInfo> ForMission(ulong missionId) => Load().Values.Where(c => c.MissionId == missionId);

        private static Dictionary<ulong, Ac4ConstraintInfo> Load()
        {
            if (byId != null) return byId;
            var map = new Dictionary<ulong, Ac4ConstraintInfo>();
            using var stream = typeof(Ac4Constraints).Assembly.GetManifestResourceStream("AcSaveLib.ac4_constraints.tsv")
                ?? throw new InvalidOperationException("ac4_constraints.tsv is not embedded.");
            using var reader = new StreamReader(stream);
            reader.ReadLine(); // header
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0) continue;
                var f = line.Split('\t');
                var info = new Ac4ConstraintInfo
                {
                    ConstraintId = ParseHex(f[0]),
                    MissionId = ParseHex(f[1]),
                    MissionName = f[2],
                    Optional = f[3] == "True",
                    TextLine = f[4].Length == 0 ? 0 : int.Parse(f[4]),
                    Text = f[5],
                    ConditionIds = f[6].Length == 0 ? new() : f[6].Split(';').Select(ParseHex).ToList(),
                    ConditionKinds = f[7],
                    Details = f.Length > 8 ? f[8] : "",
                };
                map[info.ConstraintId] = info;
            }
            return byId = map;
        }

        private static ulong ParseHex(string s) => Convert.ToUInt64(s.Replace("0x", ""), 16);
    }
}
