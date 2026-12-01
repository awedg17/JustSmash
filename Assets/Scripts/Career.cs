using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace JustSmash
{
    [Serializable] public sealed partial class Career
    {
        public static readonly string[] Athletes = { "Damar Putra", "Nara Aruna", "Reno Surya" };
        // Persisted origins 0 and 1 keep their legacy meaning. The third origin only exists in a dated season.
        internal const int NationalStart = 2;
        public static readonly string[] Starts = { "Klub Kota", "Akademi", "Kualifikasi nasional" };
        internal static int StartCount(bool dated) => dated ? Starts.Length : NationalStart;
        public static readonly string[] Events = { "Open Kota", "Sirkuit Nasional", "World Circuit" };
        static readonly string[][] Seeds = {
            new[] { "Bima Santosa", "Tavi Daren", "Daru Naven" },
            new[] { "Arga Wijaya", "Mika Danta", "Lino Toran" },
            new[] { "Raka Pradana", "Kian Maren", "Aren Valen" }
        };
        [Serializable] public sealed class Result
        {
            public string id, opponent, eventInstanceId, athleteId, opponentId, roundId, rewardId;
            public int version, winner, day, tier, round, rankingPoints, prize, sp;
            public string EventName => string.IsNullOrEmpty(eventInstanceId) ? Events[tier] : tier == 1 ? CareerCalendar.NationalKind : CareerCalendar.LocalKind;
            public string RoundLabel => string.IsNullOrEmpty(eventInstanceId) ? (round == 0 ? "Semifinal" : "Final") : tier == 1 ? NationalDraw.Label(roundId) : LocalOpen.Label(roundId);
            public bool IsTitle => winner == 0 && (string.IsNullOrEmpty(eventInstanceId) ? round == 1 : roundId == "F");
            public string rules;
            public int[] games, finalGamePoints, gamePoints;
        }
        public int version = 1, slot, athlete, start, day, eventNumber, tier = -1, round, unlocked;
        public int skillPoints, stamina = 70, technique = 70;
        public int revision;
        [NonSerialized] internal string v2Id;
        public string slotName;
        public CareerCalendar.SavedEdition[] seasonEditions;
        // Zero in the original dated format: only the opening season had been generated.
        [SerializeField] internal int calendarThroughYear;
        public string pendingDeadlineId;
        internal void RenameSlot(string name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > 32 || name.Any(char.IsControl))
                throw new ArgumentException("Nama slot harus 1–32 karakter tanpa karakter kontrol");
            slotName = name;
        }
        public List<Result> history = new List<Result>();
        public string matchSnapshot;
        public AvatarAppearance appearance = new AvatarAppearance();
        public string Name => Athletes[athlete];
        public List<LocalOpen> localOpens = new List<LocalOpen>();
        public List<NationalEntry> nationalEntries = new List<NationalEntry>();
        internal NationalEntry NationalEntryFor(string id) => nationalEntries?.Find(n => n.eventInstanceId == id);
        internal CareerCalendar.SavedEdition EditionFor(string id) => string.IsNullOrEmpty(id) ? null : Array.Find(seasonEditions ?? Array.Empty<CareerCalendar.SavedEdition>(), e => e.id == id);
        NationalEntry FirstNationalRequest => nationalEntries?.Find(n => n.status == NationalEntry.Requested);
        internal bool HasNationalOrigin => DatedSeason && start == NationalStart;
        internal bool NationalAccessOn(int onDay) => DatedSeason && onDay >= 0 && NationalLicenceDay(LocalAthleteId) <= onDay;
        bool OptionalLocal(CareerCalendar.SavedEdition e) => HasNationalOrigin && e.kind == CareerCalendar.LocalKind && Entry(e.id) == null;
        internal string LocalAthleteId => v2Id == null ? null : v2Id + ":athlete:" + athlete;
        LocalOpen Entry(string id) => localOpens?.FirstOrDefault(e => e.eventInstanceId == id);
        LocalOpen ActiveLocal => localOpens?.FirstOrDefault(e => e.Active);
        LocalOpen.Fixture DueLocal
        {
            get { var next = ActiveLocal?.Next; return next != null && next.scheduledDay == day ? next : null; }
        }
        LocalOpen.Fixture DueFixture => DueLocal ?? DueNational;
        public string PendingMatchId => tier < 0 ? DueFixture?.matchId : $"{slot}:{eventNumber}:{tier}:{round}";
        public string Opponent => tier >= 0 ? Seeds[tier][round == 0 ? 0 : 1 + eventNumber % 2]
            : DueLocal is LocalOpen.Fixture f ? LocalOpen.NameOf(f.Other(LocalAthleteId)) : DueNational is LocalOpen.Fixture n ? AthleteName(n.Other(LocalAthleteId)) : null;
        public string Event => tier >= 0 ? Events[tier] : DueNational != null ? CareerCalendar.NationalKind : ActiveLocal != null ? CareerCalendar.LocalKind
            : ActiveNational != null || FirstNationalRequest != null ? CareerCalendar.NationalKind : null;
        public string RoundLabel => tier >= 0 ? (round == 0 ? "Semifinal" : "Final") : DueNational is LocalOpen.Fixture n ? NationalDraw.Label(n.roundId)
            : ActiveLocal?.Next is LocalOpen.Fixture f ? LocalOpen.Label(f.roundId) : ActiveNational?.NextSlot(LocalAthleteId) is LocalOpen.Fixture next ? NationalDraw.Label(next.roundId) : null;
        public int PendingMatchSeed => DueFixture?.seed ?? 0;
        public string ActiveEntryId => DueNational != null ? ActiveNational.eventInstanceId : ActiveLocal?.eventInstanceId ?? ActiveNational?.eventInstanceId ?? FirstNationalRequest?.eventInstanceId;
        internal bool EntryConflict(CareerCalendar.SavedEdition e)
        {
            bool Overlaps(string id) => id != e.id && EditionFor(id) is CareerCalendar.SavedEdition other && e.startDay <= other.endDay && other.startDay <= e.endDay;
            return ActiveLocal is LocalOpen local && Overlaps(local.eventInstanceId)
                || nationalEntries?.Exists(n => n.status == NationalEntry.Requested && Overlaps(n.eventInstanceId)) == true
                || nationalDraws?.Exists(d => Overlaps(d.eventInstanceId) && d.NextSlot(LocalAthleteId) != null) == true;
        }
        internal string EntryProblem(CareerCalendar.SavedEdition e)
        {
            if (e == null || v2Id == null || e.kind != CareerCalendar.LocalKind && e.kind != CareerCalendar.NationalKind) return "Pendaftaran edisi ini tidak tersedia.";
            if (day > e.entryCloseDay) return "Batas pendaftaran sudah lewat.";
            if (day < CareerCalendar.OpenDay(e)) return "Pendaftaran belum dibuka.";
            if (e.kind == CareerCalendar.NationalKind && !NationalAccessOn(day)) return "Capai final Local Open untuk mendapat lisensi kualifikasi nasional.";
            if (tier >= 0 || EntryConflict(e)) return "Jadwal turnamen bentrok.";
            if (!string.IsNullOrEmpty(pendingDeadlineId) && pendingDeadlineId != e.id) return "Selesaikan keputusan di Beranda dahulu.";
            if (e.kind == CareerCalendar.NationalKind) return NationalEntryFor(e.id) == null ? null : "Pendaftaran edisi ini sudah tercatat.";
            var local = Entry(e.id);
            if (day == e.entryCloseDay && pendingDeadlineId != e.id) return "Pendaftaran sudah ditutup.";
            return local == null || pendingDeadlineId == e.id && local.status == LocalOpen.Requested ? null : "Pendaftaran edisi ini sudah tercatat.";
        }
        internal bool CanRequest(CareerCalendar.SavedEdition e) => EntryProblem(e) == null;
        public string NextEntryId => (HasNationalOrigin ? seasonEditions.FirstOrDefault(e => e.kind == CareerCalendar.NationalKind && CanRequest(e)) : null)?.id
            ?? seasonEditions?.FirstOrDefault(CanRequest)?.id;
        // Day offset from Jan 4; current day for a mandatory action, -1 if the calendar has no more Local agenda.
        public int NextAgendaDay
        {
            get
            {
                if (!string.IsNullOrEmpty(pendingDeadlineId) || PendingMatchId != null) return day;
                if (seasonEditions == null) return -1;
                int target = Math.Min(ActiveLocal?.Next?.scheduledDay ?? int.MaxValue,
                    ActiveNational?.NextSlot(LocalAthleteId)?.scheduledDay ?? int.MaxValue);
                foreach (var e in seasonEditions)
                {
                    if (e.entryCloseDay <= day || OptionalLocal(e) || EntryConflict(e)) continue;
                    if (e.kind == CareerCalendar.NationalKind)
                    {
                        if (!NationalAccessOn(day) || NationalEntryFor(e.id)?.status == NationalEntry.Withdrawn) continue;
                    }
                    else if (e.kind != CareerCalendar.LocalKind) continue;
                    int open = CareerCalendar.OpenDay(e);
                    target = Math.Min(target, open > day ? open : e.entryCloseDay);
                }
                if (target != int.MaxValue) return target;
                return DatedSeason ? CareerCalendar.NextPublicationDay(this) : -1;
            }
        }
        // Apply to the host's candidate; ChangeCareer/SaveV2 commits before publishing it.
        public void RequestEntry(string eventInstanceId)
        {
            var e = EditionFor(eventInstanceId);
            var reason = EntryProblem(e);
            if (reason != null) throw new InvalidOperationException(reason);
            if (e.kind == CareerCalendar.NationalKind)
            {
                (nationalEntries ??= new List<NationalEntry>()).Add(NationalEntry.Request(e, LocalAthleteId, day));
                QueueNationalDecision();
                return;
            }
            var entry = Entry(e.id);
            if (entry == null)
            {
                entry = new LocalOpen { eventInstanceId = e.id, athleteId = LocalAthleteId, requestedDay = day, status = LocalOpen.Requested };
                (localOpens ??= new List<LocalOpen>()).Add(entry);
            }
            if (pendingDeadlineId == e.id) { entry.Accept(e); pendingDeadlineId = null; QueueNationalDecision(); }
        }
        // A request may close on the day of a Local final. Keep that final playable first.
        void QueueNationalDecision()
        {
            if (nationalEntries == null || nationalEntries.Count == 0 || !string.IsNullOrEmpty(pendingDeadlineId) || PendingMatchId != null) return;
            pendingDeadlineId = nationalEntries.Find(n => n.status == NationalEntry.Requested && EditionFor(n.eventInstanceId)?.entryCloseDay == day)?.eventInstanceId;
        }
        internal void WithdrawNational(string id)
        {
            var request = NationalEntryFor(id);
            var edition = EditionFor(id);
            if (request?.status != NationalEntry.Requested || edition == null || day > edition.entryCloseDay)
                throw new InvalidOperationException("Pendaftaran ini tidak dapat ditarik.");
            request.Withdraw(day);
            if (pendingDeadlineId == id) pendingDeadlineId = null;
            QueueNationalDecision();
        }
        internal void Decline(string id)
        {
            var e = seasonEditions.First(ed => ed.id == id);
            if (e.kind == CareerCalendar.LocalKind)
            {
                var entry = Entry(id);
                if (entry == null)
                {
                    entry = new LocalOpen { eventInstanceId = id, athleteId = LocalAthleteId, requestedDay = -1 };
                    (localOpens ??= new List<LocalOpen>()).Add(entry);
                }
                entry.status = LocalOpen.Withdrawn;
            }
            else if (e.kind == CareerCalendar.NationalKind) { WithdrawNational(id); return; }
            pendingDeadlineId = null;
            QueueNationalDecision();
        }
        // The first committed Local semifinal win is the licence; no expiring points or second save flag.
        internal Result NationalAccessResult
        {
            get
            {
                string me = LocalAthleteId;
                return me == null ? null : history.Find(r => r.athleteId == me && r.tier == 0 && !string.IsNullOrEmpty(r.eventInstanceId)
                    && r.roundId == "SF" && r.winner == 0);
            }
        }
        public string NationalAccessEditionId => NationalAccessResult?.eventInstanceId;
        public int Titles => history.Count(r => r.IsTitle);
        public int RankingSnapshotDay => day - day % 7; // The slot epoch is Monday.
        public LocalStanding[] LocalStandingsAt(int snapshotDay)
        {
            if (snapshotDay < 0) throw new ArgumentOutOfRangeException(nameof(snapshotDay));
            return LocalStanding.From(this, snapshotDay);
        }
        [NonSerialized] LocalStanding[] publishedLocal;
        [NonSerialized] int publicationDay;
        internal LocalStanding[] PublishedLocalStandings
        {
            get
            {
                int at = RankingSnapshotDay;
                if (publishedLocal == null || publicationDay != at) { publishedLocal = LocalStandingsAt(at); publicationDay = at; }
                return publishedLocal;
            }
        }
        internal LocalStanding PublishedLocalPlayer => Array.Find(PublishedLocalStandings, row => row.athleteId == LocalAthleteId);
        // Earned points on the result receipt are distinct from the points already published on Monday.
        public int Points => history.Where(r => r.day > day - 364).OrderByDescending(r => r.rankingPoints).Take(10).Sum(r => r.rankingPoints);
        public int Prize => history.Sum(r => r.prize);
        bool DatedSeason => v2Id != null && seasonEditions?.Length > 0;
        public int TierPoints(int entry)
        {
            if (entry < 0 || entry >= Events.Length) throw new ArgumentOutOfRangeException(nameof(entry));
            if (DatedSeason) return entry == 0 ? PublishedLocalPlayer?.points ?? 0 : 0;
            return history.Where(r => r.tier == entry && r.day > day - 364).OrderByDescending(r => r.rankingPoints).Take(10).Sum(r => r.rankingPoints);
        }
        public int TierRank(int entry)
        {
            if (entry < 0 || entry >= Events.Length) throw new ArgumentOutOfRangeException(nameof(entry));
            // ponytail: seasonal Local draws have real opponents; only the undated legacy ladder uses benchmarks.
            if (DatedSeason) return entry == 0 ? PublishedLocalPlayer?.rank ?? 0 : 0;
            int points = TierPoints(entry);
            return points == 0 ? 0 : 1 + Enumerable.Range(1, 64).Count(i => i * (20 << entry) >= points);
        }
        public int WorldPoints => TierPoints(2);
        public int Rank => TierRank(2);
        internal void AdvanceDays(int count)
        {
            if (!string.IsNullOrEmpty(pendingDeadlineId) || DueFixture != null)
                throw new InvalidOperationException("Selesaikan agenda hari ini di Beranda dahulu.");
            while (count-- > 0 && string.IsNullOrEmpty(pendingDeadlineId) && DueFixture == null)
            {
                if (DatedSeason) CloseUncontestedNational();
                day++;
                if (DatedSeason)
                {
                    CareerCalendar.PrepareSeasons(this);
                    PublishRankLicences(); CollectNpcRequests();
                    foreach (var draw in nationalDraws)
                        draw.ResolveNpcDay(day, LocalAthleteId, world.Strength);
                }
                pendingDeadlineId = seasonEditions?.FirstOrDefault(e => e.entryCloseDay == day && e.kind != CareerCalendar.NationalKind && !OptionalLocal(e))?.id;
                if (localOpens != null) foreach (var entry in localOpens) entry.ResolveNpcDay(day);
                QueueNationalDecision();
            }
        }
        public void Register(int entry)
        {
            if (seasonEditions != null && seasonEditions.Length > 0) throw new InvalidOperationException("Pilih edisi dari kalender musim.");
            if (tier >= 0 || entry < 0 || entry > unlocked) throw new InvalidOperationException("Turnamen belum tersedia");
            AdvanceDays(1); tier = entry; round = 0; eventNumber++;
        }
        public void CompleteMatch(string id, string json)
        {
            if (history.Any(r => r.id == id)) return;
            if (id == null || id != PendingMatchId) throw new InvalidOperationException("Laga bukan ronde aktif");
            var result = JsonUtility.FromJson<Result>(json);
            ValidateScore(result);
            if (DueLocal is LocalOpen.Fixture fixture)
            {
                if (result.gamePoints.Any(p => p < 0)) throw new ArgumentException("Skor Local Open tidak lengkap.");
                ActiveLocal.Complete(this, fixture, result);
                QueueNationalDecision();
                return;
            }
            if (DueNational is LocalOpen.Fixture national)
            {
                ActiveNational.Complete(this, national, result, AthleteName);
                QueueNationalDecision();
                return;
            }
            result.eventInstanceId = result.athleteId = result.opponentId = result.roundId = result.rewardId = null;
            result.id = id; result.opponent = Opponent; result.day = day; result.tier = tier; result.round = round;
            bool won = result.winner == 0;
            bool finished = !won || round == 1;
            result.rankingPoints = !finished ? 0 : (won ? 160 : round == 1 ? 100 : 40) << tier;
            result.prize = result.rankingPoints * 5;
            history.Add(result); skillPoints += won ? 2 : 1;
            matchSnapshot = null;
            if (finished)
            {
                if (won && tier == unlocked && unlocked < Events.Length - 1) unlocked++;
                tier = -1; round = 0;
            }
            else round = 1;
            if (string.IsNullOrEmpty(pendingDeadlineId)) AdvanceDays(finished ? 2 : 1);
        }
        public void Train()
        {
            if (tier >= 0) throw new InvalidOperationException("Selesaikan turnamen dahulu");
            AdvanceDays(1); skillPoints += start == 1 ? 3 : 2;
        }
        public void Upgrade(bool endurance)
        {
            if (PendingMatchId != null || skillPoints < 3 || (endurance ? stamina : technique) >= 100)
                throw new InvalidOperationException("Peningkatan belum tersedia");
            if (endurance) stamina++; else technique++;
            skillPoints -= 3;
        }
        static void ValidateScore(Result r)
        {
            if (r == null || r.version != 2 || r.rules != "Official15" || r.winner < 0 || r.winner > 1 || r.games?.Length != 2
                || r.finalGamePoints?.Length != 2 || r.games[r.winner] != 2 || r.games[1 - r.winner] < 0 || r.games[1 - r.winner] > 1)
                throw new ArgumentException("Skor Official 15 tidak valid");
            new SinglesMatch { Winner = r.winner, Games = r.games, Points = r.finalGamePoints, GameNumber = r.games.Sum(), GamePoints = r.gamePoints }.ValidateGamePoints(false);
        }
        internal void Validate(int expectedSlot)
        {
            if (version != 1 || slot != expectedSlot || slot < 1 || slot > 2 || athlete < 0 || athlete >= Athletes.Length || start < 0 || start >= StartCount(DatedSeason)
                || day < 0 || day > 1000000 || eventNumber < 0 || eventNumber > day || tier < -1 || tier > unlocked || unlocked < 0 || unlocked >= Events.Length
                || round < 0 || round > 1 || (tier < 0 && round != 0) || skillPoints < 0 || skillPoints > 4000000 || stamina < 70 || stamina > 100
                || technique < 70 || technique > 100 || history == null || matchSnapshot?.Length > 8000000)
                throw new ArgumentException("Slot karier tidak valid");
            if (revision < 0) throw new ArgumentException("Revisi slot tidak valid");
            if (!string.IsNullOrEmpty(slotName)) RenameSlot(slotName);
            if (seasonEditions != null)
            {
                var editionIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var edition in seasonEditions)
                    if (edition == null || string.IsNullOrEmpty(edition.id) || !editionIds.Add(edition.id) ||
                        string.IsNullOrEmpty(edition.kind) || edition.startDay < 0 || edition.endDay < edition.startDay ||
                        edition.entryCloseDay < -1 || edition.entryCloseDay >= edition.startDay ||
                        edition.rulesetVersion != 1 || edition.rules != "Official15")
                        throw new ArgumentException("Edisi karier tidak valid");
                if (calendarThroughYear != 0)
                {
                    var date = CareerCalendar.Epoch.AddDays(day);
                    if (calendarThroughYear < CareerCalendar.Epoch.Year || calendarThroughYear > date.Year + (date.Month == 12 ? 1 : 0) ||
                        !editionIds.Contains($"{calendarThroughYear}-finals")) throw new ArgumentException("Tahun kalender tidak cocok dengan edisi slot.");
                }
            }
            if (!string.IsNullOrEmpty(pendingDeadlineId) && seasonEditions?.Any(e => e.id == pendingDeadlineId && e.entryCloseDay == day) != true)
                throw new ArgumentException("Deadline tidak cocok dengan tanggal/edisi slot.");
            if (appearance == null) appearance = new AvatarAppearance();
            appearance.Validate();
            var ids = new HashSet<string>();
            var receipts = new Dictionary<string, Result>(StringComparer.Ordinal);
            foreach (var r in history)
            {
                ValidateScore(r);
                if (string.IsNullOrEmpty(r.id) || !ids.Add(r.id) || string.IsNullOrEmpty(r.opponent) || r.day < 0 || r.day > day)
                    throw new ArgumentException("Arsip karier tidak valid");
                if (!string.IsNullOrEmpty(r.eventInstanceId)) receipts.Add(r.id, r);
                else if (r.tier < 0 || r.tier >= Events.Length || r.round < 0 || r.round > 1 || r.rankingPoints < 0
                    || r.rankingPoints > 640 || r.prize != r.rankingPoints * 5 || !string.IsNullOrEmpty(r.rewardId) || r.id.Contains("/"))
                    throw new ArgumentException("Arsip karier lama tidak valid");
            }
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int active = 0;
            if (localOpens != null) foreach (var entry in localOpens)
            {
                if (entry == null || !seen.Add(entry.eventInstanceId)) throw new ArgumentException("Entry Local ganda/tidak valid.");
                entry.Validate(this, seasonEditions?.FirstOrDefault(e => e.id == entry.eventInstanceId), receipts);
                if (entry.Active) active++;
            }
            if (nationalEntries?.Exists(n => n == null) == true) throw new ArgumentException("Entry nasional kosong.");
            ValidateNationals(receipts);
            if (nationalEntries != null)
            {
                foreach (var entry in nationalEntries)
                {
                    if (!seen.Add(entry.eventInstanceId)) throw new ArgumentException("Entry nasional ganda.");
                    var e = EditionFor(entry.eventInstanceId);
                    entry.Validate(this, e);
                    if (entry.status == NationalEntry.Requested && (tier >= 0 || EntryConflict(e) ||
                        day == e.entryCloseDay && string.IsNullOrEmpty(pendingDeadlineId) && DueLocal == null))
                        throw new ArgumentException("Jadwal atau tenggat entry nasional tidak cocok.");
                }
            }
            if (EditionFor(pendingDeadlineId)?.kind == CareerCalendar.NationalKind && NationalEntryFor(pendingDeadlineId)?.status != NationalEntry.Requested)
                throw new ArgumentException("Tenggat nasional tanpa pendaftaran.");
            if (receipts.Count != 0 || active > 1 || active != 0 && tier >= 0 || ids.Contains(PendingMatchId))
                throw new ArgumentException("Arsip dan bagan tidak cocok.");
            if (!string.IsNullOrEmpty(matchSnapshot))
            {
                if (PendingMatchId == null) throw new ArgumentException("Snapshot tanpa pertandingan aktif.");
                CourtPrototype.CareerSnapshotResult(matchSnapshot);
            }
        }
    }

    public static class CareerStore
    {
        static string PathFor(int slot) => slot < 1 || slot > 2 ? throw new ArgumentOutOfRangeException(nameof(slot))
            : Path.Combine(LocalGameData.Root, "careers", $"slot-{slot}-v1.json");
        static Career Read(string path, int slot, string v2Id = null)
        {
            if (new FileInfo(path).Length > 16000000) throw new ArgumentException("Slot terlalu besar");
            var value = JsonUtility.FromJson<Career>(File.ReadAllText(path));
            if (value == null) throw new ArgumentException("Slot kosong");
            value.v2Id = v2Id;
            value.Validate(slot);
            return value;
        }
        static Career ReadSlot(string path, int slot, out bool recovered)
        {
            recovered = false;
            if (!File.Exists(path)) { recovered = File.Exists(path + ".bak"); return recovered ? Read(path + ".bak", slot) : null; }
            try { return Read(path, slot); }
            catch (ArgumentException) when (File.Exists(path + ".bak"))
            {
                recovered = true;
                return Read(path + ".bak", slot);
            }
        }
        static bool TryReadPending(string pendingPath, Career target, out string result, out string snapshot)
        {
            result = null; snapshot = null;
            if (target?.PendingMatchId == null || !File.Exists(pendingPath)) return false;
            try
            {
                var pending = Read(pendingPath, target.slot, target.v2Id);
                if (pending.revision != target.revision || pending.PendingMatchId != target.PendingMatchId) return false;
                result = CourtPrototype.CareerSnapshotResult(pending.matchSnapshot);
                if (result == null) return false;
                snapshot = pending.matchSnapshot;
                return true;
            }
            catch (ArgumentException) { return false; }
        }
        static int TryReadRevision(string path, bool wrapped)
        {
            if (!File.Exists(path) || new FileInfo(path).Length > (wrapped ? 32000000 : 16000000)) return -1;
            try
            {
                string json = File.ReadAllText(path);
                var value = wrapped ? JsonUtility.FromJson<ImportedSlot>(json)?.legacy : JsonUtility.FromJson<Career>(json);
                return value != null && value.revision >= 0 ? value.revision : -1;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return -1; }
        }
        static int NextRevision(string path, int oldRevision, bool recovered, bool wrapped = false)
        {
            string dir = Path.GetDirectoryName(path);
            string name = Path.GetFileName(path);
            int highest = Math.Max(oldRevision, Math.Max(TryReadRevision(path, wrapped), Math.Max(TryReadRevision(path + ".bak", wrapped), TryReadRevision(path + ".pending", false))));
            int corruptCount = 0;
            if (Directory.Exists(dir))
                foreach (string file in Directory.GetFiles(dir, name + ".corrupt-*"))
                {
                    corruptCount++;
                    highest = Math.Max(highest, TryReadRevision(file, wrapped));
                }
            int next = checked(highest + 1);
            return recovered ? Math.Max(next, checked(oldRevision + 2 + corruptCount)) : next;
        }
        public static Career Load(int slot)
        {
            string path = PathFor(slot);
            var value = ReadSlot(path, slot, out _);
            if (TryReadPending(path + ".pending", value, out _, out string snapshot)) value.matchSnapshot = snapshot;
            return value;
        }
        [Serializable] sealed class ImportedSlot
        {
            public int version = 2;
            public string id;
            public Career legacy;
        }

        // ponytail: keep the original import as an immutable identity mapping and baseline.
        public static string ImportLegacy(int slot)
        {
            string source = PathFor(slot);
            string path = ImportPath(slot);
            using var held = LockSlot(source);
            if (File.Exists(path)) return ReadImport(path, slot).id;
            var value = Load(slot) ?? throw new InvalidOperationException("Slot karier kosong");
            var record = new ImportedSlot { id = Guid.NewGuid().ToString("N"), legacy = value };
            value.Validate(slot);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Write(path, record, null);
            return record.id;
        }

        public static Career LoadImported(string id)
        {
            if (!Guid.TryParseExact(id, "N", out var guid) || id != guid.ToString("N"))
                throw new ArgumentException("ID slot karier tidak valid", nameof(id));
            return FindImport(id)?.legacy;
        }

        static ImportedSlot FindImport(string id, string folder = null) => ReadableImports(folder).FirstOrDefault(record => record.id == id);

        static IEnumerable<ImportedSlot> ReadableImports(string folder = null)
        {
            for (int slot = 1; slot <= 2; slot++)
            {
                string path = folder == null ? ImportPath(slot) : Path.Combine(folder, $"legacy-{slot}.json");
                if (!File.Exists(path)) continue;
                ImportedSlot record;
                try { record = ReadImport(path, slot); }
                catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogWarning($"[career] Impor slot {slot} tidak dapat dibaca: {e.GetType().Name}");
                    continue;
                }
                yield return record;
            }
        }

        public static string CreateV2(int athlete, int start) => CreateV2(athlete, start, new AvatarAppearance());

        internal static string CreateV2(int athlete, int start, AvatarAppearance appearance)
        {
            string id = Guid.NewGuid().ToString("N");
            var value = new Career { slot = 1, athlete = athlete, start = start, revision = 1, v2Id = id,
                appearance = appearance, seasonEditions = CareerCalendar.InitialEditions(id), calendarThroughYear = CareerCalendar.Epoch.Year };
            value.InitNationalWorld(true);
            value.Validate(1);
            string path = V2Path(id);
            using var held = LockSlot(path);
            if (File.Exists(path)) throw new IOException("ID slot sudah dipakai");
            Write(path, new ImportedSlot { id = id, legacy = value }, null);
            return id;
        }

        public static string[] ListV2()
        {
            string folder = Path.GetDirectoryName(V2Path(Guid.Empty.ToString("N")));
            if (!Directory.Exists(folder)) return Array.Empty<string>();
            var ids = new HashSet<string>(Directory.EnumerateFiles(folder, "*.json")
                .Concat(Directory.EnumerateFiles(folder, "*.json.bak").Select(Path.GetFileNameWithoutExtension))
                .Select(Path.GetFileNameWithoutExtension)
                .Where(id => Guid.TryParseExact(id, "N", out var guid) && id == guid.ToString("N")), StringComparer.Ordinal);
            foreach (var record in ReadableImports()) ids.Add(record.id);
            return ids.Where(id => !File.Exists(V2Path(id) + ".deleted")).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        }

        // ponytail: a durable marker removes the slot from play without a partial multi-file delete.
        internal static void DeleteV2(Career value)
        {
            string path = V2Path(value.v2Id);
            using var held = LockSlot(path);
            var current = LoadV2(value.v2Id);
            if (current.revision != value.revision)
                throw new InvalidOperationException("Slot berubah di sesi lain. Buka ulang slot.");
            Write(path + ".deleted", new ImportedSlot { id = value.v2Id }, null);
        }

        public static Career LoadV2(string id) => ReadV2(id, out _);

        static Career ReadV2(string id, out bool recovered, string resolvedPath = null)
        {
            string path = resolvedPath ?? V2Path(id);
            recovered = false;
            if (File.Exists(path + ".deleted")) throw new FileNotFoundException("Slot karier sudah dihapus", path);
            ImportedSlot record;
            if (!File.Exists(path) && File.Exists(path + ".bak"))
            {
                recovered = true;
                record = ReadImport(path + ".bak");
            }
            else
            {
                try
                {
                    record = File.Exists(path) ? ReadImport(path) : FindImport(id, Path.GetDirectoryName(path)) ?? throw new FileNotFoundException("Slot karier tidak ditemukan", path);
                    if (record.id != id) throw new ArgumentException("ID slot tidak cocok dengan file");
                }
                catch (ArgumentException) when (File.Exists(path + ".bak"))
                {
                    recovered = true;
                    record = ReadImport(path + ".bak");
                }
            }
            if (record.id != id) throw new ArgumentException("ID slot tidak cocok dengan file");
            var value = record.legacy;
            value.v2Id = id;
            CareerCalendar.AddUpcomingEditions(value, id);
            if (TryReadPending(path + ".pending", value, out _, out string snapshot)) value.matchSnapshot = snapshot;
            return value;
        }

        public static Career AdvanceV2Day(string id, Career committed)
        {
            var candidate = NextDayCandidate(id, committed);
            SaveV2(id, candidate);
            return candidate;
        }

        internal static Career NextDayCandidate(string id, Career committed)
        {
            if (committed == null || committed.v2Id != id) throw new ArgumentException("Data berasal dari slot lain", nameof(committed));
            if (committed.seasonEditions == null || committed.seasonEditions.Length == 0 || committed.PendingMatchId != null ||
                !string.IsNullOrEmpty(committed.pendingDeadlineId))
                throw new InvalidOperationException("Selesaikan agenda karier sebelum melanjutkan tanggal.");
            var candidate = JsonUtility.FromJson<Career>(JsonUtility.ToJson(committed));
            candidate.v2Id = id;
            candidate.AdvanceDays(1);
            return candidate;
        }

        public static Career SkipV2Deadline(string id, Career committed, string editionId)
        {
            if (committed == null || committed.v2Id != id) throw new ArgumentException("Data berasal dari slot lain", nameof(committed));
            if (string.IsNullOrEmpty(editionId) || committed.pendingDeadlineId != editionId ||
                committed.seasonEditions?.Any(e => e.id == editionId && e.entryCloseDay >= 0 && e.entryCloseDay == committed.day) != true)
                throw new InvalidOperationException("Batas pendaftaran tidak cocok dengan agenda aktif.");
            var candidate = JsonUtility.FromJson<Career>(JsonUtility.ToJson(committed));
            candidate.v2Id = id;
            candidate.Decline(editionId);
            SaveV2(id, candidate);
            return candidate;
        }

        public static void SaveV2(string id, Career value) => SaveV2File(V2Path(id), id, value);

        // Resolve Application paths on the main thread. The writer only sees plain slot data and its captured file.
        internal static Action<Career> CaptureDayWriter(string id)
        {
            string path = V2Path(id);
            return candidate => SaveV2File(path, id, candidate);
        }
        static void SaveV2File(string path, string id, Career value)
        {
            if (value == null || value.v2Id != id) throw new ArgumentException("Data berasal dari slot lain", nameof(value));
            using var held = LockSlot(path);
            var current = ReadV2(id, out bool recovered, path);
            if (value.start != current.start) throw new ArgumentException("Jalur awal slot tidak dapat diganti.");
            value.Validate(current.slot);
            if (current.revision != value.revision)
                throw new InvalidOperationException("Slot berubah di sesi lain. Buka ulang slot.");
            if (TryReadPending(path + ".pending", current, out _, out _) && !value.history.Any(r => r.id == current.PendingMatchId))
                throw new InvalidOperationException("Selesaikan simpan hasil laga dahulu.");
            int previous = value.revision;
            value.revision = NextRevision(path, previous, recovered, wrapped: true);
            string backup = recovered ? path + ".corrupt-" + Guid.NewGuid().ToString("N") : path + ".bak";
            try { Write(path, new ImportedSlot { id = id, legacy = value }, backup); }
            catch { value.revision = previous; throw; }
        }

        static string V2Path(string id)
        {
            if (!Guid.TryParseExact(id, "N", out var guid) || id != guid.ToString("N"))
                throw new ArgumentException("ID slot karier tidak valid", nameof(id));
            return Path.Combine(LocalGameData.Root, "careers-v2", id + ".json");
        }

        static string ImportPath(int slot) => Path.Combine(LocalGameData.Root, "careers-v2", $"legacy-{slot}.json");

        static ImportedSlot ReadImport(string path, int? slot = null)
        {
            if (new FileInfo(path).Length > 32000000) throw new ArgumentException("Slot terlalu besar");
            var record = JsonUtility.FromJson<ImportedSlot>(File.ReadAllText(path));
            if (record == null || record.version != 2 || record.legacy == null ||
                !Guid.TryParseExact(record.id, "N", out var guid) || record.id != guid.ToString("N"))
                throw new ArgumentException("Impor slot tidak valid");
            record.legacy.v2Id = record.id;
            record.legacy.Validate(slot ?? record.legacy.slot);
            record.legacy.v2Id = null; // Only LoadV2 returns an editable slot, not LoadImported.
            return record;
        }

        static FileStream LockSlot(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            return new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        static Career CheckRevision(string path, Career value, out bool recovered)
        {
            var current = ReadSlot(path, value.slot, out recovered);
            if ((current?.revision ?? 0) != value.revision)
                throw new InvalidOperationException("Slot berubah di sesi lain. Buka ulang slot.");
            return current;
        }
        internal static string StageResult(Career value, string snapshot)
        {
            string path = value.v2Id == null ? PathFor(value.slot) : V2Path(value.v2Id);
            using var held = LockSlot(path);
            var current = value.v2Id == null ? CheckRevision(path, value, out _) : LoadV2(value.v2Id);
            if (current != null && current.revision != value.revision)
                throw new InvalidOperationException("Slot berubah di sesi lain. Buka ulang slot.");
            string result = CourtPrototype.CareerSnapshotResult(snapshot);
            if (current?.PendingMatchId == null || current.PendingMatchId != value.PendingMatchId || result == null)
                throw new InvalidOperationException("Hasil karier belum final");
            string pendingPath = path + ".pending";
            if (TryReadPending(pendingPath, current, out string existingResult, out _)) return existingResult;
            current.matchSnapshot = snapshot;
            Write(pendingPath, current, null);
            return result;
        }
        public static void Save(Career value)
        {
            string path = PathFor(value.slot);
            value.Validate(value.slot);
            using var held = LockSlot(path);
            var current = CheckRevision(path, value, out bool recovered);
            if (TryReadPending(path + ".pending", current, out _, out _) && !value.history.Any(r => r.id == current.PendingMatchId))
                throw new InvalidOperationException("Selesaikan simpan hasil laga dahulu.");
            int oldRevision = value.revision;
            value.revision = NextRevision(path, oldRevision, recovered);
            try { Write(path, value, recovered ? path + ".corrupt-" + Guid.NewGuid().ToString("N") : path + ".bak"); }
            catch { value.revision = oldRevision; throw; }
        }
        static void Write(string path, object value, string backup)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                {
                    byte[] data = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(value));
                    stream.Write(data, 0, data.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Replace(temp, path, backup);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
