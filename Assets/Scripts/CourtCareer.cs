using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace JustSmash
{
    public sealed partial class CourtPrototype
    {
        public Career ActiveCareer { get; private set; }
        internal enum CareerSaveState { None, PendingFailed, CommitFailed, Saved }
        internal CareerSaveState CareerSaveStatus { get; private set; }
        string careerMatchId, careerOpponent, careerEvent, careerRound;
        int careerSlot, careerAthlete, careerStart;
        bool careerResultSaved, careerExitSaveFailed;
        int careerSlotOffset;
        CareerTimeAdvance calendarJob = new CareerTimeAdvance();
        internal CalendarRunState CareerTimeStatus => calendarJob.State;
        bool HasSeason => ActiveCareer?.seasonEditions?.Length > 0 && ActiveCareer.v2Id != null;
        void TickCareerCalendar()
        {
            if (!calendarJob.Busy) return;
            if (screen != GameScreen.CareerSummary || !HasSeason) calendarJob.RequestStop();
            calendarJob.Tick(ActiveCareer, Time.unscaledTimeAsDouble, saved => ActiveCareer = saved);
            if (calendarJob.State == CalendarRunState.SaveFailed)
            {
                menuNotice = "Tanggal belum tersimpan. Pilih Ulangi simpan tanggal.";
                Debug.LogWarning("[career] " + calendarJob.LastError.GetType().Name + ": " + calendarJob.LastError.Message);
            }
        }
        string careerSlotNameDraft;
        Career careerSlotDeleteTarget;
        static string SlotDisplayName(Career slot) => string.IsNullOrEmpty(slot.slotName) ? slot.Name : slot.slotName;
        readonly Dictionary<string, string> careerSlotNames = new Dictionary<string, string>();
        int careerSlotDragStart;
        float careerSlotDragY;
        bool careerSlotDragged;
        int MaxCareerSlotOffset => Mathf.Max(0, careerV2Ids.Length - 1);
        string[] careerV2Ids = Array.Empty<string>();
        Career[] careerSlots;
        bool[] badCareerSlots;
        AvatarAppearance draftAppearance = new AvatarAppearance(), editedAppearance;
        GameScreen appearanceReturn;
        bool previewBack, previewCloseUp;
        static readonly string[] AppearanceActions = {
            "Warna kulit", "Gaya rambut", "Ikat kepala", "Model kaus", "Warna kaus", "Warna celana", "Warna sepatu", "Warna rambut",
            "Warna frame", "Warna grip", "Warna senar", "Putar", "Lihat wajah", "Simpan penampilan", "Kembali"
        };
        bool CareerMenu => screen == GameScreen.CareerSlots || screen == GameScreen.CareerCreate
            || screen == GameScreen.CareerSummary || screen == GameScreen.CareerCalendar
            || screen == GameScreen.CareerAthlete || screen == GameScreen.CareerRanking || screen == GameScreen.CareerArchive
            || screen == GameScreen.CareerAppearance;
        static int AppearanceSwatchCount(string action) => action switch
        {
            "Warna kulit" => AvatarAppearance.FaceTones.Length,
            "Warna kaus" => AvatarAppearance.Palette.Length,
            "Warna celana" => AvatarAppearance.Dark.Length,
            "Warna sepatu" => AvatarAppearance.Palette.Length,
            "Warna rambut" => AvatarAppearance.Dark.Length,
            "Warna frame" => AvatarAppearance.Palette.Length,
            "Warna grip" => AvatarAppearance.Dark.Length,
            "Warna senar" => AvatarAppearance.Palette.Length,
            _ => 0
        };
        Color[] AppearanceSwatches(string action, out int active)
        {
            active = -1;
            var a = editedAppearance; if (a == null) return null;
            switch (action)
            {
                case "Warna kulit": active = a.SkinToneId; return AvatarAppearance.FaceTones;
                case "Warna kaus": active = a.jerseyColorId; return AvatarAppearance.Palette;
                case "Warna celana": active = a.pantsId; return AvatarAppearance.Dark;
                case "Warna sepatu": active = a.shoeColorId; return AvatarAppearance.Palette;
                case "Warna rambut": active = a.hairColorId; return AvatarAppearance.Dark;
                case "Warna frame": active = a.racketColorId; return AvatarAppearance.Palette;
                case "Warna grip": active = a.gripColorId; return AvatarAppearance.Dark;
                case "Warna senar": active = a.stringColorId; return AvatarAppearance.Palette;
                default: return null;
            }
        }
        void ApplyAppearanceSwatch(string action, int swatch)
        {
            var a = editedAppearance;
            switch (action)
            {
                case "Warna kulit": a.faceId = swatch; break;
                case "Warna kaus": a.jerseyColorId = swatch; break;
                case "Warna celana": a.pantsId = swatch; break;
                case "Warna sepatu": a.shoeColorId = swatch; break;
                case "Warna rambut": a.hairColorId = swatch; break;
                case "Warna frame": a.racketColorId = swatch; break;
                case "Warna grip": a.gripColorId = swatch; break;
                case "Warna senar": a.stringColorId = swatch; break;
            }
            PoseCareerPreview();
        }
        static Rect CareerHubPanel(float w, float h) => new Rect(w * .60f, 108, w * .40f - 44, h - 152);

        void PoseCareerHub()
        {
            SetShuttleVisible(false);
            player.SetPositionAndRotation(new Vector3(0, 0, -4.7f), Quaternion.Euler(0, 180, 0));
            playerVisual.ApplyAppearance(ActiveCareer.appearance);
            playerVisual.Present("Menu", 1, Vector3.zero, Vector3.zero, 0, 0);
            view.fieldOfView = 39;
            view.transform.SetPositionAndRotation(player.position + new Vector3(0, 1.05f, -4.3f), Quaternion.identity);
        }

        void PoseCareerPreview()
        {
            player.SetPositionAndRotation(new Vector3(1.1f, 0, -4.7f), Quaternion.Euler(0, previewBack ? 0 : 180, 0));
            playerVisual.Present("Menu", 1, Vector3.zero, Vector3.zero, 0, 0);
            playerVisual.ApplyAppearance(editedAppearance);
            view.fieldOfView = previewCloseUp ? 28 : 39;
            float distance = previewCloseUp ? 1.65f : 3.7f;
            // Raise only the portrait camera so the crown clears the Back button.
            Vector3 center = player.position + Vector3.up * (previewCloseUp ? 1.66f : 1.02f);
            Vector3 target = center - Vector3.right * (distance * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f) * view.aspect * .57f);
            view.transform.SetPositionAndRotation(target - Vector3.forward * distance, Quaternion.identity);
        }
        void EditAppearance(string action)
        {
            if (action == "Kembali" || action == "Simpan penampilan")
            {
                if (action == "Simpan penampilan")
                {
                    if (appearanceReturn == GameScreen.CareerCreate) draftAppearance = editedAppearance.Copy();
                    else if (!CareerAction(() => ChangeCareer(next => next.appearance = editedAppearance.Copy()))) return;
                }
                playerVisual.ApplyAppearance(null); OpenUi(appearanceReturn); return;
            }
            var a = editedAppearance;
            switch (action)
            {
                case "Warna kulit": a.faceId = (a.SkinToneId + 1) % AvatarAppearance.FaceTones.Length; break;
                case "Gaya rambut": a.hairMeshId = (a.hairMeshId + 1) % AvatarAppearance.HairMeshes.Length; break;
                case "Ikat kepala": a.hairStyleId = (a.HeadbandId + 1) % AvatarAppearance.Headbands.Length; break;
                case "Model kaus": a.jerseyStyleId = (a.jerseyStyleId + 1) % AvatarAppearance.Styles.Length; break;
                case "Warna kaus": a.jerseyColorId = (a.jerseyColorId + 1) % AvatarAppearance.Palette.Length; break;
                case "Warna celana": a.pantsId = (a.pantsId + 1) % AvatarAppearance.Dark.Length; break;
                case "Warna sepatu": a.shoeColorId = (a.shoeColorId + 1) % AvatarAppearance.Palette.Length; break;
                case "Warna rambut": a.hairColorId = (a.hairColorId + 1) % AvatarAppearance.Dark.Length; break;
                case "Warna frame": a.racketColorId = (a.racketColorId + 1) % AvatarAppearance.Palette.Length; break;
                case "Warna grip": a.gripColorId = (a.gripColorId + 1) % AvatarAppearance.Dark.Length; break;
                case "Warna senar": a.stringColorId = (a.stringColorId + 1) % AvatarAppearance.Palette.Length; break;
                case "Putar": previewBack = !previewBack; break;
                case "Lihat wajah": previewCloseUp = !previewCloseUp; break;
            }
            PoseCareerPreview();
        }
        void OpenCareerSlots()
        {
            if (calendarJob.Busy) { calendarJob.RequestStop(); return; }
            calendarJob = new CareerTimeAdvance();
            careerSlotDeleteTarget = null; careerSlotNameDraft = null;
            careerSlotNames.Clear();
            ActiveCareer = null; careerSlots = new Career[2]; badCareerSlots = new bool[2];
            OpenUi(GameScreen.CareerSlots);
            string firstNotice = null;
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                if (!CareerAction(() => careerSlots[index] = CareerStore.Load(index + 1)))
                {
                    badCareerSlots[i] = true;
                    firstNotice ??= menuNotice;
                }
            }
            if (!CareerAction(() => careerV2Ids = CareerStore.ListV2()))
            {
                careerV2Ids = Array.Empty<string>();
                firstNotice ??= menuNotice;
            }
            careerSlotOffset = Mathf.Clamp(careerSlotOffset, 0, MaxCareerSlotOffset);
            menuNotice = firstNotice;
        }
        bool CareerAction(Action action)
        {
            try { action(); menuNotice = null; return true; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidOperationException)
            {
                menuNotice = "Karier: " + (e is IOException || e is UnauthorizedAccessException ? "penyimpanan tidak dapat diakses. Coba lagi." : e.Message);
                Debug.LogWarning("[career] " + e.GetType().Name + ": " + e.Message);
                return false;
            }
        }
        void ChangeCareer(Action<Career> apply)
        {
            var next = JsonUtility.FromJson<Career>(JsonUtility.ToJson(ActiveCareer));
            next.v2Id = ActiveCareer.v2Id;
            apply(next);
            if (next.v2Id == null) CareerStore.Save(next);
            else CareerStore.SaveV2(next.v2Id, next);
            ActiveCareer = next;
        }
        void StartCareerMatch(bool resume)
        {
            var career = ActiveCareer;
            if (career?.PendingMatchId == null) return;
            if (ShowMatchResult || Match == null) SetStaminaStat(career.stamina);
            ConfigureDiscipline(false); Difficulty = "Normal";
            if (resume) { RestoreMatch(career.matchSnapshot); EnterGameScreen(false); }
            else
            {
                if (career.PendingMatchSeed > 0) ConfigureOpponent("Normal", career.PendingMatchSeed);
                BeginExhibition();
            }
            playerVisual.ApplyAppearance(career.appearance);
            careerExitSaveFailed = false;
            careerMatchId = career.PendingMatchId; careerOpponent = career.Opponent; careerEvent = career.Event; careerRound = career.RoundLabel; careerResultSaved = false;
            CareerSaveStatus = CareerSaveState.None;
        }
        void RecordCareerResult()
        {
            if (careerMatchId == null || careerResultSaved || !ShowMatchResult) return;
            string result = null;
            if (!CareerAction(() => result = CareerStore.StageResult(ActiveCareer, CaptureMatch())))
            {
                CareerSaveStatus = CareerSaveState.PendingFailed;
                menuNotice = "Hasil belum tersimpan (gagal menulis .pending). " + menuNotice;
                return;
            }
            if (!CareerAction(() => ChangeCareer(next => next.CompleteMatch(careerMatchId, result))))
            {
                CareerSaveStatus = CareerSaveState.CommitFailed;
                menuNotice = "Hasil belum tersimpan (gagal menerapkan ke slot). " + menuNotice;
                return;
            }
            careerResultSaved = true;
            failedSaveMatch = null; failedSaveNotice = null;
            CareerSaveStatus = CareerSaveState.Saved;
        }
        string CommittedResultLine
        {
            get
            {
                if (!careerResultSaved || careerMatchId == null || ActiveCareer == null) return string.Empty;
                var result = ActiveCareer.history.FindLast(r => r.id == careerMatchId);
                if (result == null) return string.Empty;
                string line = result.RoundLabel;
                if (result.sp > 0) line += $" · +{result.sp} SP";
                if (result.rankingPoints > 0) line += $" · {result.rankingPoints} poin";
                if (result.prize > 0) line += $" · {result.prize} hadiah";
                if (!ActiveCareer.HasNationalOrigin && result == ActiveCareer.NationalAccessResult) line += " · " + NationalLicence + " terbuka";
                return line;
            }
        }
        void LeaveCareerMatch()
        {
            if (Match == null || reviewAvailable || finalPointPending || replaying) return;
            if (!careerResultSaved && Match.Winner < 0 && !CareerAction(() => ChangeCareer(next => next.matchSnapshot = CaptureMatch())))
            {
                careerExitSaveFailed = true;
                menuNotice = "Pertandingan belum tersimpan. " + menuNotice;
                return;
            }
            careerExitSaveFailed = false;
            if (Match.Winner >= 0 && !careerResultSaved) return;
            careerMatchId = careerOpponent = careerEvent = careerRound = null; CareerSaveStatus = CareerSaveState.None;
            FinishUiAction("Menu"); SetStaminaStat(70); OpenUi(HasSeason ? GameScreen.CareerSummary : GameScreen.CareerCalendar);
        }
        string[] CareerActions()
        {
            if (screen == GameScreen.CareerSlots)
            {
                if (ActiveCareer != null)
                {
                    if (careerSlotDeleteTarget != null) return new[] { "Konfirmasi hapus", "Kembali" };
                    if (careerSlotNameDraft != null) return new[] { "Simpan nama", "Kembali" };
                    return new[] { "Ubah nama slot", "Hapus slot", "Kembali" };
                }
                var slots = new List<string>();
                int first = careerSlotOffset;
                for (int i = first; i < Mathf.Min(first + 3, careerV2Ids.Length + 2); i++)
                {
                    slots.Add($"Slot {i + 1}");
                    if (i >= 2) slots.Add($"Opsi slot {i + 1}");
                }
                slots.Add("Tambah slot");
                slots.Add("Kembali");
                return slots.ToArray();
            }
            if (screen == GameScreen.CareerAppearance) return AppearanceActions;

            if (screen == GameScreen.CareerCreate) return new[] { "Atlet", "Titik awal", "Ubah Penampilan", "Buat Atlet", "Kembali" };
            var actions = new List<string> { "TabRingkasan", "TabKalender", "TabAtlet", "TabPeringkat", "Kembali" };
            if (screen == GameScreen.CareerArchive) return actions.ToArray();
            if (screen == GameScreen.CareerRanking) { actions.Add("Arsip"); return actions.ToArray(); }
            if (screen == GameScreen.CareerSummary)
            {
                if (HasSeason && !string.IsNullOrEmpty(ActiveCareer.pendingDeadlineId))
                {
                    var due = ActiveCareer.EditionFor(ActiveCareer.pendingDeadlineId);
                    if (due != null && ActiveCareer.NationalEntryFor(due.id)?.status == NationalEntry.Requested)
                    {
                        actions.Add("Lihat pendaftaran");
                        return actions.ToArray();
                    }
                    var enter = EntryAction(due);
                    if (enter != null) actions.Add(enter);
                    actions.Add("Lewati pendaftaran");
                    return actions.ToArray();
                }
                else if (ActiveCareer.PendingMatchId != null) actions.Add(string.IsNullOrEmpty(ActiveCareer.matchSnapshot) ? "Main laga" : "Lanjut laga");
                else if (HasSeason)
                {
                    if (calendarJob.Busy)
                    {
                        if (CareerTimeStatus == CalendarRunState.Running) actions.Add("Hentikan");
                    }
                    else if (CareerTimeStatus == CalendarRunState.SaveFailed) actions.Add("Ulangi simpan tanggal");
                    else
                    {
                        if (ActiveCareer.NextEntryId != null) actions.Add("Buka kalender");
                        actions.Add("Lanjutkan simulasi");
                    }
                    return actions.ToArray();
                }
                else actions.Add("Buka kalender");
                actions.Add("Ubah Penampilan");
                return actions.ToArray();
            }
            if (screen == GameScreen.CareerAthlete)
            {
                actions.Add("Latihan atlet");
                if (ActiveCareer.skillPoints >= 3 && ActiveCareer.stamina < 100) actions.Add("Tambah stamina");
                if (ActiveCareer.skillPoints >= 3 && ActiveCareer.technique < 100) actions.Add("Tambah teknik");
                actions.Add("Ubah Penampilan");
                return actions.ToArray();
            }
            if (ActiveCareer.PendingMatchId != null) actions.Add(string.IsNullOrEmpty(ActiveCareer.matchSnapshot) ? "Main laga" : "Lanjut laga");
            else if (HasSeason)
            {
                var enter = EntryAction(ActiveCareer.EditionFor(ActiveCareer.NextEntryId));
                if (enter != null) actions.Add(enter);
                if (ActiveCareer.ActiveEntryId != null) actions.Add("TabRingkasanEntry");
                if (string.IsNullOrEmpty(ActiveCareer.pendingDeadlineId)) actions.Add("Simulasi 7 hari");
            }
            else
            {
                for (int i = 0; i <= ActiveCareer.unlocked; i++) actions.Add(Career.Events[i]);
                actions.Add("Latihan atlet");
                if (ActiveCareer.skillPoints >= 3 && ActiveCareer.stamina < 100) actions.Add("Tambah stamina");
            }
            actions.Add("Ubah Penampilan"); actions.Add("Arsip");
            if (ActiveCareer.v2Id == null) actions.Add("Impor ke slot baru");

            return actions.ToArray();
        }
        void ActOnCareer(string action)
        {
            if (calendarJob.Busy)
            {
                calendarJob.RequestStop();
                if (calendarJob.Busy || action == "Hentikan" || action == "Kembali") return;
            }
            if (HasSeason && action == "Ulangi simpan tanggal" && screen == GameScreen.CareerSummary)
            { menuNotice = null; calendarJob.Retry(ActiveCareer, Time.unscaledTimeAsDouble); return; }
            if (HasSeason && action == "Simulasi 7 hari" && screen == GameScreen.CareerCalendar)
            {
                if (CareerAction(() => calendarJob.Start(ActiveCareer, ActiveCareer.day + 7, Time.unscaledTimeAsDouble))) OpenUi(GameScreen.CareerSummary);
                return;
            }
            if (HasSeason && (action.StartsWith("Daftar ", StringComparison.Ordinal) || action.StartsWith("Konfirmasi ", StringComparison.Ordinal)) &&
                screen != GameScreen.CareerSlots)
            {
                var edition = ActiveCareer.EditionFor(ActiveCareer.NextEntryId);
                if (action == EntryAction(edition) && CareerAction(() => ChangeCareer(c => c.RequestEntry(edition.id)))) OpenUi(GameScreen.CareerSummary);
                return;
            }
            if (action == "TabRingkasanEntry") { OpenUi(GameScreen.CareerSummary); return; }
            if (HasSeason && screen == GameScreen.CareerSummary)
            {
                if (action == "Lihat pendaftaran" && ActiveCareer.NationalEntryFor(ActiveCareer.pendingDeadlineId)?.status == NationalEntry.Requested)
                {
                    OpenUi(GameScreen.CareerCalendar); SyncTournaments();
                    selectedEdition = detailEdition = ActiveCareer.pendingDeadlineId; drawRound = pairPage = 0;
                    SyncTournaments(true); return;
                }
                if (action == "Lewati pendaftaran")
                { CareerAction(() => ActiveCareer = CareerStore.SkipV2Deadline(ActiveCareer.v2Id, ActiveCareer, ActiveCareer.pendingDeadlineId)); return; }
                if (action == "Lanjutkan simulasi" && ActiveCareer.PendingMatchId == null && string.IsNullOrEmpty(ActiveCareer.pendingDeadlineId))
                {
                    int agenda = ActiveCareer.NextAgendaDay;
                    int target = CareerTimeStatus == CalendarRunState.Stopped && calendarJob.HasTarget(ActiveCareer) ? calendarJob.Target : agenda;
                    if (target > ActiveCareer.day) CareerAction(() => calendarJob.Start(ActiveCareer, target, Time.unscaledTimeAsDouble));
                    else menuNotice = "Tidak ada agenda berikutnya. Pilih rentang di Turnamen.";
                    return;
                }
            }
            if (screen == GameScreen.CareerAppearance) { EditAppearance(action); return; }
            if (screen == GameScreen.CareerSlots && ActiveCareer != null)
            {
                if (action == "Kembali")
                {
                    if (careerSlotDeleteTarget == null && careerSlotNameDraft == null) OpenCareerSlots();
                    else { careerSlotDeleteTarget = null; careerSlotNameDraft = null; menuNotice = null; }
                }
                else if (action == "Hapus slot") careerSlotDeleteTarget = ActiveCareer;
                else if (action == "Ubah nama slot") careerSlotNameDraft = SlotDisplayName(ActiveCareer);
                else if (action == "Konfirmasi hapus" && careerSlotDeleteTarget == ActiveCareer && CareerAction(() => CareerStore.DeleteV2(careerSlotDeleteTarget))) OpenCareerSlots();
                else if (action == "Simpan nama" && careerSlotNameDraft != null && CareerAction(() => ChangeCareer(next => next.RenameSlot(careerSlotNameDraft)))) OpenCareerSlots();
                return;
            }
            if (action == "TabRingkasan") { OpenUi(GameScreen.CareerSummary); return; }
            if (action == "TabKalender" || action == "Buka kalender") { OpenUi(GameScreen.CareerCalendar); return; }
            if (action == "TabAtlet") { OpenUi(GameScreen.CareerAthlete); return; }
            if (action == "TabPeringkat") { OpenUi(GameScreen.CareerRanking); return; }
            if (action == "Arsip") { OpenUi(GameScreen.CareerArchive); return; }
            if (action == "Impor ke slot baru")
            {
                if (ActiveCareer != null && ActiveCareer.v2Id == null)
                    CareerAction(() => ActiveCareer = CareerStore.LoadV2(CareerStore.ImportLegacy(ActiveCareer.slot)));
                return;
            }
            if (action == "Ubah Penampilan")
            {
                appearanceReturn = screen; editedAppearance = (ActiveCareer?.appearance ?? draftAppearance).Copy(); previewBack = false; previewCloseUp = false;
                OpenUi(GameScreen.CareerAppearance); SetShuttleVisible(false); PoseCareerPreview(); return;
            }
            if (action == "Kembali")
            {
                if (screen == GameScreen.CareerSlots) OpenUi(GameScreen.Home);
                else if (screen == GameScreen.CareerArchive) OpenUi(GameScreen.CareerRanking);
                else if (screen == GameScreen.CareerRanking || screen == GameScreen.CareerAthlete) OpenUi(GameScreen.CareerSummary);
                else if (screen == GameScreen.CareerSummary && !HasSeason) OpenUi(GameScreen.CareerCalendar);
                else OpenCareerSlots();
                return;
            }
            if (screen == GameScreen.CareerSlots)
            {
                careerAthlete = careerStart = 0; draftAppearance = new AvatarAppearance();
                if (action == "Tambah slot") { careerSlot = 0; OpenUi(GameScreen.CareerCreate); return; }
                if (action.StartsWith("Opsi slot ", StringComparison.Ordinal))
                {
                    if (int.TryParse(action.Substring("Opsi slot ".Length), out int n) && n >= 3 && n - 3 < careerV2Ids.Length)
                        CareerAction(() => ActiveCareer = CareerStore.LoadV2(careerV2Ids[n - 3]));
                    return;
                }
                if (!action.StartsWith("Slot ", StringComparison.Ordinal) || !int.TryParse(action.Substring(5), out careerSlot) || careerSlot < 1 || careerSlot > careerV2Ids.Length + 2) return;
                if (careerSlot >= 3)
                {
                    if (CareerAction(() => ActiveCareer = CareerStore.LoadV2(careerV2Ids[careerSlot - 3]))) OpenUi(HasSeason ? GameScreen.CareerSummary : GameScreen.CareerCalendar);
                    return;
                }
                if (badCareerSlots[careerSlot - 1]) { OpenCareerSlots(); return; }
                ActiveCareer = careerSlots[careerSlot - 1]; careerAthlete = careerStart = 0; draftAppearance = new AvatarAppearance();
                OpenUi(ActiveCareer == null ? GameScreen.CareerCreate : GameScreen.CareerCalendar); return;
            }
            if (screen == GameScreen.CareerCreate)
            {
                if (action == "Atlet") careerAthlete = (careerAthlete + 1) % Career.Athletes.Length;
                else if (action == "Titik awal") careerStart = (careerStart + 1) % Career.StartCount(careerSlot == 0);
                else if (action == "Buat Atlet" && CareerAction(() =>
                {
                    if (careerSlot == 0)
                    {
                        ActiveCareer = CareerStore.LoadV2(CareerStore.CreateV2(careerAthlete, careerStart, draftAppearance.Copy()));
                        return;
                    }
                    var next = new Career { slot = careerSlot, athlete = careerAthlete, start = careerStart, appearance = draftAppearance.Copy() };
                    CareerStore.Save(next); ActiveCareer = next;
                })) OpenUi(HasSeason ? GameScreen.CareerSummary : GameScreen.CareerCalendar);
                return;
            }
            CareerAction(() =>
            {
                if (action == "Main laga" || action == "Lanjut laga") StartCareerMatch(action == "Lanjut laga");
                else ChangeCareer(c =>
                {
                    if (action == "Latihan atlet") c.Train();
                    else if (action == "Tambah stamina") c.Upgrade(true);
                    else if (action == "Tambah teknik") c.Upgrade(false);
                    else c.Register(Array.IndexOf(Career.Events, action));
                });
            });
        }
        string CareerLabel(string action)
        {
            if (action.StartsWith("Opsi slot ", StringComparison.Ordinal)) return "Opsi";
            if (action == "Konfirmasi hapus" && careerSlotDeleteTarget != null) return "Hapus · " + SlotDisplayName(careerSlotDeleteTarget);
            if (action == "TabRingkasan") return "Beranda";
            if (action == "TabRingkasanEntry") return "Lihat agenda";
            if (action == "Buka kalender") return "Pilih turnamen";
            if (action == "TabKalender") return "Turnamen";
            if (action == "TabAtlet") return "Atlet";
            if (action == "TabPeringkat") return "Peringkat";
            if (screen == GameScreen.CareerAppearance)
            {
                var a = editedAppearance;
                return action switch
                {
                    "Warna kulit" => "Kulit · " + AvatarAppearance.FaceNames[a.SkinToneId],
                    "Gaya rambut" => "Rambut · " + AvatarAppearance.HairMeshes[a.hairMeshId],
                    "Ikat kepala" => "Ikat kepala · " + AvatarAppearance.Headbands[a.HeadbandId],
                    "Model kaus" => "Model · " + AvatarAppearance.Styles[a.jerseyStyleId],
                    "Warna kaus" => "Kaus · " + AvatarAppearance.Colors[a.jerseyColorId],
                    "Warna celana" => "Celana · " + AvatarAppearance.DarkNames[a.pantsId],
                    "Warna sepatu" => "Sepatu · " + AvatarAppearance.Colors[a.shoeColorId],
                    "Warna rambut" => "Cat · " + AvatarAppearance.DarkNames[a.hairColorId],
                    "Warna frame" => "Frame · " + AvatarAppearance.Colors[a.racketColorId],
                    "Warna grip" => "Grip · " + AvatarAppearance.DarkNames[a.gripColorId],
                    "Warna senar" => "Senar · " + AvatarAppearance.Colors[a.stringColorId],
                    "Putar" => previewBack ? "Lihat depan" : "Lihat belakang",
                    "Lihat wajah" => previewCloseUp ? "Lihat penuh" : "Lihat wajah",
                    _ => action
                };
            }
            if (screen == GameScreen.CareerSlots && action.StartsWith("Slot ", StringComparison.Ordinal))
            {
                if (action != "Slot 1" && action != "Slot 2")
                {
                    if (!int.TryParse(action.Substring(5), out int number)) return action;
                    string id = careerV2Ids[number - 3];
                    if (!careerSlotNames.TryGetValue(id, out string name))
                    {
                        try
                        {
                            var slot = CareerStore.LoadV2(id);
                            name = string.IsNullOrEmpty(slot.slotName) ? slot.Name : slot.slotName;
                        }
                        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
                        { name = "Gagal dibaca"; }
                        careerSlotNames[id] = name;
                    }
                    return action + " · " + name;
                }
                int index = action == "Slot 1" ? 0 : 1;
                return action + " · " + (badCareerSlots[index] ? "Gagal dibaca" : careerSlots[index]?.Name ?? "Kosong");
            }
            if (action == "Atlet") return Career.Athletes[careerAthlete];
            if (action == "Titik awal") return Career.Starts[careerStart];
            return action;
        }
        string CareerRankingLabel
        {
            get
            {
                var c = ActiveCareer;
                if (HasSeason) return c.PublishedLocalPlayer is LocalStanding me ? $"Local Open #{me.rank} · {me.points} poin" : "Local Open · Belum berperingkat";
                var ranks = new List<string> { c.Rank > 0 ? $"Dunia #{c.Rank} ({c.WorldPoints} poin WC)" : "Dunia —" };
                if (c.TierRank(0) > 0) ranks.Add($"Kota #{c.TierRank(0)} ({c.TierPoints(0)} poin)");
                if (c.TierRank(1) > 0) ranks.Add($"Nasional #{c.TierRank(1)} ({c.TierPoints(1)} poin)");
                return $"Hari {c.day + 1}  ·  {string.Join("  ·  ", ranks)}  ·  {c.Titles} gelar  ·  Total {c.Points} poin  ·  Hadiah {c.Prize}" + (c.Rank == 1 ? "  ·  No. 1 dunia" : "");
            }
        }
        const string NationalLicence = "Lisensi kualifikasi nasional";
        string CareerRequirementLabel
        {
            get
            {
                var c = ActiveCareer;
                if (HasSeason) return c.HasNationalOrigin ? NationalLicence + " · Jalur awal"
                    : c.NationalAccessEditionId != null ? NationalLicence + " · Finalis Local Open"
                    : c.NationalAccessOn(c.day) ? NationalLicence + " · 16 besar domestik"
                    : "Capai final Local Open atau 16 besar domestik untuk meraih lisensi kualifikasi nasional.";
                if (c.unlocked == 0) return "Syarat Sirkuit Nasional: Juara Open Kota";
                if (c.unlocked == 1) return "Syarat World Circuit: Juara Sirkuit Nasional";
                return c.Rank == 0 ? "World Circuit terbuka · Main untuk masuk ranking dunia"
                    : c.Rank == 1 ? "Status: Peringkat No. 1 dunia" : "Target: No. 1 dunia di World Circuit";
            }
        }
        static string SeasonDate(int day) => CareerCalendar.Epoch.AddDays(day).ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));
        string SeasonalAgenda(Career c)
        {
            if (CareerTimeStatus == CalendarRunState.Stopping) return "Menghentikan simulasi…";
            if (CareerTimeStatus == CalendarRunState.Running) return "Simulasi sampai " + SeasonDate(calendarJob.Target);
            if (CareerTimeStatus == CalendarRunState.SaveFailed) return "Gagal menyimpan tanggal";
            if (CareerTimeStatus == CalendarRunState.Stopped && calendarJob.HasTarget(c)) return "Simulasi berhenti · target " + SeasonDate(calendarJob.Target);
            var edition = c.EditionFor(!string.IsNullOrEmpty(c.pendingDeadlineId) ? c.pendingDeadlineId : c.ActiveEntryId ?? c.NextEntryId);
            if (edition != null && c.NationalEntryFor(edition.id)?.status == NationalEntry.Requested) return edition.kind + " · Menunggu seleksi";
            if (!string.IsNullOrEmpty(c.pendingDeadlineId)) return "Batas pendaftaran · " + edition?.kind;
            if (edition != null && c.NationalDrawFor(edition.id)?.NextSlot(c.LocalAthleteId) is LocalOpen.Fixture national)
                return edition.kind + " · " + NationalDraw.Label(national.roundId) + " pada " + SeasonDate(national.scheduledDay);
            if (edition == null) return c.NextAgendaDay > c.day ? "Agenda berikut · " + SeasonDate(c.NextAgendaDay) : "Tidak ada agenda berikutnya";
            if (c.ActiveEntryId == null) return edition.kind + " · Pendaftaran sampai " + SeasonDate(edition.entryCloseDay);
            var entry = c.localOpens.Find(x => x.eventInstanceId == c.ActiveEntryId);
            return entry.status == LocalOpen.Requested ? edition.kind + " · Menunggu konfirmasi " + SeasonDate(edition.entryCloseDay)
                : edition.kind + " · Diterima · " + c.RoundLabel + " pada " + SeasonDate(c.NextAgendaDay);
        }
        void DrawCareer(float w, float h)
        {
            if (screen == GameScreen.CareerAppearance)
            {
                PanelUi(new Rect(24, 24, 672, h - 48));
                GUI.Label(new Rect(44, 42, 620, 64), "Ubah penampilan", titleStyle);
                return;
            }
            float pw = w - 48;
            PanelUi(new Rect(24, 24, pw, screen == GameScreen.CareerSummary ? 72 : h - 48));
            string title = screen == GameScreen.CareerSlots ? "Karier Tunggal"
                : screen == GameScreen.CareerCreate ? "Buat atlet"
                : screen == GameScreen.CareerSummary ? $"{ActiveCareer?.Name} · Ringkasan"
                : screen == GameScreen.CareerAthlete ? $"{ActiveCareer?.Name} · Atlet"
                : screen == GameScreen.CareerRanking ? $"{ActiveCareer?.Name} · Peringkat"
                : screen == GameScreen.CareerArchive ? $"{ActiveCareer?.Name} · Arsip"
                : $"{ActiveCareer?.Name} · Kalender";
            GUI.Label(new Rect(44, 34, pw - 240, 56), title, titleStyle);
            if (ActiveCareer == null) return;
            var c = ActiveCareer;
            if (careerSlotDeleteTarget != null)
            {
                GUI.Label(new Rect(226, 140, w - 270, 44), "Hapus slot: " + SlotDisplayName(careerSlotDeleteTarget) + "?", bodyStyle);
                return;
            }
            if (careerSlotNameDraft != null)
            {
                GUI.Label(new Rect(226, 140, 420, 40), "Nama slot", bodyStyle);
                careerSlotNameDraft = GUI.TextField(new Rect(226, 190, 420, 56), careerSlotNameDraft, 32);
                return;
            }
            if (screen == GameScreen.CareerSlots)
            {
                GUI.Label(new Rect(48, 140, w - 96, 64), SlotDisplayName(c), bodyStyle);
                return;
            }
            string nextObjective = c.PendingMatchId != null ? $"{c.Event} · {c.RoundLabel} vs {c.Opponent}"
                : HasSeason ? SeasonalAgenda(c) : $"Belum terdaftar · Pilih {Career.Events[c.unlocked]} di Kalender untuk bertanding atau Latihan atlet";
            if (screen == GameScreen.CareerSummary)
            {
                if (HasSeason) nextObjective = SeasonDate(c.day) + "\n" + nextObjective;
                var panel = CareerHubPanel(w, h);
                PanelUi(new Rect(24, 108, 194, 310));
                PanelUi(panel);
                GUI.Label(new Rect(panel.x + 14, panel.y + 12, panel.width - 28, 34), CareerRankingLabel, smallStyle);
                var objective = new GUIStyle(bodyStyle) { wordWrap = true };
                GUI.Label(new Rect(panel.x + 14, panel.y + 56, panel.width - 28, 126), nextObjective, objective);
                return;
            }
            if (screen == GameScreen.CareerRanking)
            {
                string[] names = { "Kota", "Nasional", "Dunia" };
                for (int i = 0; i < names.Length; i++)
                {
                    int rank = c.TierRank(i);
                    string label = rank > 0 ? $"#{rank} · {c.TierPoints(i)} poin" : "Belum berperingkat";
                    GUI.Label(new Rect(226, 132 + i * 52, w - 270, 38), $"{names[i]}: {label}", bodyStyle);
                }
                return;
            }
            GUI.Label(new Rect(226, 160, w - 270, 34), CareerRankingLabel, smallStyle);
            FillUi(new Rect(226, 200, w - 270, 92), new Color(.04f, .16f, .44f, .88f));
            GUI.Label(new Rect(240, 208, w - 298, 36), nextObjective, bodyStyle);
            GUI.Label(new Rect(240, 250, w - 298, 34), $"{Career.Starts[c.start]}  ·  Stamina {c.stamina}  ·  Teknik {c.technique}  ·  Poin latihan {c.skillPoints}  ·  {CareerRequirementLabel}", smallStyle);
            if (screen == GameScreen.CareerAthlete)
            {
                float infoX = 250 + Mathf.Min(420, (w - 300) * .48f), infoW = w - infoX - 44;
                var a = c.appearance;
                GUI.Label(new Rect(infoX, 312, infoW, 34), "PROFIL & PERALATAN", bodyStyle);
                GUI.Label(new Rect(infoX, 354, infoW, 32), $"Asal: {Career.Starts[c.start]}", smallStyle);
                GUI.Label(new Rect(infoX, 390, infoW, 32), $"Stamina: {c.stamina}/100  ·  Teknik: {c.technique}/100  ·  Poin latihan: {c.skillPoints}", smallStyle);
                GUI.Label(new Rect(infoX, 426, infoW, 32), $"Kulit: {AvatarAppearance.FaceNames[a.SkinToneId]}  ·  Rambut: {AvatarAppearance.HairMeshes[a.hairMeshId]} ({AvatarAppearance.DarkNames[a.hairColorId]})", smallStyle);
                GUI.Label(new Rect(infoX, 462, infoW, 32), $"Outfit: {AvatarAppearance.Styles[a.jerseyStyleId]} {AvatarAppearance.Colors[a.jerseyColorId]} / Celana {AvatarAppearance.DarkNames[a.pantsId]}", smallStyle);
                GUI.Label(new Rect(infoX, 498, infoW, 32), $"Raket: Frame {AvatarAppearance.Colors[a.racketColorId]} · Grip {AvatarAppearance.DarkNames[a.gripColorId]} · Senar {AvatarAppearance.Colors[a.stringColorId]}", smallStyle);
            }
            else if (screen == GameScreen.CareerArchive)
            {
                if (c.history.Count == 0) GUI.Label(new Rect(226, 312, w - 270, 36), "Belum ada riwayat turnamen.", bodyStyle);
                for (int i = 0; i < Mathf.Min(8, c.history.Count); i++)
                {
                    var r = c.history[c.history.Count - 1 - i];
                    GUI.Label(new Rect(226, 312 + i * 42, w - 270, 38), $"Hari {r.day + 1}  ·  {r.EventName} ({r.RoundLabel})  ·  {(r.winner != 0 ? "Tersingkir" : r.IsTitle ? "Juara" : "Menang")} {r.games[0]}:{r.games[1]}  ·  +{r.rankingPoints} poin  ·  +{r.prize} hadiah", smallStyle);
                }
            }
        }
    }
}
