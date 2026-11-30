using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Aco
{
    /// <summary>Header container of an Origins save (the items of Unity and Syndicate plus PlayerLevel).</summary>
    public sealed class AcoHeader
    {
        public uint Version { get; init; }
        public uint MagicNumber { get; init; }
        public uint DlcPackagesBits { get; init; }
        public uint CodeChangelist { get; init; }
        public uint SaveGameId { get; init; }
        public bool IsOptions { get; init; }
        /// <summary>Unit not known.</summary>
        public uint TimePlayed { get; init; }
        /// <summary>The player level (42 in a save whose character is level 42).</summary>
        public uint PlayerLevel { get; init; }
        /// <summary>Unix time in seconds (UTC) as stored.</summary>
        public uint SaveGameDate { get; init; }

        public static AcoHeader From(List<Node> nodes)
        {
            var p = new Props(nodes);
            return new AcoHeader
            {
                Version = p.U32("Version"), MagicNumber = p.U32("MagicNumber"), DlcPackagesBits = p.U32("DLCPackagesBits"),
                CodeChangelist = p.U32("CodeChangelist"), SaveGameId = p.U32("SaveGameID"), IsOptions = p.Bool("IsOptions"),
                TimePlayed = p.U32("TimePlayed"), PlayerLevel = p.U32("PlayerLevel"), SaveGameDate = p.U32("SaveGameDate"),
            };
        }
    }
}
