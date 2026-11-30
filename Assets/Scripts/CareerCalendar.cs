using System;
using System.Collections.Generic;
using System.Linq;

namespace JustSmash
{
    public static class CareerCalendar
    {
        public sealed class Edition
        {
            public readonly string Id, Kind;
            public readonly DateTime Start, End;
            public readonly DateTime? EntryClose;

            internal Edition(string id, string kind, DateTime start, int duration, DateTime? entryClose = null)
            {
                Id = id;
                Kind = kind;
                Start = start;
                End = start.AddDays(duration - 1);
                EntryClose = entryClose;
            }
        }

        internal static readonly DateTime Epoch = new DateTime(2027, 1, 4);

        [Serializable] public sealed class SavedEdition
        {
            public string id, kind, rules;
            public int startDay, endDay, entryCloseDay, rulesetVersion, seed;
        }

        internal static SavedEdition[] InitialEditions(string slotId) => BuildSeason(2027).Select(e => new SavedEdition
        {
            id = e.Id, kind = e.Kind, rules = "Official15", rulesetVersion = 1,
            startDay = (e.Start - Epoch).Days, endDay = (e.End - Epoch).Days,
            entryCloseDay = e.EntryClose.HasValue ? (e.EntryClose.Value - Epoch).Days : -1,
            seed = (slotId + e.Id).Aggregate(17, (hash, ch) => unchecked(hash * 31 + ch))
        }).ToArray();

        // ponytail: date templates only; venue and full entry phases are added with competition registration.
        public static Edition[] BuildSeason(int year)
        {
            if (year < 2027 || year > 9998) throw new ArgumentOutOfRangeException(nameof(year));
            DateTime On(int month, int day) => new DateTime(year, month, day);
            var jan4 = On(1, 4);
            var firstMonday = jan4.AddDays(-((int)jan4.DayOfWeek + 6) % 7);
            DateTime Week(int week) => firstMonday.AddDays((week - 1) * 7);
            var blocked = new List<Edition>();
            bool olympics = (year - 2028) % 4 == 0;
            blocked.Add(olympics ? new Edition($"{year}-olympics", "Olympics", On(7, 15), 10)
                : new Edition($"{year}-worlds", "World Championships", On(7, 14), 12));
            if (year % 2 == 0)
            {
                blocked.Add(new Edition($"{year}-thomas-q", "Thomas Qualifier", On(3, 29), 8));
                blocked.Add(new Edition($"{year}-thomas", "Thomas Cup", On(5, 8), 12));
            }

            var source = new List<Edition>();
            void AddTour(int tier, int duration, params int[] weeks)
            {
                foreach (int week in weeks)
                    source.Add(new Edition($"{year}-s{tier}-w{week}", $"Super {tier}", Week(week), duration));
            }
            AddTour(1000, 11, 2, 11, 21, 32, 41);
            AddTour(750, 6, 6, 16, 25, 35, 44, 46);
            AddTour(500, 7, 3, 7, 12, 17, 22, 27, 33, 38, 45);
            AddTour(300, 7, 4, 8, 13, 18, 23, 28, 34, 39, 43, 47);
            AddTour(100, 7, 5, 15, 20, 30, 40);
            Edition Conflict(Edition e) => blocked.Where(b => e.Start <= b.End && e.End >= b.Start)
                .OrderByDescending(b => b.End).FirstOrDefault();
            var retained = source.Where(e => Conflict(e) == null).ToList();
            var reserved = new HashSet<DateTime>(retained.Select(e => e.Start));
            foreach (var planned in source.Where(e => Conflict(e) != null).OrderBy(e => e.Start))
            {
                var candidate = planned;
                int duration = (planned.End - planned.Start).Days + 1;
                while (true)
                {
                    var conflict = Conflict(candidate);
                    if (conflict == null && reserved.Add(candidate.Start)) break;
                    var next = conflict != null ? conflict.End.AddDays(1) : candidate.Start.AddDays(1);
                    candidate = new Edition(planned.Id, planned.Kind, next, duration);
                }
                retained.Add(candidate);
            }
            var finals = new Edition($"{year}-finals", "World Tour Finals", Week(50), 5);
            if (retained.Any(e => e.End >= finals.Start)) throw new InvalidOperationException("World Tour overlaps Finals");
            retained.Add(finals);
            retained.AddRange(blocked);
            if (year == 2027) retained.Add(new Edition("2027-local-opener", "Local Open", On(1, 7), 3, On(1, 5)));
            return retained.OrderBy(e => e.Start).ThenBy(e => e.Id, StringComparer.Ordinal).ToArray();
        }
    }
}
