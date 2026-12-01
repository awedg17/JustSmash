using System;
using System.Collections.Generic;
using UnityEngine;

namespace JustSmash
{
    public sealed partial class CourtPrototype
    {
        CareerPresenter standings;
        Career standingSource;
        string[] standingActions = Array.Empty<string>();
        bool standingDetail, topTen;
        int listPage, pointPage, lastStandingPage;
        bool StandingsScreen => HasSeason && screen == GameScreen.CareerRanking && !testerOpen;

        void SyncStandings(bool force = false)
        {
            if (!StandingsScreen)
            {
                if (standings != null && standings.gameObject.activeSelf) standings.gameObject.SetActive(false);
                return;
            }
            if (standings == null)
            {
                var asset = Resources.Load<GameObject>("JustSmash/Standings");
                if (asset == null || !asset.TryGetComponent<CareerPresenter>(out var prefab)) throw new InvalidOperationException("Prefab peringkat tidak terpasang.");
                standings = Instantiate(prefab, transform, false); standings.Bind(StandingRelease);
            }
            if (standingSource?.v2Id != ActiveCareer.v2Id)
            { standingDetail = topTen = false; listPage = pointPage = 0; }
            if (!standings.gameObject.activeSelf) { standings.gameObject.SetActive(true); force = true; }
            bool reshape = standings.ViewChanged(force);
            if (!force && !reshape && standingSource == ActiveCareer) return;
            if (reshape && menuFinger != -1) CancelMenuPress();
            standingSource = ActiveCareer; PaintStandings();
        }
        Rect StandingBounds(string key)
        {
            SyncStandings(); return MatchHudLayout.ToInputRect(standings.Bounds(key), Screen.safeArea, uiScale);
        }
        void StandingRelease(string key)
        {
            if (!StandingsScreen || Array.IndexOf(standingActions, key) < 0) return;
            if (key == "Rincian poin") { standingDetail = true; pointPage = 0; }
            else if (key == "Kembali" && standingDetail) standingDetail = false;
            else if (key == "Top 10" || key == "Sekitar pemain") { topTen = !topTen; listPage = 0; }
            else if (key == "Halaman berikut" || key == "Halaman sebelumnya")
            {
                int step = key == "Halaman berikut" ? 1 : -1;
                if (standingDetail) pointPage = Mathf.Clamp(pointPage + step, 0, lastStandingPage);
                else listPage = Mathf.Clamp(listPage + step, 0, lastStandingPage);
            }
            else { standingDetail = false; ActOnCareer(key); }
            SyncStandings(true);
        }
        void PaintStandings()
        {
            var c = ActiveCareer; var p = standings; p.Begin(); var keys = new List<string>();
            void Button(string key, string text, Rect rect, bool active = false)
            { keys.Add(key); p.Action(key, text, rect, active, true); }
            float w = p.Dp.x, h = p.Dp.y, rail = Mathf.Max(90, 77 * p.FontScale), x = rail + 18, body = w - x - 14, footY = h - 54;
            for (int i = 0; i < RailKeys.Length; i++) Button(RailKeys[i], CareerLabel(RailKeys[i]), new Rect(6, 58 + i * 55, rail, 48), i == 3);
            Button("Kembali", "Kembali", new Rect(w - 100, 4, 92, 48));
            p.Text(standingDetail ? "Rincian poin" : "Peringkat", new Rect(12, 3, w - 126, 46), 23, true);
            var table = c.PublishedLocalStandings; var me = c.PublishedLocalPlayer;
            p.Text("Local Open  ·  Publikasi " + ShortDate(c.RankingSnapshotDay) + " " + CareerCalendar.Epoch.AddDays(c.RankingSnapshotDay).Year, new Rect(x, 52, body, 28), 16, true);
            string position = me == null ? "Belum berperingkat" : $"#{me.rank}  ·  {me.points} poin";
            p.Text(c.Name + "  ·  " + position, new Rect(x, 80, body, 30), 18, true);
            p.Text(CareerRequirementLabel, new Rect(x, 110, body, 32), 14);
            float top = 148, row = Mathf.Max(27, 22 * p.FontScale), pageBottom = footY - 8;
            int perPage = Mathf.Max(1, Mathf.FloorToInt((pageBottom - top) / row));
            int count = standingDetail ? me?.counted.Length ?? 0 : Mathf.Min(topTen ? 10 : 7, table.Length);
            int start = standingDetail || topTen ? 0 : Mathf.Clamp((me?.rank ?? 1) - 4, 0, table.Length - count);
            lastStandingPage = Mathf.Max(0, (count - 1) / perPage);
            int page = Mathf.Clamp(standingDetail ? pointPage : listPage, 0, lastStandingPage);
            if (standingDetail) pointPage = page; else listPage = page;
            int offset = page * perPage;
            if (count == 0) p.Text(standingDetail ? "Belum ada hasil yang dihitung." : "Publikasi berikut: " + SeasonDate(c.RankingSnapshotDay + 7), new Rect(x, top, body, 50), 16);
            for (int i = 0; i < Mathf.Min(count - offset, perPage); i++)
            {
                var box = new Rect(x, top + i * row, body, row);
                if (standingDetail)
                {
                    var result = me.counted[offset + i];
                    string place = result.finalPlacement == "W" ? "Juara" : result.finalPlacement == "F" ? "Finalis" : LocalOpen.Label(result.finalPlacement);
                    p.Text($"{ShortDate(result.resultDay)}  ·  Local Open  ·  {place}  ·  {result.points} poin", box, 16);
                }
                else
                {
                    var entry = table[start + offset + i];
                    p.Text($"#{entry.rank}   {entry.name}", new Rect(x, box.y, body * .65f, row), 16);
                    p.Text($"{entry.points} poin", new Rect(x + body * .65f, box.y, body * .35f, row), 16);
                }
            }
            var footer = new List<(string key, string label)>();
            if (!standingDetail)
            {
                if (count > 0) footer.Add(topTen ? ("Sekitar pemain", "Sekitar pemain") : ("Top 10", "Top 10"));
                if (me != null) footer.Add(("Rincian poin", "Rincian poin")); footer.Add(("Arsip", "Arsip"));
            }
            if (page > 0) footer.Add(("Halaman sebelumnya", "Sebelumnya"));
            if (page < lastStandingPage) footer.Add(("Halaman berikut", "Berikutnya"));
            if (footer.Count > 0)
            {
                float cell = (body - (footer.Count - 1) * 5) / footer.Count;
                for (int i = 0; i < footer.Count; i++) Button(footer[i].key, footer[i].label, new Rect(x + i * (cell + 5), footY, cell, 48));
            }
            standingActions = keys.ToArray(); p.Finish();
        }
    }
}
