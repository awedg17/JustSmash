using System;
using System.Collections.Generic;
using System.Linq;
using Edition = JustSmash.CareerCalendar.SavedEdition;

namespace JustSmash
{
    // One pre-draw request per athlete and edition. Selection owns admission and fixtures, not the request button.
    [Serializable] public sealed class NationalEntry
    {
        internal const string Requested = "Requested", Withdrawn = "Withdrawn";
        public string eventInstanceId, athleteId, status, reasonCode;
        public int requestedDay, withdrawnDay = -1;

        internal static NationalEntry Request(Edition e, string athlete, int day) => new NationalEntry
        { eventInstanceId = e.id, athleteId = athlete, requestedDay = day, status = Requested, reasonCode = "AwaitingSelection" };

        internal void Withdraw(int day)
        { status = Withdrawn; reasonCode = "PlayerWithdrew"; withdrawnDay = day; }

        internal void Validate(Career career, Edition e)
        {
            var draw = career.NationalDrawFor(eventInstanceId);
            var decision = draw?.applicants?.FirstOrDefault(a => a != null && a.athleteId == athleteId);
            bool selected = decision != null && (status == NationalDraw.Main || status == NationalDraw.Qualifying || status == NationalDraw.Rejected)
                && decision.status == status && decision.reasonCode == reasonCode && decision.requestedDay == requestedDay
                && withdrawnDay == -1 && e != null && career.day >= e.entryCloseDay;
            if (career.v2Id == null || e == null || e.kind != CareerCalendar.NationalKind || athleteId != career.LocalAthleteId ||
                e.endDay != e.startDay + 4 || e.entryCloseDay != e.startDay - 2 || requestedDay < CareerCalendar.OpenDay(e) ||
                requestedDay > e.entryCloseDay || requestedDay > career.day || !career.NationalAccessOn(requestedDay) ||
                !(selected || decision == null && (status == Requested && draw == null && reasonCode == "AwaitingSelection" && withdrawnDay == -1 && career.day <= e.entryCloseDay
                    || status == Withdrawn && reasonCode == "PlayerWithdrew" && withdrawnDay >= requestedDay && withdrawnDay <= Math.Min(career.day, e.entryCloseDay))))
                throw new ArgumentException("Pendaftaran National Circuit tidak cocok dengan atlet, edisi, atau tanggal.");
        }
    }

    public sealed partial class Career
    {
        [Serializable] public sealed class NationalField
        {
            public string editionId;
            public List<NationalDraw.Applicant> requests = new List<NationalDraw.Applicant>();
        }
        [Serializable] public sealed class RankLicence { public string athleteId; public int day; }
        public int worldVersion;
        public CareerWorld world;
        public List<NationalDraw> nationalDraws = new List<NationalDraw>();
        public List<NationalField> nationalFields = new List<NationalField>();
        public List<RankLicence> rankLicences = new List<RankLicence>();
        internal NationalDraw NationalDrawFor(string id) => nationalDraws?.Find(d => d != null && d.eventInstanceId == id);
        NationalDraw ActiveNational => nationalDraws?.Find(d => d.NextSlot(LocalAthleteId) != null);
        LocalOpen.Fixture DueNational
        {
            get { var f = ActiveNational?.Next(LocalAthleteId); return f?.scheduledDay == day ? f : null; }
        }
        internal string AthleteName(string id) => id == LocalAthleteId ? Name : world.NameOf(id);
        internal LocalStanding[] DomesticStandings(int asOf)
        {
            var results = world.PreseasonPlacements(asOf);
            if (localOpens != null) results = results.Concat(localOpens.SelectMany(d => d.PublishedPlacements(asOf)));
            if (nationalDraws != null) results = results.Concat(nationalDraws.SelectMany(d => d.PublishedPlacements(asOf)));
            return LocalStanding.RankResults(results, AthleteName);
        }
        int NationalLicenceDay(string id)
        {
            bool player = id == LocalAthleteId;
            if (player ? HasNationalOrigin : world?.HasNationalLicence(id) == true) return 0;
            int available = rankLicences?.Find(l => l.athleteId == id)?.day ?? int.MaxValue;
            if (localOpens != null) foreach (var open in localOpens)
                if (open.status == LocalOpen.Accepted && open.fixtures != null)
                    foreach (var f in open.fixtures)
                        if (f.roundId == "SF" && f.winnerId == id) available = Math.Min(available, f.scheduledDay);
            return available;
        }
        void PublishRankLicences()
        {
            if (day % 7 != 0) return;
            foreach (var row in DomesticStandings(day).Take(16))
                if (NationalLicenceDay(row.athleteId) > day) rankLicences.Add(new RankLicence { athleteId = row.athleteId, day = day });
        }
        int WaitingSince(string id, int requested)
        {
            var previous = nationalDraws.LastOrDefault() ?? world.domesticNationals.LastOrDefault();
            var old = previous?.applicants.FirstOrDefault(a => a.athleteId == id);
            return old?.status == NationalDraw.Rejected ? old.waitingSinceDay : requested;
        }
        void CollectNpcRequests()
        {
            foreach (var e in seasonEditions)
            {
                if (e.kind != CareerCalendar.NationalKind || day < CareerCalendar.OpenDay(e) || day > e.entryCloseDay || NationalDrawFor(e.id) != null) continue;
                var field = nationalFields.Find(f => f.editionId == e.id);
                if (field == null) nationalFields.Add(field = new NationalField { editionId = e.id });
                foreach (string id in world.DomesticNpcIds)
                {
                    if (NationalLicenceDay(id) > day || field.requests.Exists(a => a.athleteId == id)) continue;
                    field.requests.Add(new NationalDraw.Applicant { athleteId = id, rank = -1, requestedDay = day, waitingSinceDay = WaitingSince(id, day) });
                }
            }
        }
        internal void InitNationalWorld(bool opening)
        {
            world = CareerWorld.CreateForOrigin(v2Id, LocalAthleteId, opening, start == 1); worldVersion = CareerWorld.Version;
            nationalFields ??= new List<NationalField>(); nationalDraws ??= new List<NationalDraw>(); rankLicences ??= new List<RankLicence>();
            PublishRankLicences(); CollectNpcRequests();
        }
        void CloseNational(Edition e, NationalEntry player)
        {
            // The Local semifinal or a migrated calendar can open eligibility on this very date.
            CollectNpcRequests();
            var field = nationalFields.Single(f => f.editionId == e.id);
            var requests = field.requests.Select(a => a.Copy()).ToList();
            if (player != null) requests.Add(new NationalDraw.Applicant { athleteId = player.athleteId, requestedDay = player.requestedDay, waitingSinceDay = WaitingSince(player.athleteId, player.requestedDay) });
            var table = DomesticStandings(RankingSnapshotDay).ToDictionary(row => row.athleteId, StringComparer.Ordinal);
            foreach (var a in requests) { table.TryGetValue(a.athleteId, out var rank); a.rank = rank?.rank ?? -1; a.points = rank?.points ?? 0; }
            var locked = NationalDraw.Lock(e, RankingSnapshotDay, requests.ToArray());
            if (player != null)
            {
                var decision = locked.applicants.Single(a => a.athleteId == player.athleteId);
                player.status = decision.status; player.reasonCode = decision.reasonCode;
            }
            nationalDraws.Add(locked); nationalFields.Remove(field);
        }
        public void PublishNationalSelection(string id)
        {
            var e = EditionFor(id); var request = NationalEntryFor(id);
            if (e == null || day != e.entryCloseDay || pendingDeadlineId != id || request?.status != NationalEntry.Requested || NationalDrawFor(id) != null || PendingMatchId != null)
                throw new InvalidOperationException("Seleksi tidak cocok dengan agenda slot.");
            CloseNational(e, request); pendingDeadlineId = null; QueueNationalDecision();
        }
        void CloseUncontestedNational()
        {
            // End of the date: a Local finalist may still register after the final on deadline day.
            foreach (var field in nationalFields.ToArray())
            {
                var e = EditionFor(field.editionId);
                if (e.entryCloseDay != day) continue;
                if (NationalEntryFor(e.id)?.status == NationalEntry.Requested) throw new InvalidOperationException("Selesaikan seleksi nasional dahulu.");
                CloseNational(e, null);
            }
        }
        void ValidateNationals(Dictionary<string,Result> receipts)
        {
            void Check(bool ok) { if (!ok) throw new ArgumentException("Data seleksi nasional tidak cocok dengan slot."); }
            if (!DatedSeason) { Check(worldVersion == 0 && (nationalDraws?.Count ?? 0) == 0); return; }
            if (worldVersion == 0)
            {
                Check((world == null || world.version == 0) && (nationalDraws?.Count ?? 0) == 0 && (nationalFields?.Count ?? 0) == 0 && (rankLicences?.Count ?? 0) == 0);
                InitNationalWorld(false); // Older dated slots get identities, never invented past results.
            }
            Check(worldVersion == CareerWorld.Version && world != null && world.juniorPlayer == (start == 1)); world.Validate(v2Id, LocalAthleteId);
            Check(nationalFields != null && nationalDraws != null && rankLicences != null);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var grant in rankLicences)
                Check(grant != null && (grant.athleteId == LocalAthleteId || world.IsHomeNpc(grant.athleteId)) && seen.Add(grant.athleteId) && grant.day >= 0 && grant.day <= day && grant.day % 7 == 0);
            seen.Clear();
            foreach (var d in nationalDraws)
            {
                Check(d != null && seen.Add(d.eventInstanceId)); var e = EditionFor(d.eventInstanceId);
                Check(e != null && e.kind == CareerCalendar.NationalKind && d.applicants != null);
                var request = NationalEntryFor(e.id);
                foreach (var a in d.applicants)
                    Check(a != null && (a.athleteId == LocalAthleteId ? request != null && request.requestedDay == a.requestedDay && request.status == a.status : world.IsHomeNpc(a.athleteId)) && NationalLicenceDay(a.athleteId) <= a.requestedDay);
                d.Validate(this, e, receipts, AthleteName);
            }
            foreach (var f in nationalFields)
            {
                Check(f != null && seen.Add(f.editionId)); var e = EditionFor(f.editionId);
                Check(e != null && e.kind == CareerCalendar.NationalKind && CareerCalendar.OpenDay(e) <= day && day <= e.entryCloseDay && f.requests != null);
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var a in f.requests) Check(a != null && world.IsHomeNpc(a.athleteId) && ids.Add(a.athleteId) && a.rank == -1 && a.points == 0
                    && a.requestedDay >= CareerCalendar.OpenDay(e) && a.requestedDay <= day && a.waitingSinceDay <= a.requestedDay && NationalLicenceDay(a.athleteId) <= a.requestedDay);
            }
            foreach (var monday in rankLicences.GroupBy(l => l.day))
            {
                var top = new HashSet<string>(DomesticStandings(monday.Key).Take(16).Select(row => row.athleteId));
                Check(monday.All(l => top.Contains(l.athleteId)));
            }
        }
    }
}
