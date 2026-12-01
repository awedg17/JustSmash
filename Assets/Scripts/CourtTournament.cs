using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Edition = JustSmash.CareerCalendar.SavedEdition;

namespace JustSmash
{
    public sealed partial class CourtPrototype
    {
        CareerPresenter tournaments;
        Career renderedSeason;
        string viewSlot, selectedEdition, detailEdition, kindFilter, registrationEdition;
        int statusFilter, firstEdition, drawRound, pairPage, agendaRows, maxOffset, dragOffset;
        string[] tournamentKeys = Array.Empty<string>();
        static readonly string[] EntryFilters = { "Bisa diikuti", "Terdaftar", "Semua" };
        static readonly string[] RailKeys = { "TabRingkasan", "TabKalender", "TabAtlet", "TabPeringkat" };
        bool TournamentScreen => screen == GameScreen.CareerCalendar && HasSeason && !testerOpen;
        void SyncTournaments(bool force = false)
        {
            if (!TournamentScreen) { if (tournaments != null && tournaments.gameObject.activeSelf) tournaments.gameObject.SetActive(false); return; }
            if (tournaments == null)
            {
                var root = Resources.Load<GameObject>("JustSmash/Tournaments");
                if (root == null || !root.TryGetComponent<CareerPresenter>(out var prefab)) throw new InvalidOperationException("Prefab turnamen tidak terpasang.");
                tournaments = Instantiate(prefab, transform, false); tournaments.Bind(TournamentRelease);
            }
            if (viewSlot != ActiveCareer.v2Id)
            {
                viewSlot = ActiveCareer.v2Id; selectedEdition = detailEdition = kindFilter = null;
                statusFilter = firstEdition = drawRound = pairPage = 0; force = true;
            }
            if (!tournaments.gameObject.activeSelf) { tournaments.gameObject.SetActive(true); force = true; }
            bool reshape = tournaments.ViewChanged(force);
            if (!force && !reshape && renderedSeason == ActiveCareer) return;
            if (reshape && menuFinger != -1) CancelMenuPress();
            renderedSeason = ActiveCareer; PaintTournaments();
        }
        Rect TournamentBounds(string key)
        {
            SyncTournaments(); var px = tournaments.Bounds(key); if (px.width <= 0) return Rect.zero;
            var area = Screen.safeArea; float s = Mathf.Max(.01f, uiScale);
            return new Rect((px.xMin - area.xMin) / s, (area.yMax - px.yMax) / s, px.width / s, px.height / s);
        }
        static string ShortDate(int day) => CareerCalendar.Epoch.AddDays(day).ToString("d MMM", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));
        LocalOpen SavedEntry(string id) => ActiveCareer.localOpens?.Find(v => v.eventInstanceId == id);
        string EntryStatus(Edition e)
        {
            var entry = SavedEntry(e.id);
            if (entry?.status == LocalOpen.Requested) return "Menunggu konfirmasi";
            if (entry?.status == LocalOpen.Withdrawn) return "Dilewati";
            if (entry?.status == LocalOpen.Accepted) return entry.Next != null ? "Diterima" : "Selesai bermain";
            if (ActiveCareer.NationalEntryFor(e.id) is NationalEntry national)
            {
                switch (national.status)
                {
                    case NationalEntry.Requested: return "Menunggu seleksi";
                    case NationalEntry.Withdrawn: return "Ditarik";
                    case NationalDraw.Rejected: return "Tidak lolos · kuota penuh";
                    default: return ActiveCareer.NationalDrawFor(e.id)?.NextSlot(national.athleteId) == null ? "Selesai bermain"
                        : national.status == NationalDraw.Qualifying ? "Lolos seleksi kualifikasi" : "Diterima di bagan utama";
                }
            }
            if (ActiveCareer.CanRequest(e)) return "Pendaftaran dibuka";
            return e.endDay < ActiveCareer.day ? "Selesai" : e.entryCloseDay >= 0 && e.entryCloseDay < ActiveCareer.day ? "Pendaftaran ditutup" : "Terjadwal";
        }
        string EntryAction(Edition e) => e != null && ActiveCareer.CanRequest(e)
            ? (e.kind == CareerCalendar.LocalKind && ActiveCareer.pendingDeadlineId == e.id ? "Konfirmasi " : "Daftar ") + e.kind : null;
        bool Registered(Edition e) => SavedEntry(e.id) is LocalOpen local && local.status != LocalOpen.Withdrawn
            || ActiveCareer.NationalEntryFor(e.id) is NationalEntry national && national.status != NationalEntry.Withdrawn;
        void PaintTournaments()
        {
            var c = ActiveCareer; var p = tournaments; p.Begin(); var keys = new List<string>();
            void Button(string key, string label, Rect box, bool main = false, bool compact = false)
            { if (key == null) return; keys.Add(key); p.Action(key, label, box, main, compact); }
            float w = p.Dp.x, h = p.Dp.y, rail = Mathf.Max(82, 72 * p.FontScale), x = rail + 16, body = w - x - 12, bottom = h - 54;
            for (int i = 0; i < RailKeys.Length; i++) Button(RailKeys[i], CareerLabel(RailKeys[i]), new Rect(6, 58 + i * 55, rail, 48), i == 1, true);
            Button("Kembali", "Kembali", new Rect(w - 100, 4, 92, 48), false, true);
            var ed = Array.Find(c.seasonEditions, a => a.id == detailEdition);
            p.Text(ed?.kind ?? "Turnamen", new Rect(12, 3, w - 126, 46), 23, true);
            if (ed == null)
            {
                float half = (body - 6) / 2;
                Button("Filter status", "Status: " + EntryFilters[statusFilter], new Rect(x, 56, half, 48), false, true);
                Button("Filter jenis", "Jenis: " + (kindFilter ?? "Semua"), new Rect(x + half + 6, 56, half, 48), false, true);
                var list = c.seasonEditions.Where(a => (kindFilter == null || a.kind == kindFilter) &&
                    (statusFilter == 2 || (statusFilter == 0 ? c.CanRequest(a) : Registered(a))))
                    .OrderBy(a => a.startDay).ThenBy(a => a.id, StringComparer.Ordinal).ToArray();
                agendaRows = Mathf.Max(1, Mathf.FloorToInt((bottom - 112) / 56));
                maxOffset = Mathf.Max(0, list.Length - agendaRows); firstEdition = Mathf.Clamp(firstEdition, 0, maxOffset);
                int count = Mathf.Min(agendaRows, list.Length - firstEdition);
                if (count == 0) p.Text("Belum ada turnamen untuk filter ini.", new Rect(x, 120, body, 56));
                for (int i = 0; i < count; i++)
                {
                    var e = list[firstEdition + i];
                    Button("Edisi:" + e.id, ShortDate(e.startDay) + "  ·  " + e.kind + "  ·  " + EntryStatus(e),
                        new Rect(x, 112 + i * 56, body, 50), selectedEdition == e.id, true);
                }
                var actions = new List<(string key, string label)>();
                if (firstEdition > 0) actions.Add(("Agenda sebelumnya", "Sebelumnya"));
                if (firstEdition < maxOffset) actions.Add(("Agenda berikut", "Berikutnya"));
                var eligible = list.Skip(firstEdition).Take(count).Where(c.CanRequest).ToArray();
                var shortcut = Array.Find(eligible, a => a.id == selectedEdition) ?? (eligible.Length == 1 ? eligible[0] : null);
                registrationEdition = shortcut?.id;
                var enter = EntryAction(shortcut); if (enter != null) actions.Add((enter, enter));
                if (c.PendingMatchId != null) { string play = string.IsNullOrEmpty(c.matchSnapshot) ? "Main laga" : "Lanjut laga"; actions.Add((play, play)); }
                else if (string.IsNullOrEmpty(c.pendingDeadlineId)) actions.Add(("Simulasi 7 hari", "Simulasi 7 hari"));
                Footer(actions);
            }
            else
            {
                var entry = SavedEntry(ed.id);
                string deadline = ed.entryCloseDay >= 0 ? "Batas pendaftaran: " + SeasonDate(ed.entryCloseDay) : "Tidak ada tenggat pendaftaran terbuka";
                p.Text(ShortDate(ed.startDay) + "–" + ShortDate(ed.endDay) + "  ·  " + deadline, new Rect(x, 49, body, 38), 14);
                var national = c.NationalDrawFor(ed.id);
                var matches = entry?.fixtures ?? national?.fixtures;
                var rounds = matches?.Select(f => f.roundId).Distinct().ToArray();
                var actions = new List<(string key, string label)>();
                if (rounds != null && rounds.Length > 0)
                {
                    drawRound = Mathf.Clamp(drawRound, 0, rounds.Length - 1); string round = rounds[drawRound];
                    var fixtures = matches.Where(f => f.roundId == round).ToArray();
                    string roundLabel = national == null ? LocalOpen.Label(round) : NationalDraw.Label(round);
                    p.Text(roundLabel + "  ·  " + EntryStatus(ed), new Rect(x, 88, body, 30), 18, true);
                    int perPage = Mathf.Clamp(Mathf.FloorToInt((bottom - 122) / 62), 2, 4);
                    int pages = (fixtures.Length + perPage - 1) / perPage; pairPage = Mathf.Clamp(pairPage, 0, pages - 1);
                    string Name(string id) => string.IsNullOrEmpty(id) ? "Belum ditentukan" : c.AthleteName(id);
                    int line = 0;
                    foreach (var f in fixtures.Skip(pairPage * perPage).Take(perPage))
                    {
                        string score = f.gamePoints != null && f.gamePoints.Length >= 2 ? string.Join("  ", Enumerable.Range(0, f.gamePoints.Length / 2).Select(i => f.gamePoints[2*i] + ":" + f.gamePoints[2*i+1])) : "Belum dimainkan";
                        p.Text(Name(f.leftId) + "  /  " + Name(f.rightId) + "\n" + ShortDate(f.scheduledDay) + "  ·  " + score, new Rect(x, 122 + line++ * 62, body, 60), 14);
                    }
                    if (drawRound > 0) actions.Add(("Ronde sebelumnya", "Ronde lalu"));
                    if (drawRound + 1 < rounds.Length) actions.Add(("Ronde berikut", "Ronde berikut"));
                    if (pages > 1) actions.Add(("Pasangan berikut", $"Pasangan {pairPage + 1}/{pages}"));
                    if (c.PendingMatchId != null && fixtures.Any(f => f.matchId == c.PendingMatchId))
                    { string play = string.IsNullOrEmpty(c.matchSnapshot) ? "Main laga" : "Lanjut laga"; actions.Add((play, play)); }
                }
                else
                {
                    var request = c.NationalEntryFor(ed.id);
                    string condition = request != null ? "Didaftarkan: " + ShortDate(request.requestedDay)
                        : ed.kind == CareerCalendar.NationalKind ? c.EntryProblem(ed) ?? "Lisensi kualifikasi nasional aktif."
                        : ed.kind == CareerCalendar.LocalKind ? "Terbuka untuk atlet lokal." : "Lihat syarat kompetisi pada agenda edisi.";
                    p.Text(EntryStatus(ed) + "\n" + condition + "\nUndian belum tersedia." + (string.IsNullOrEmpty(menuNotice) ? "" : "\n" + menuNotice), new Rect(x, 94, body, Mathf.Max(68, bottom - 100)), 16);
                    string enter = EntryAction(ed); if (enter != null) actions.Add((enter, enter));
                    if (request?.status == NationalEntry.Requested)
                    {
                        if (c.pendingDeadlineId == ed.id) actions.Add(("Ikuti seleksi", "Ikuti seleksi"));
                        actions.Add(("Tarik pendaftaran", "Tarik pendaftaran"));
                    }
                }
                Footer(actions);
            }
            tournamentKeys = keys.ToArray(); p.Finish();
            void Footer(List<(string key, string label)> actions)
            {
                if (actions.Count == 0) return;
                float cell = (body - 5 * (actions.Count - 1)) / actions.Count;
                for (int i = 0; i < actions.Count; i++) Button(actions[i].key, actions[i].label, new Rect(x + i * (cell + 5), bottom, cell, 48), false, true);
            }
        }
        void TournamentRelease(string action)
        {
            if (!TournamentScreen || Array.IndexOf(tournamentKeys, action) < 0) return;
            var c = ActiveCareer;
            if (action == "Kembali" && detailEdition != null) detailEdition = null;
            else if (action == "Kembali") { OpenUi(GameScreen.CareerSummary); return; }
            else if (action == "Filter status") { statusFilter = (statusFilter + 1) % EntryFilters.Length; firstEdition = 0; }
            else if (action == "Filter jenis")
            {
                var kinds = new[] { (string)null, CareerCalendar.LocalKind }.Concat(c.seasonEditions.Select(e => e.kind).Distinct().Where(k => k != CareerCalendar.LocalKind).OrderBy(k => k, StringComparer.Ordinal)).ToArray();
                kindFilter = kinds[(Array.IndexOf(kinds, kindFilter) + 1) % kinds.Length]; firstEdition = 0;
            }
            else if (action.StartsWith("Edisi:", StringComparison.Ordinal)) { selectedEdition = detailEdition = action.Substring(6); drawRound = pairPage = 0; }
            else if (action == "Agenda berikut" || action == "Agenda sebelumnya") firstEdition += action == "Agenda berikut" ? agendaRows : -agendaRows;
            else if (action == "Ronde berikut" || action == "Ronde sebelumnya") { drawRound += action == "Ronde berikut" ? 1 : -1; pairPage = 0; }
            else if (action == "Pasangan berikut")
            {
                var matches = SavedEntry(detailEdition)?.fixtures ?? c.NationalDrawFor(detailEdition)?.fixtures;
                if (matches == null) return;
                var rounds = matches.Select(f => f.roundId).Distinct().ToArray();
                int perPage = Mathf.Clamp(Mathf.FloorToInt((tournaments.Dp.y - 176) / 62), 2, 4);
                pairPage = (pairPage + 1) % ((matches.Count(f => f.roundId == rounds[drawRound]) + perPage - 1) / perPage);
            }
            else if (action.StartsWith("Daftar ", StringComparison.Ordinal) || action.StartsWith("Konfirmasi ", StringComparison.Ordinal))
            {
                string id = detailEdition ?? registrationEdition;
                if (action == EntryAction(c.EditionFor(id)) && CareerAction(() => ChangeCareer(next => next.RequestEntry(id))))
                { detailEdition = null; OpenUi(GameScreen.CareerSummary); }
            }
            else if (action == "Ikuti seleksi" && detailEdition != null)
            {
                string id = detailEdition;
                if (CareerAction(() => ChangeCareer(next => next.PublishNationalSelection(id)))) drawRound = pairPage = 0;
            }
            else if (action == "Tarik pendaftaran" && detailEdition != null)
            {
                string id = detailEdition;
                CareerAction(() => ChangeCareer(next => next.WithdrawNational(id)));
            }
            else { if (action.StartsWith("Tab", StringComparison.Ordinal)) detailEdition = null; ActOnCareer(action); }
            SyncTournaments(true);
        }
        void DragTournament(int id, Vector2 point)
        {
            if (!TournamentScreen || id != menuFinger || menuAction?.StartsWith("Edisi:", StringComparison.Ordinal) != true) return;
            float delta = (careerSlotDragY - point.y) * uiScale * tournaments.Dp.y / Mathf.Max(1, Screen.safeArea.height);
            if (Mathf.Abs(delta) > 8) careerSlotDragged = true;
            int next = Mathf.Clamp(dragOffset + Mathf.RoundToInt(delta / 56), 0, maxOffset);
            if (careerSlotDragged && next != firstEdition) { firstEdition = next; PaintTournaments(); }
        }
    }
}
