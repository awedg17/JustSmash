using System;
using System.Linq;

namespace JustSmash
{
    // Only the Local Open field, never a substitute for a national or world ranking.
    public sealed class LocalStanding
    {
        public sealed class Placement
        {
            public readonly string athleteId, eventInstanceId, finalPlacement;
            public readonly int points, resultDay;
            internal Placement(string athlete, string edition, string place, int value, int day)
            { athleteId = athlete; eventInstanceId = edition; finalPlacement = place; points = value; resultDay = day; }
        }
        public readonly string athleteId, name;
        public readonly int points, losses;
        public readonly Placement[] counted;
        public int rank { get; private set; }

        LocalStanding(Func<string,string> nameOf, IGrouping<string, Placement> group)
        {
            athleteId = group.Key; name = nameOf(athleteId);
            counted = group.Where(p => p.points > 0).OrderByDescending(p => p.points).ThenByDescending(p => p.resultDay)
                .ThenBy(p => p.eventInstanceId, StringComparer.Ordinal).Take(10).ToArray();
            points = counted.Sum(p => p.points); losses = group.Count(p => p.finalPlacement != "W");
        }
        internal static LocalStanding[] From(Career c, int asOf)
        {
            if (c.localOpens == null) return Array.Empty<LocalStanding>();
            return RankResults(c.localOpens.SelectMany(draw => draw.PublishedPlacements(asOf)), id => id == c.LocalAthleteId ? c.Name : LocalOpen.NameOf(id));
        }
        internal static LocalStanding[] RankResults(System.Collections.Generic.IEnumerable<Placement> results, Func<string,string> nameOf)
        {
            var rows = results.GroupBy(p => p.athleteId, StringComparer.Ordinal)
                .Select(group => new LocalStanding(nameOf, group)).Where(row => row.points > 0).ToArray();
            Array.Sort(rows, Compare);
            for (int i = 0; i < rows.Length; i++) rows[i].rank = i + 1;
            return rows;
        }
        static int Compare(LocalStanding a, LocalStanding b)
        {
            int cmp = b.points.CompareTo(a.points);
            for (int i = 0; cmp == 0 && i < Math.Max(a.counted.Length, b.counted.Length); i++)
                cmp = (i < b.counted.Length ? b.counted[i].points : 0).CompareTo(i < a.counted.Length ? a.counted[i].points : 0);
            if (cmp == 0) cmp = a.losses.CompareTo(b.losses);
            return cmp != 0 ? cmp : string.CompareOrdinal(a.athleteId, b.athleteId);
        }
    }
}
