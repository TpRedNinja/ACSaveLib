using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acod
{
    /// <summary>Header container of an Odyssey save (10 items; three keys have no known name and are only reachable through <see cref="AcodSaveFile.HeaderProperties"/>).</summary>
    public sealed class AcodHeader
    {
        /// <summary>Unix time in seconds (UTC); matches the time in the save title.</summary>
        public uint FileModifiedTime { get; init; }
        public uint CodeChangelist { get; init; }
        public uint DataChangelist { get; init; }
        public uint SoundChangelist { get; init; }
        public bool IsOptions { get; init; }
        public uint DebugContextObject { get; init; }
        /// <summary>3 in the options save and 0 in the game saves read; meaning not known.</summary>
        public uint MetaData { get; init; }

        public static AcodHeader From(List<Node> nodes)
        {
            var p = new Props(nodes);
            return new AcodHeader
            {
                FileModifiedTime = p.U32("FileModifiedTime"), CodeChangelist = p.U32("CodeChangelist"), DataChangelist = p.U32("DataChangelist"),
                SoundChangelist = p.U32("SoundChangelist"), IsOptions = p.Bool("IsOptions"), DebugContextObject = p.U32("DebugContextObject"),
                MetaData = p.U32("MetaData"),
            };
        }
    }
}
