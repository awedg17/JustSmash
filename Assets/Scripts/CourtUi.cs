using System;
using System.IO;
using UnityEngine;

namespace JustSmash
{
    public sealed partial class CourtPrototype
    {
        enum GameScreen { Home, Setup, Playing, Training, Pause, Settings, Credits, Confirm, HomeNotice, CareerSlots, CareerCreate, CareerSummary, CareerCalendar, CareerAthlete, CareerRanking, CareerArchive, CareerAppearance }
        GameScreen screen, settingsReturn, confirmReturn;
        string confirmAction, menuAction, menuNotice;
        string MenuNotice => screen == GameScreen.Pause || screen == GameScreen.Settings || CareerMenu || careerMatchId != null ? menuNotice ?? (Match != null && Match == failedSaveMatch ? failedSaveNotice : null) ?? "" : "";
        int menuFinger = -1;
        HomePresenter home;
        MatchHudPresenter matchHud;
        static readonly string[] PauseOnly = { "Pause" };
        string homeMatchId, homeSlotId, homeResumeLabel, homeError;
        int homeLegacySlot;
        bool homeHasCareer;
        bool settingsCameraTab, cameraPreviewMode;
        Vector2 menuPoint, settingsScroll;
        GUIStyle bodyStyle, titleStyle, buttonStyle, smallStyle, scoreStyle, sliderStyle, sliderThumbStyle;
        Texture2D slantTexture, sweepTexture, circleTexture;
        readonly Color panelColor = new Color(.094f, .345f, .925f), textColor = new Color(.957f, .973f, 1), accentColor = new Color(1, .855f, .271f);
        readonly Color inkColor = new Color(.027f, .098f, .243f), skyColor = new Color(.46f, .745f, 1);
        public string ScreenName => screen.ToString();
        public string Difficulty { get; private set; } = "Normal";
        public string EventName => Presentation.Event;
        public string MatchTitle => Presentation.Discipline;
        public string OpponentName => Presentation.Opponent;
        string TeamName(int side) => side == 0 ? Presentation.TeamA : Presentation.TeamB;
        Rect SetupTeamRect(int side) => new Rect(52, 330 + side * 48, 350, 36);
        float UiHeight => Screen.safeArea.height / Mathf.Max(.01f, uiScale);
        bool GameplayInputEnabled => (screen == GameScreen.Playing || screen == GameScreen.Training) && Time.timeScale > 0 && !testerOpen && !replaying;
        string CareerPauseAction => reviewAvailable ? "Selesaikan challenge" : finalPointPending || replaying ? null :
            Match.Winner >= 0 ? (careerResultSaved ? "Ke kalender" : "Ulang simpan") : !HasSeason ? "Ke kalender" :
            careerExitSaveFailed ? "Ulangi simpan & keluar" : "Simpan & keluar";
        string[] UiActions => screen switch
        {
            GameScreen.Home => home.Actions,
            GameScreen.CareerCalendar when TournamentScreen => tournamentKeys,
            GameScreen.CareerRanking when StandingsScreen => standingActions,
            GameScreen.CareerSlots or GameScreen.CareerCreate or GameScreen.CareerSummary or GameScreen.CareerCalendar or GameScreen.CareerAthlete or GameScreen.CareerRanking or GameScreen.CareerArchive or GameScreen.CareerAppearance => CareerActions(),
            GameScreen.Setup => new[] { "Easy", "Normal", "Hard", "Mulai", "Kembali", "Tunggal", "Ganda" },
            GameScreen.Pause => careerMatchId == null ? new[] { "Lanjut", "Pengaturan", "Simpan", "Muat", "Ulangi", "Menu" } :
                HasSeason ? (CareerPauseAction is string next ? new[] { "Lanjut", "Pengaturan", next } : new[] { "Lanjut", "Pengaturan" }) :
                CareerPauseAction is string action ? new[] { "Lanjut", "Pengaturan", "Simpan", action } : new[] { "Lanjut", "Pengaturan", "Simpan" },
            GameScreen.Settings => cameraPreviewMode
                ? new[] { "Tutup preview", "PresetStandar", "PresetTinggi", "PresetDekat", "Reset kamera" }
                : settingsCameraTab
                ? new[] { "TabUmum", "TabKamera", "PresetStandar", "PresetTinggi", "PresetDekat", "Preview kamera", "Reset kamera", "Kembali" }
                : new[] { "TabUmum", "TabKamera", "Bantuan", "Joystick", "ReplayMode", "TrailColor", "ShadowColor", "FrameRate", "Kredit", "Kembali" },
            GameScreen.Credits or GameScreen.HomeNotice => new[] { "Kembali" },
            GameScreen.Confirm => new[] { "Ya", "Tidak" },
            _ when MatchHudVisible => PauseOnly,
            _ => replaying ? new[] { "Lewati" } : ShowMatchResult ? (careerMatchId == null ? new[] { "Main lagi", "Menu" }
                : new[] { careerResultSaved ? "Ke kalender" : "Ulang simpan" })
                : new[] { "Pause", "Teruskan", "Challenge", "Umpan lob", "Umpan net" }
        };
        // Training has its own feeder/gestures; this slice only replaces the playable match.
        static Rect TrainingControlRect(int index, Vector2 size)
        {
            if (index == 0) return new Rect(33, size.y - 227, 190, 190);
            if (index == 6) return new Rect(size.x - 238, size.y - 116, 128, 80);
            if (index == 7) return new Rect(size.x - 324, size.y - 220, 292, 80);
            int i = index - 1;
            return new Rect(size.x - 324 + i % 3 * 100, size.y - 310 + i / 3 * 90, 92, 80);
        }
        // Baseline dp geometry; camera and raw input use the live presenter bounds, including large text.
        public static Rect[] GameplayRects(Vector2 size)
        {
            var layout = new MatchHudLayout(size, 1, 0);
            return new[] { layout.stick, layout.Cell(0), layout.Cell(1), layout.Cell(2), layout.Cell(3),
                layout.Cell(4), layout.Cell(5), layout.Cell(5) };
        }
        bool MatchHudVisible => screen == GameScreen.Playing && Match != null && Match.Winner < 0 && !testerOpen
            && !replaying && flowStage == null && (MatchState == "Rally" || MatchState == "Serving");
        bool MatchHudServe => MatchHudVisible && MatchState == "Serving" && HumanServe && !flying;
        bool MatchHudRally => MatchHudVisible && MatchState == "Rally";
        bool TrainingControls => screen == GameScreen.Training && !testerOpen && !replaying;

        MatchHudPresenter ActiveMatchHud()
        {
            if (!MatchHudVisible || matchHud == null) return null;
            bool opening = !matchHud.gameObject.activeSelf;
            if (opening) matchHud.gameObject.SetActive(true);
            matchHud.RefreshViewport(opening);
            matchHud.SetPhase(MatchHudRally, MatchHudServe);
            return matchHud;
        }
        // Input uses legacy top-left safe units. Convert once at the binding, never in the simulator.
        Rect HudInputRect(Rect px) => MatchHudLayout.ToInputRect(px,Screen.safeArea,uiScale);
        Vector2 HudScreenPoint(Vector2 point) => new Vector2(Screen.safeArea.xMin + point.x * uiScale, Screen.safeArea.yMax - point.y * uiScale);
        Rect ControlRect(int index, Vector2 size)
        {
            if (TrainingControls) return TrainingControlRect(index,size);
            if (index == 7 ? !MatchHudServe : !MatchHudRally) return Rect.zero;
            var hud = ActiveMatchHud();
            return hud == null ? Rect.zero : HudInputRect(hud.CellBounds(Mathf.Min(index - 1,5)));
        }
        // Used by the narrow CourtPrototype joystick bridge; keep its original owner/deadzone/curve.
        Vector2 RestStickCenter => ActiveMatchHud() is MatchHudPresenter hud
            ? HudInputRect(hud.RestStickBounds).center : new Vector2(128,UiHeight-132);
        Rect VisibleStickRect
        {
            get
            {
                if (TrainingControls) return new Rect(stickCenter.x-95,stickCenter.y-95,190,190);
                var hud = ActiveMatchHud(); if (hud == null) return Rect.zero;
                hud.PositionStick(moveFinger != -1 && JoystickMode == "Floating",HudScreenPoint(stickCenter));
                return HudInputRect(hud.StickBounds);
            }
        }
        bool CanStartStick(Vector2 point)
        {
            Rect r = VisibleStickRect;
            if (r.width <= 0 || point.x < 0 || point.y < 0 || point.x > UiWidth || point.y > UiHeight) return false;
            if ((point-r.center).sqrMagnitude <= r.width*r.width*.25f) return true;
            return JoystickMode == "Floating" && point.x < UiWidth*.48f && point.y > (TrainingControls ? 160 : UiHeight*.55f)
                && (TrainingControls ? !ServeRect.Contains(point) : !matchHud.OverInfo(HudScreenPoint(point)));
        }
        Vector2 ReadStickDrag(Vector2 point)
        {
            Rect r = VisibleStickRect;
            // Floating input is relative to touchdown, even when its drawn circle is inset at an edge.
            Vector2 origin = JoystickMode == "Floating" ? stickCenter : r.center;
            return r.width > 0 ? ShapeJoystickDelta((point-origin)*(2*StickRadius/r.width),JoystickSensitivity) : Vector2.zero;
        }
        // K10: up to 11 visible occluders in bottom-left screen pixels. Caller reuses the buffer.
        public int GetMatchHudScreenBounds(Rect[] buffer)
        {
            if (buffer == null || buffer.Length < 11) throw new ArgumentException("Need 11 HUD bounds",nameof(buffer));
            var hud = ActiveMatchHud();
            if (hud == null) return 0;
            hud.PositionStick(moveFinger != -1 && JoystickMode == "Floating",HudScreenPoint(stickCenter));
            return hud.CopyBounds(buffer);
        }
        bool StaleHudOwner(int id) => id != -1 && screen == GameScreen.Playing &&
            ((id == moveFinger && !MatchHudRally && !MatchHudServe) || ((id == jumpFinger || id == shotFinger) && !MatchHudRally)
            || (id == serveFinger && !MatchHudServe));
        void SyncMatchHud()
        {
            if (matchHud == null) return;
            if (StaleHudOwner(moveFinger)) PointerCancel(moveFinger);
            if (StaleHudOwner(shotFinger)) PointerCancel(shotFinger);
            if (StaleHudOwner(jumpFinger)) PointerCancel(jumpFinger);
            if (StaleHudOwner(serveFinger)) PointerCancel(serveFinger);
            var hud = ActiveMatchHud();
            if (hud == null)
            {
                if (matchHud.gameObject.activeSelf)
                {
                    if (testerOpen) ClearGameplayInput();
                    else if (menuAction == "Pause") CancelMenuPress();
                    matchHud.gameObject.SetActive(false);
                }
                return;
            }
            hud.PositionStick(moveFinger != -1 && JoystickMode == "Floating",HudScreenPoint(stickCenter));
            var display = Presentation;
            hud.Score(display.GameNumber, display.GamesA, display.GamesB, display.Server, display.TeamA, display.TeamB,
                display.PointA, display.PointB, Energy/EnergyCapacity, HudNotice);
            hud.Paint(shotFinger != -1 ? pressedShot : jumpHeld && charging ? Array.IndexOf(shots,stroke) : -1,
                jumpHeld, servingCharge, ServePower, menuAction == "Pause" && menuFinger != -1 && HudInputRect(hud.PauseBounds).Contains(menuPoint), analog);
        }
        LineRenderer activePlayerMarker;
        void LateUpdate()
        {
            SyncHome(); // Also handles the diagnostics overlay, outside the screen router.
            SyncMatchHud();
            if (home != null && home.isActiveAndEnabled)
            {
                if (home.RefreshViewport()) CancelMenuPress();
                home.Highlight(menuFinger != -1 && UiActionRect(menuAction).Contains(menuPoint) ? menuAction : null);
            }
            bool visible = GameplayInputEnabled && !replaying && (Match == null || Match.Winner < 0);
            if (visible && activePlayerMarker == null)
            {
                var go = new GameObject("ControlledPlayerMarker"); go.transform.SetParent(transform, false);
                go.transform.rotation = Quaternion.Euler(90, 0, 0);
                activePlayerMarker = go.AddComponent<LineRenderer>();
                activePlayerMarker.useWorldSpace = false; activePlayerMarker.loop = true;
                activePlayerMarker.alignment = LineAlignment.TransformZ; activePlayerMarker.positionCount = 32;
                activePlayerMarker.startWidth = activePlayerMarker.endWidth = .04f;
                activePlayerMarker.startColor = activePlayerMarker.endColor = accentColor;
                activePlayerMarker.sharedMaterial = new Material(SpriteShader);
                activePlayerMarker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                activePlayerMarker.receiveShadows = false;
                for (int i = 0; i < activePlayerMarker.positionCount; i++)
                {
                    float angle = i * Mathf.PI * 2 / activePlayerMarker.positionCount;
                    activePlayerMarker.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * .36f);
                }
            }
            if (activePlayerMarker != null)
            {
                activePlayerMarker.gameObject.SetActive(visible);
                if (visible) activePlayerMarker.transform.position = new Vector3(player.position.x, .018f, player.position.z);
            }
            if (suggestedPosition != null) suggestedPosition.gameObject.SetActive(visible && DoublesMode);
        }
        void InitializeUi()
        {
            uiScale = Mathf.Max(.01f, CanvasScale(Screen.safeArea.size));
            screen = GameScreen.Home; stickCenter = DefaultStickCenter;
            string saved = LocalGameData.GetString("difficulty", "Normal");
            Difficulty = saved == "Easy" || saved == "Hard" ? saved : "Normal";
            assisted = LocalGameData.GetString("assist", "Manual") == "Assisted";
            JoystickSensitivity = Mathf.Clamp01(LocalGameData.GetFloat("joystickSensitivity", .5f));
            string camPreset = LocalGameData.GetString("cameraPreset", "Standar");
            CameraPreset = camPreset == "Tinggi" || camPreset == "Dekat" || camPreset == "Kustom" ? camPreset : "Standar";
            CameraZoom = Mathf.Clamp01(LocalGameData.GetFloat("cameraZoom", .5f));
            CameraHeight = Mathf.Clamp01(LocalGameData.GetFloat("cameraHeight", .5f));
            CameraAngle = Mathf.Clamp01(LocalGameData.GetFloat("cameraAngle", .5f));
            ReplayMode = Mathf.Clamp((int)LocalGameData.GetFloat("replayMode", 1), 0, 2);
            Volume = Mathf.Clamp01(LocalGameData.GetFloat("volume", .7f));
            Application.targetFrameRate = LocalGameData.GetFloat("targetFps", 30) == 60 ? 60 : 30;
            var prefab = Resources.Load<GameObject>("JustSmash/Home");
            if (prefab == null || !prefab.TryGetComponent<HomePresenter>(out var presenter))
                throw new InvalidOperationException("Prefab produksi JustSmash/Home tidak terpasang.");
            var hudAsset = Resources.Load<GameObject>("JustSmash/MatchHud");
            if (hudAsset == null || !hudAsset.TryGetComponent<MatchHudPresenter>(out var hudPrefab)) throw new InvalidOperationException("Prefab produksi JustSmash/MatchHud tidak terpasang.");
            matchHud = Instantiate(hudPrefab, transform, false);
            matchHud.Bind(() => { if (MatchHudVisible) ActOnUi("Pause"); });
            home = Instantiate(presenter, transform, false);
            home.Bind(action => { if (screen == GameScreen.Home && !testerOpen) ActOnUi(action); });
            SyncHome();
        }

        void SyncHome()
        {
            SyncTournaments();
            SyncStandings();
            if (home == null) return;
            bool show = screen == GameScreen.Home && !testerOpen;
            if (home.gameObject.activeSelf == show) return;
            if (!show) { home.gameObject.SetActive(false); return; }
            ReadHomeState();
            home.Present(homeHasCareer, homeResumeLabel);
        }

        static bool HomeReadError(Exception e) => e is IOException || e is UnauthorizedAccessException
            || e is ArgumentException || e is InvalidOperationException;

        Snapshot ReadHomeExhibition()
        {
            var file = new FileInfo(SavePath);
            if (!file.Exists) return null;
            if (file.Length > 32000000) throw new ArgumentException("Snapshot terlalu besar");
            return ReadSnapshot(File.ReadAllText(SavePath));
        }

        // Read once per Home visit. Keep only identity, not a second live Career or stale snapshot.
        void ReadHomeState()
        {
            homeMatchId = homeSlotId = homeResumeLabel = null; homeLegacySlot = 0; homeHasCareer = false;
            bool Inspect(Career c)
            {
                if (c == null) return false;
                homeHasCareer = true;
                if (c.PendingMatchId == null || string.IsNullOrEmpty(c.matchSnapshot) || ReadSnapshot(c.matchSnapshot).match.Winner >= 0) return false;
                homeMatchId = c.PendingMatchId; homeSlotId = c.v2Id; homeLegacySlot = c.slot;
                homeResumeLabel = "Lanjutkan karier — " + c.RoundLabel.ToLowerInvariant();
                return true;
            }
            bool InspectSlot(string id, int legacy)
            {
                try { return Inspect(id == null ? CareerStore.Load(legacy) : CareerStore.LoadV2(id)); }
                catch (Exception e) when (HomeReadError(e)) { return false; } // Slot picker reports its own read errors.
            }
            if (ActiveCareer != null && InspectSlot(ActiveCareer.v2Id, ActiveCareer.slot)) return;
            if (InspectSlot(null, 1) || InspectSlot(null, 2)) return;
            try { foreach (string id in CareerStore.ListV2()) if (InspectSlot(id, 0)) return; }
            catch (Exception e) when (HomeReadError(e)) { /* Karier still opens the real slot picker. */ }
            try { if (ReadHomeExhibition()?.match.Winner < 0) homeResumeLabel = "Lanjutkan tanding cepat"; }
            catch (Exception e) when (HomeReadError(e)) { homeResumeLabel = "Periksa simpanan tanding cepat"; }
        }

        void ResumeFromHome()
        {
            if (screen != GameScreen.Home || homeResumeLabel == null || Match != null) return;
            try
            {
                if (homeMatchId != null)
                {
                    var slot = homeSlotId == null ? CareerStore.Load(homeLegacySlot) : CareerStore.LoadV2(homeSlotId);
                    if (slot?.PendingMatchId != homeMatchId || string.IsNullOrEmpty(slot.matchSnapshot) || ReadSnapshot(slot.matchSnapshot).match.Winner >= 0)
                        throw new InvalidOperationException("Laga karier berubah");
                    ActiveCareer = slot;
                    StartCareerMatch(true);
                }
                else
                {
                    var saved = ReadHomeExhibition();
                    if (saved == null || saved.match.Winner >= 0) throw new InvalidOperationException("Tidak ada laga tertunda");
                    ApplySnapshot(saved); EnterGameScreen(false);
                }
                OpenUi(GameScreen.Pause); // Clock stays stopped until the player is ready.
            }
            catch (Exception e) when (HomeReadError(e))
            {
                homeError = homeMatchId != null ? "Laga karier tidak dapat dimuat. Periksa slot karier."
                    : "Simpanan tanding cepat tidak dapat dimuat. Periksa berkas simpan.";
                OpenUi(GameScreen.HomeNotice);
            }
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) ClearGameplayInput();
            else if (home != null && home.isActiveAndEnabled) home.RefreshViewport(true);
            else if (matchHud != null && matchHud.isActiveAndEnabled) matchHud.RefreshViewport(true);
        }
        void CancelMenuPress()
        {
            menuFinger = -1; menuAction = null; careerSlotDragged = false;
            if (home != null && home.isActiveAndEnabled) home.Highlight(null);
            if (matchHud != null && matchHud.isActiveAndEnabled) matchHud.HighlightPause(false);
        }
        void ClearGameplayInput()
        {
            CancelMenuPress(); shotIntent.Clear();
            SetAnalog(Vector2.zero); charging = servingCharge = jumpHeld = false;
            moveFinger = shotFinger = jumpFinger = serveFinger = pressedShot = -1;
            stickCenter = DefaultStickCenter;
        }
        void EnterGameScreen(bool training)
        {
            screen = training ? GameScreen.Training : GameScreen.Playing; menuNotice = null;
            SyncHome(); Time.timeScale = 1; ClearGameplayInput(); ApplyGameplayCamera(true); SetShuttleVisible(true);
        }
        public void EnterTraining()
        {
            if (screen == GameScreen.Training && Match == null) return;
            SkipReplay(); replay.Clear(); Match = null; doublesSelected = false; SetExtraAthletes(false); flying = false; flowStage = null;
            MatchState = "Training"; reviewAvailable = serviceFlight = false; beforePoint = null; pointWait = 0; pointCause = PointCause.Unknown; pointReview = PointReview.None;
            ResetAthleteMovement(); EnterGameScreen(true);
            player.SetPositionAndRotation(new Vector3(0, 0, -4), Quaternion.identity);
            opponent.SetPositionAndRotation(new Vector3(0, 0, 4), Quaternion.Euler(0, 180, 0));
            previousPlayer = player.position; previousOpponent = opponent.position;
            swingAt = aiContactAt = Time.time - 10;
            ApplyGameplayCamera(true);
        }
        void OpenUi(GameScreen next)
        {
            StopCourtAudio();
            if (next == GameScreen.Settings && screen != GameScreen.Credits) settingsReturn = screen;
            if (next != GameScreen.Settings) { settingsCameraTab = false; cameraPreviewMode = false; }
            screen = next; ClearGameplayInput(); menuNotice = null; SyncHome();
            if (matchHud != null && matchHud.gameObject.activeSelf) matchHud.gameObject.SetActive(false);
            Time.timeScale = next == GameScreen.Home || next == GameScreen.Setup ? 1 : 0;
            if (next == GameScreen.Home || next == GameScreen.Setup) StageMenu();
            if (next == GameScreen.CareerSummary) PoseCareerHub();
        }
        void StageCameraPreview()
        {
            SetShuttleVisible(true);
            shuttle.position = new Vector3(0, 1.5f, 0);
            shadow.position = new Vector3(0, .02f, 0);
            player.SetPositionAndRotation(new Vector3(0, 0, -4), Quaternion.identity);
            opponent.SetPositionAndRotation(new Vector3(0, 0, 4), Quaternion.Euler(0, 180, 0));
            playerVisual.Present("Ready", 1, Vector3.zero, Vector3.zero, 0, 0);
            opponentVisual.Present("Ready", 1, Vector3.zero, Vector3.zero, 0, 0);
            ApplyGameplayCamera(true);
        }
        public Rect UiActionRect(string action)
        {
            if (testerOpen) return Rect.zero;
            if (MatchHudVisible) return action == "Pause" && ActiveMatchHud() is MatchHudPresenter hud ? HudInputRect(hud.PauseBounds) : Rect.zero;
            if (TournamentScreen) return TournamentBounds(action);
            if (StandingsScreen) return StandingBounds(action);
            if (screen == GameScreen.Home)
            {
                if (home == null || testerOpen) return Rect.zero;
                if (home.RefreshViewport()) CancelMenuPress();
                Rect px = home.ScreenBounds(action);
                if (px.width <= 0) return Rect.zero;
                var area = Screen.safeArea;
                float scale = Mathf.Max(.01f, uiScale);
                return new Rect((px.xMin - area.xMin) / scale, (area.yMax - px.yMax) / scale, px.width / scale, px.height / scale);
            }
            float w = UiWidth, h = UiHeight;
            int index = Array.IndexOf(UiActions, action);
            if (index < 0) return Rect.zero;
            if (screen == GameScreen.CareerAppearance)
            {
                if (action == "Kembali") return new Rect(w - 216, 28, 176, 64);
                return new Rect(44 + index / 7 * 316, 128 + index % 7 * 72, 304, 64);
            }
            if (CareerMenu)
            {
                if (action == "Kembali") return new Rect(w - 208, 28, 168, 64);
                if (action == "TabRingkasan" || action == "TabKalender" || action == "TabAtlet" || action == "TabPeringkat")
                {
                    int tab = action == "TabRingkasan" ? 0 : action == "TabKalender" ? 1 : action == "TabAtlet" ? 2 : 3;
                    return new Rect(44, 112 + tab * 76, 158, 64);
                }
                if (screen == GameScreen.CareerSlots)
                {
                    if (ActiveCareer != null) return new Rect(48, 284 + index * 78, 420, 64);
                    if (action == "Tambah slot") return new Rect(48, 476, 420, 64);
                    bool options = action.StartsWith("Opsi slot ", StringComparison.Ordinal);
                    int row = int.Parse(action.Substring(options ? "Opsi slot ".Length : "Slot ".Length)) - 1 - careerSlotOffset;
                    return new Rect(options ? 480 : 48, 212 + row * 78, options ? 132 : 420, 64);
                }
                if (screen == GameScreen.CareerCreate)
                    return new Rect(48 + index / 5 * 452, 212 + index % 5 * 78, 420, 64);
                int bodyIndex = index - 5; // 4 tabs + Kembali precede page actions
                if (screen == GameScreen.CareerSummary)
                {
                    var panel = CareerHubPanel(w, h);
                    return new Rect(panel.x + 14, panel.y + 196 + bodyIndex * 76, panel.width - 28, 64);
                }
                float colW = Mathf.Min(420, (w - 300) * .48f);
                return new Rect(226 + bodyIndex / 4 * (colW + 24), 312 + bodyIndex % 4 * 76, colW, 64);
            }
            if (screen == GameScreen.Setup)
            {
                if (action == "Tunggal" || action == "Ganda") return new Rect(action == "Tunggal" ? 45 : 228, 246, 169, 64);
                if (index < 3) return new Rect(46 + index * 115, 474, 103, 64);
                return index == 3 ? new Rect(46, 568, 340, 78) : new Rect(w - 212, 24, 172, 64);
            }
            if (screen == GameScreen.Settings)
            {
                if (cameraPreviewMode)
                {
                    if (action == "Tutup preview") return new Rect(w - 236, 28, 196, 64);
                    if (action == "Reset kamera") return new Rect(w - 236, h - 88, 196, 64);
                    int p = action == "PresetStandar" ? 0 : action == "PresetTinggi" ? 1 : 2;
                    return new Rect(44 + p * 184, h - 88, 172, 64);
                }
                if (action == "Kembali") return new Rect(w - 212, 28, 172, 64);
                if (action == "Kredit") return new Rect(w - 392, 28, 168, 64);
                if (action == "TabUmum") return new Rect(44, 102, 168, 64);
                if (action == "TabKamera") return new Rect(224, 102, 168, 64);
                if (settingsCameraTab)
                {
                    if (action == "PresetStandar" || action == "PresetTinggi" || action == "PresetDekat")
                    {
                        int p = action == "PresetStandar" ? 0 : action == "PresetTinggi" ? 1 : 2;
                        return new Rect(44, 180 + p * 78, 416, 64);
                    }
                    if (action == "Preview kamera") return new Rect(44, 430, 416, 64);
                    if (action == "Reset kamera") return new Rect(44, 508, 416, 64);
                }
                return new Rect(44, 178 + (index - 2) * 76, 416, 64);
            }
            if (screen == GameScreen.HomeNotice) return new Rect(w / 2 - 100, h / 2 + 48, 200, 64);
            if (screen == GameScreen.Credits) return new Rect(w - 212, 28, 172, 64);
            if (screen == GameScreen.Pause) return new Rect(w / 2 - 180, 132 + index * 76, 360, 64);
            if (screen == GameScreen.Confirm) return new Rect(w / 2 - 180 + index * 192, h / 2 + 34, 168, 64);
            if (ShowMatchResult) return index == 0 ? new Rect(44, 550, 354, 76) : new Rect(48, 638, 200, 64);
            if (action == "Pause") return new Rect(w - 120, 24, 96, 64);
            if (action == "Lewati") return new Rect(w - 224, 24, 200, 64);
            if (action == "Teruskan") return flowStage != null ? new Rect(40, 372, 318, 64) : Rect.zero;
            if (action == "Challenge") return reviewAvailable ? new Rect(w - 324, 112, 300, 64) : Rect.zero;
            if (Match == null) return new Rect(24 + (action == "Umpan net" ? 180 : 0), 154, 168, 64);
            return Rect.zero;
        }
        bool UiPointerDown(int id, Vector2 point)
        {
            if (testerOpen || id == -1 || id == menuFinger || id == moveFinger || id == shotFinger || id == jumpFinger || id == serveFinger) return true;
            foreach (string action in UiActions)
            {
                Rect rect = UiActionRect(action);
                if (rect.width > 0 && rect.Contains(point))
                {
                    if (menuFinger == -1)
                    {
                        menuFinger = id; menuAction = action; menuPoint = point;
                        if (screen == GameScreen.Home) home.Highlight(action);
                        if (MatchHudVisible) matchHud.HighlightPause(true);
                        dragOffset = firstEdition;
                        careerSlotDragY = point.y; careerSlotDragStart = careerSlotOffset; careerSlotDragged = false;
                    }
                    return true;
                }
            }
            // Menus, point/flow/replay and opponent service have no live rally targets beneath them.
            return !GameplayInputEnabled || screen == GameScreen.Playing && !MatchHudRally && !MatchHudServe;
        }
        static readonly Color[] TrailPalette = { Color.white, Color.yellow };
        static readonly Color[] ShadowPalette = { new Color(.12f, .18f, .18f), Color.black };
        static int SwatchHit(Rect rect, int count, Vector2 point)
        {
            if (count <= 0) return -1;
            float size = 24f, gap = 6f, total = count * size + (count - 1) * gap;
            float startX = rect.xMax - 16f - total, y = rect.center.y - size * .5f;
            for (int i = 0; i < count; i++)
                if (new Rect(startX + i * (size + gap), y, size, size).Contains(point)) return i;
            return -1;
        }
        bool UiPointerUp(int id)
        {
            if (StaleHudOwner(id)) { PointerCancel(id); return true; }
            if (id != menuFinger)
            {
                if (id == shotFinger && MatchHudRally) matchHud.Flash(pressedShot);
                return false;
            }
            string action = menuAction;
            Rect rect = UiActionRect(action);
            bool commit = id == menuFinger && !testerOpen && !careerSlotDragged && rect.width > 0 && rect.Contains(menuPoint);
            careerSlotDragged = false;
            int swatch = -1;
            if (commit)
            {
                if (screen == GameScreen.Settings && action == "TrailColor") swatch = SwatchHit(rect, TrailPalette.Length, menuPoint);
                else if (screen == GameScreen.Settings && action == "ShadowColor") swatch = SwatchHit(rect, ShadowPalette.Length, menuPoint);
                else if (screen == GameScreen.CareerAppearance && AppearanceSwatchCount(action) is int n && n > 0) swatch = SwatchHit(rect, n, menuPoint);
            }
            CancelMenuPress();
            if (commit)
            {
                if (TournamentScreen) tournaments.Release(action);
                else if (StandingsScreen) standings.Release(action);
                else if (screen == GameScreen.Home) home.Release(action);
                else if (action == "Pause" && MatchHudVisible) matchHud.ReleasePause();
                else if (swatch >= 0 && screen == GameScreen.CareerAppearance) ApplyAppearanceSwatch(action, swatch);
                else if (swatch >= 0 && action == "TrailColor") ConfigureVisibility(trailBrightness, shadowBrightness, TrailPalette[swatch], shadowTint);
                else if (swatch >= 0 && action == "ShadowColor") ConfigureVisibility(trailBrightness, shadowBrightness, trailTint, ShadowPalette[swatch]);
                else ActOnUi(action);
            }
            return true;
        }
        void ActOnUi(string action)
        {
            if (CareerMenu) { ActOnCareer(action); return; }
            switch (action)
            {
                case "Lanjut tersimpan": ResumeFromHome(); break;
                case "Main": OpenUi(GameScreen.Setup); break;
                case "Karier": OpenCareerSlots(); break;
                case "Simpan & keluar": case "Ulangi simpan & keluar": case "Ke kalender": LeaveCareerMatch(); break;
                case "Selesaikan challenge": EnterGameScreen(false); break;
                case "Ulang simpan": RecordCareerResult(); break;
                case "Tunggal": ConfigureDiscipline(false); break;
                case "Ganda": ConfigureDiscipline(true); break;
                case "Easy": case "Normal": case "Hard": Difficulty = action; break;
                case "Mulai": LocalGameData.SetString("difficulty", Difficulty); BeginExhibition(); break;
                case "Latihan": EnterTraining(); feedback = "Pilih umpan untuk mulai"; break;
                case "Pause": OpenUi(GameScreen.Pause); break;
                case "Lanjut": EnterGameScreen(Match == null); break;
                case "Teruskan": AdvanceFlow(); break;
                case "Pengaturan": OpenUi(GameScreen.Settings); break;
                case "Kredit": if (screen == GameScreen.Settings) OpenUi(GameScreen.Credits); break;
                case "Kembali":
                    OpenUi(screen == GameScreen.Setup || screen == GameScreen.HomeNotice ? GameScreen.Home
                        : screen == GameScreen.Credits ? GameScreen.Settings : settingsReturn);
                    break;
                case "Simpan": RunMenuAction("Save"); break;
                case "Muat": RunMenuAction("Load"); break;
                case "TabUmum": settingsCameraTab = false; cameraPreviewMode = false; break;
                case "TabKamera": settingsCameraTab = true; cameraPreviewMode = false; StageCameraPreview(); break;
                case "PresetStandar": ConfigureCameraPreset("Standar"); StageCameraPreview(); break;
                case "PresetTinggi": ConfigureCameraPreset("Tinggi"); StageCameraPreview(); break;
                case "PresetDekat": ConfigureCameraPreset("Dekat"); StageCameraPreview(); break;
                case "Preview kamera": cameraPreviewMode = true; StageCameraPreview(); break;
                case "Tutup preview": cameraPreviewMode = false; break;
                case "Reset kamera": ResetCamera(); StageCameraPreview(); break;
                case "Bantuan": assisted = !assisted; LocalGameData.SetString("assist", assisted ? "Assisted" : "Manual"); break;
                case "Joystick": ConfigureJoystick(JoystickMode == "Fixed" ? "Floating" : "Fixed"); break;
                case "ReplayMode": ReplayMode = (ReplayMode + 1) % 3; LocalGameData.SetFloat("replayMode", ReplayMode); break;
                case "TrailColor": ConfigureVisibility(trailBrightness, shadowBrightness, trailTint == Color.yellow ? Color.white : Color.yellow, shadowTint); break;
                case "ShadowColor": ConfigureVisibility(trailBrightness, shadowBrightness, trailTint, shadowTint == Color.black ? new Color(.12f, .18f, .18f) : Color.black); break;
                case "FrameRate": Application.targetFrameRate = Application.targetFrameRate == 60 ? 30 : 60; LocalGameData.SetFloat("targetFps", Application.targetFrameRate); break;
                case "Challenge": ChallengeCall(); break;
                case "Lewati": SkipReplay(); break;
                case "Umpan lob": Feed("Lob"); break;
                case "Umpan net": Feed("Net"); break;
                case "Ulangi": case "Menu":
                    if (Match != null && Match.Winner < 0) { confirmReturn = screen; confirmAction = action; OpenUi(GameScreen.Confirm); }
                    else FinishUiAction(action);
                    break;
                case "Ya": FinishUiAction(confirmAction); break;
                case "Tidak": OpenUi(confirmReturn); break;
                case "Main lagi": BeginExhibition(); break;
            }
        }
        void HandleBack()
        {
            if (TournamentScreen) { TournamentRelease("Kembali"); return; }
            if (StandingsScreen) { StandingRelease("Kembali"); return; }
            if (CareerMenu) { ActOnCareer("Kembali"); return; }
            switch (screen)
            {
                case GameScreen.Playing: case GameScreen.Training: OpenUi(GameScreen.Pause); break;
                case GameScreen.Pause: EnterGameScreen(Match == null); break;
                case GameScreen.Settings when cameraPreviewMode: ActOnUi("Tutup preview"); break;
                case GameScreen.Settings: case GameScreen.Credits: case GameScreen.Setup: case GameScreen.HomeNotice: ActOnUi("Kembali"); break;
                case GameScreen.Confirm: ActOnUi("Tidak"); break;
                case GameScreen.Home: confirmReturn = screen; confirmAction = "Exit"; OpenUi(GameScreen.Confirm); break;
            }
        }
        void FinishUiAction(string action)
        {
            if (action == "Exit") { Application.Quit(); return; }
            if (action == "Ulangi") { BeginExhibition(); return; }
            StopCourtAudio();
            SkipReplay(); ClearGameplayInput(); Match = null; flying = false; velocity = Vector3.zero; replay.Clear();
            OpenUi(GameScreen.Home); SetExtraAthletes(doublesSelected);
            jumpY = landingWeight = 0; jumpPhase = 1;
            jumpAt = swingAt = aiContactAt = partnerAt = secondAt = Time.time - 10;
            for (int id = 0; id < (doublesSelected ? 4 : 2); id++)
            {
                bool near = id % 2 == 0; var root = Actor(id);
                root.SetPositionAndRotation(new Vector3(doublesSelected ? (id < 2 ? 1.3f : -1.3f) * (near ? 1 : -1) : 0, 0, near ? -4 : 4), Quaternion.Euler(0, near ? 0 : 180, 0));
                root.Find("ContactShadow").localPosition = new Vector3(0, .004f, 0);
                Visual(id).SetTravel(0); Visual(id).Present("Ready", 1, Vector3.zero, Vector3.zero, 0, 0);
            }
            previousPlayer = player.position; previousOpponent = opponent.position;
            if (partner != null) { previousPartner = partner.position; previousOpponentPartner = opponentPartner.position; }
            shuttle.position = new Vector3(0, .1f, -3); shadow.position = new Vector3(0, .02f, -3);
            landingShadow.gameObject.SetActive(false); shuttle.GetComponent<TrailRenderer>().Clear();
            StageMenu();
        }
        void SetShuttleVisible(bool visible)
        {
            foreach (var renderer in shuttle.GetComponentsInChildren<Renderer>()) renderer.enabled = visible;
            shadow.GetComponent<Renderer>().enabled = visible;
            if (!visible) landingShadow.gameObject.SetActive(false);
        }
        void StageMenu()
        {
            if (screen != GameScreen.Home && screen != GameScreen.Setup) return;
            playerVisual.ApplyAppearance(null);
            ResetAthleteMovement();
            void Pose(int id, Vector3 position, float yaw)
            {
                var root = Actor(id); if (root == null || !root.gameObject.activeInHierarchy) return;
                root.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
                root.Find("ContactShadow").localPosition = new Vector3(0, .004f, 0);
                Visual(id).SetTravel(0); Visual(id).Present("Menu", 1, Vector3.zero, Vector3.zero, 0, 0);
            }
            SetShuttleVisible(false); view.fieldOfView = 42;
            if (screen == GameScreen.Home)
            {
                Pose(0, new Vector3(1, 0, -4.5f), 145); Pose(1, new Vector3(0, 0, 4), 180);
                if (doublesSelected) { Pose(2, new Vector3(-1.3f, 0, -1), 160); Pose(3, new Vector3(2.9f, 0, 3), 195); }
                view.transform.position = new Vector3(-.4f, 1.35f, -8.4f); view.transform.LookAt(new Vector3(-.4f, 1, -4.5f));
            }
            else if (doublesSelected)
            {
                Pose(0, new Vector3(-.1f, 0, -4.6f), 160); Pose(2, new Vector3(1.9f, 0, -4.4f), 175);
                Pose(1, new Vector3(-.5f, 0, -1), 180); Pose(3, new Vector3(2.9f, 0, .3f), 195);
                view.transform.position = new Vector3(-.9f, 1.7f, -10.2f); view.transform.LookAt(new Vector3(-.9f, .9f, -3.8f));
            }
            else
            {
                Pose(0, new Vector3(.3f, 0, -4.3f), 160); Pose(1, new Vector3(1.65f, 0, -3.5f), 195);
                view.transform.position = new Vector3(-1.1f, 1.5f, -9.6f); view.transform.LookAt(new Vector3(-1.1f, .9f, -4));
            }
            previousPlayer = player.position; previousOpponent = opponent.position;
            if (partner != null) { previousPartner = partner.position; previousOpponentPartner = opponentPartner.position; }
        }
        void EnsureUiStyles()
        {
            if (bodyStyle != null) return;
            bodyStyle = new GUIStyle(GUI.skin.label) { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), fontSize = 26, wordWrap = true, padding = new RectOffset(0, 0, 0, 0) };
            var display = Resources.Load<Font>("Fonts/Anton-Regular");
            if (display == null) throw new InvalidOperationException("Approved Anton font missing");
            slantTexture = UiMask(256, 128, (x, y) => x >= 12 * (1 - y / 127f) && x <= 255 - 12 * y / 127f);
            sweepTexture = UiMask(560, 720, (x, y) => x < Mathf.Lerp(548, 426, y / 719f));
            circleTexture = UiMask(192, 192, (x, y) => (new Vector2(x, y) - new Vector2(95.5f, 95.5f)).sqrMagnitude <= 95 * 95);
            bodyStyle.normal.textColor = textColor;
            titleStyle = new GUIStyle(bodyStyle) { font = display, fontSize = 48, wordWrap = false };
            scoreStyle = new GUIStyle(titleStyle) { fontSize = 36, alignment = TextAnchor.MiddleCenter };
            smallStyle = new GUIStyle(bodyStyle) { fontSize = 22 };
            smallStyle.normal.textColor = textColor;
            buttonStyle = new GUIStyle(titleStyle) { fontSize = 28, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            buttonStyle.normal.textColor = buttonStyle.hover.textColor = buttonStyle.active.textColor = buttonStyle.focused.textColor = inkColor;
            sliderStyle = new GUIStyle(GUI.skin.horizontalSlider) { fixedHeight = 48 };
            sliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb) { fixedWidth = 48, fixedHeight = 48 };
            // ponytail: fixed Indonesian/Latin UI; extend glyphs when localization adds a script.
            var glyphs = new GUIContent("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?+-/%()|•");
            bodyStyle.CalcSize(glyphs); titleStyle.CalcSize(glyphs);
            new GUIStyle(bodyStyle) { fontStyle = FontStyle.Bold }.CalcSize(glyphs);
        }
        void FillUi(Rect rect, Color color) { GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = Color.white; }
        void PanelUi(Rect rect) { FillUi(new Rect(rect.x - 3, rect.y - 3, rect.width + 6, rect.height + 10), inkColor); FillUi(rect, panelColor); }
        static Texture2D UiMask(int width, int height, Func<float, float, bool> inside)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) pixels[y * width + x] = inside(x, height - 1 - y) ? new Color32(255,255,255,255) : new Color32(0,0,0,0);
            texture.SetPixels32(pixels); texture.Apply(false, true); return texture;
        }
        void MaskUi(Rect rect, Texture2D mask, Color color) { GUI.color = color; GUI.DrawTexture(rect, mask); GUI.color = Color.white; }
        void DrawControl(Rect rect, string label, bool primary = false, bool pressed = false, int size = 28)
        {
            MaskUi(new Rect(rect.x + 4, rect.y + 6, rect.width, rect.height), slantTexture, inkColor);
            if (pressed) rect.y += 3;
            MaskUi(rect, slantTexture, inkColor);
            var face = new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6);
            MaskUi(face, slantTexture, primary ? accentColor : textColor);
            buttonStyle.fontSize = size; buttonStyle.normal.textColor = inkColor;
            GUI.Label(rect, label, buttonStyle);
        }
        void MenuSweep(float h)
        {
            MaskUi(new Rect(0, 0, 565, h), sweepTexture, skyColor);
            MaskUi(new Rect(0, 0, 560, h), sweepTexture, panelColor);
        }
        void DisplayWord(Rect rect, string word, int size, Color color, float angle = -4)
        {
            var matrix = GUI.matrix; GUIUtility.RotateAroundPivot(angle, rect.position);
            var style = new GUIStyle(titleStyle) { fontSize = size };
            style.normal.textColor = inkColor;
            GUI.Label(new Rect(rect.x + 5, rect.y + 7, rect.width, rect.height), word, style);
            foreach (var offset in new[] { new Vector2(-2, 0), new Vector2(2, 0), new Vector2(0, -2), new Vector2(0, 2) })
                GUI.Label(new Rect(rect.position + offset, rect.size), word, style);
            style.normal.textColor = color; GUI.Label(rect, word, style); GUI.matrix = matrix;
        }
        void ReleaseUi()
        {
            if (slantTexture != null) Destroy(slantTexture); if (sweepTexture != null) Destroy(sweepTexture); if (circleTexture != null) Destroy(circleTexture);
            if (activePlayerMarker != null) { Destroy(activePlayerMarker.sharedMaterial); Destroy(activePlayerMarker.gameObject); }
            if (suggestedPosition != null) { Destroy(suggestedPosition.GetComponent<Renderer>().sharedMaterial); Destroy(suggestedPosition.gameObject); }
        }
        string ActionLabel(string action) => action switch
        {
            "Mulai" => "MULAI", "Main lagi" => "TANDING ULANG",
            "Easy" => "Mudah", "Hard" => "Sulit", "Pause" => "Jeda", "Teruskan" => flowStage == "Warmup" ? "Bersiap" : flowStage == "Ready" ? "Mulai bermain" : "Lanjut",
            "Bantuan" => "Gerak: " + (assisted ? "Assisted" : "Manual"),
            "Joystick" => "Joystick: " + JoystickMode,
            "TabUmum" => "Umum", "TabKamera" => "Kamera",
            "PresetStandar" => "Preset: Standar", "PresetTinggi" => "Preset: Tinggi", "PresetDekat" => "Preset: Dekat",
            "ReplayMode" => "Replay: " + (ReplayMode == 2 ? "OFF" : ReplayMode == 1 ? "Gameplay" : "Sudut + gameplay"),
            "TrailColor" => "Jejak: " + (trailTint == Color.yellow ? "Kuning" : "Putih"),
            "ShadowColor" => "Bayangan #" + ColorUtility.ToHtmlStringRGB(shadowTint), "FrameRate" => Application.targetFrameRate + " FPS",
            "Challenge" => "Tinjau garis (" + Match.Challenges[0] + ")", "Ulangi" => "Ulangi pertandingan", _ => action
        };
        void DrawSwatches(Rect rect, Color[] palette, int active)
        {
            float size = 24f, gap = 6f, total = palette.Length * size + (palette.Length - 1) * gap;
            float startX = rect.xMax - 16f - total, y = rect.center.y - size * .5f;
            for (int i = 0; i < palette.Length; i++)
            {
                var box = new Rect(startX + i * (size + gap), y, size, size);
                FillUi(new Rect(box.x - 2, box.y - 2, box.width + 4, box.height + 4), i == active ? inkColor : new Color(.45f, .52f, .65f));
                FillUi(box, palette[i]);
            }
        }
        void DrawUiButton(string action)
        {
            Rect rect = UiActionRect(action); if (rect.width <= 0) return;
            bool selected = screen == GameScreen.Setup && (action == Difficulty || action == "Ganda" && doublesSelected || action == "Tunggal" && !doublesSelected)
                || screen == GameScreen.Settings && (action == "TabUmum" && !settingsCameraTab || action == "TabKamera" && settingsCameraTab
                    || action == "PresetStandar" && CameraPreset == "Standar" || action == "PresetTinggi" && CameraPreset == "Tinggi" || action == "PresetDekat" && CameraPreset == "Dekat")
                || CareerMenu && (action == "TabRingkasan" && screen == GameScreen.CareerSummary || action == "TabKalender" && screen == GameScreen.CareerCalendar
                    || action == "TabAtlet" && screen == GameScreen.CareerAthlete || action == "TabPeringkat" && (screen == GameScreen.CareerRanking || screen == GameScreen.CareerArchive));
            bool pressed = menuFinger != -1 && menuAction == action;
            bool primary = action == "Mulai" || action == "Teruskan" || action == "Main lagi" || action == "Lanjut" || action == "Main laga" || action == "Lanjut laga";
            bool link = Match != null && Match.Winner >= 0 && action == "Menu";
            if (link)
            {
                var style = new GUIStyle(smallStyle) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                style.normal.textColor = pressed ? accentColor : textColor; GUI.Label(rect, ActionLabel(action).ToUpperInvariant(), style); return;
            }
            Color[] swatches = null; int activeSwatch = -1;
            if (screen == GameScreen.Settings && action == "TrailColor") { swatches = TrailPalette; activeSwatch = trailTint == Color.yellow ? 1 : 0; }
            else if (screen == GameScreen.Settings && action == "ShadowColor") { swatches = ShadowPalette; activeSwatch = shadowTint == Color.black ? 1 : 0; }
            else if (screen == GameScreen.CareerAppearance) swatches = AppearanceSwatches(action, out activeSwatch);
            string text = (CareerMenu ? CareerLabel(action) : ActionLabel(action)).ToUpperInvariant();
            if (swatches != null)
            {
                MaskUi(new Rect(rect.x + 4, rect.y + 6, rect.width, rect.height), slantTexture, inkColor);
                if (pressed) rect.y += 3;
                MaskUi(rect, slantTexture, inkColor);
                MaskUi(new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6), slantTexture, textColor);
                buttonStyle.fontSize = screen == GameScreen.CareerAppearance ? 17 : 22;
                buttonStyle.normal.textColor = inkColor;
                var prevAlign = buttonStyle.alignment; buttonStyle.alignment = TextAnchor.MiddleLeft;
                GUI.Label(new Rect(rect.x + 18, rect.y, rect.width - 144, rect.height), text, buttonStyle);
                buttonStyle.alignment = prevAlign;
                DrawSwatches(rect, swatches, activeSwatch);
                return;
            }
            DrawControl(rect, text, selected || primary, pressed, action == "Mulai" ? 40 : screen == GameScreen.CareerAppearance ? 18 : screen == GameScreen.Settings ? 22 : 26);
            if (selected) FillUi(new Rect(rect.x + 24, rect.yMax - 9, rect.width - 48, 3), inkColor);
        }
        void OnGUI()
        {
            if ((screen == GameScreen.Home && !testerOpen) || TournamentScreen || StandingsScreen) return; // Canvas owns this route.
            uiScale = Mathf.Max(.01f, CanvasScale(Screen.safeArea.size));
            GUI.matrix = Matrix4x4.TRS(UiOrigin, Quaternion.identity, Vector3.one * uiScale);
            if (MatchHudVisible && !ShowTouchOverlay && !DebugVisible
                && !((Application.isEditor || Debug.isDebugBuild) && Input.GetKey(KeyCode.F2))) return;
            EnsureUiStyles(); float w = UiWidth, h = UiHeight;
            if (testerOpen) { DrawTester(); return; }
            if (MatchHudVisible)
            {
                // Only diagnostics may paint here; no second score, shot, stick or pause button.
                if (ShowTouchOverlay) DrawTouchOverlay();
                if (DebugVisible) GUI.Label(new Rect(24,h-40,w-48,36),ProfileSummary,smallStyle);
                if (Application.isEditor || Debug.isDebugBuild) DrawTester();
                return;
            }
            bool playing = screen == GameScreen.Playing || screen == GameScreen.Training;
            if (!playing)
            {
                if (screen != GameScreen.Setup) FillUi(new Rect(0, 0, w, h), new Color(.027f, .098f, .243f, screen == GameScreen.CareerAppearance || cameraPreviewMode ? .08f : settingsCameraTab ? .42f : .62f));
                if (screen == GameScreen.Setup)
                {
                    MenuSweep(h);
                    GUI.Label(new Rect(48, 27, 424, 34), "PERTANDINGAN", smallStyle);
                    DisplayWord(new Rect(44, 104, 450, 96), doublesSelected ? "GANDA" : "TUNGGAL", 70, textColor, -2);
                    GUI.Label(new Rect(52, 200, 410, 36), "PUTRA / 15 POIN / TERBAIK DARI 3", new GUIStyle(smallStyle) { fontSize = 18 });
                    GUI.Label(SetupTeamRect(0), TeamName(0).ToUpperInvariant(), bodyStyle);
                    GUI.Label(SetupTeamRect(1), "VS  " + TeamName(1).ToUpperInvariant(), bodyStyle);
                    GUI.Label(new Rect(52, 438, 350, 32), "KESULITAN LAWAN", new GUIStyle(smallStyle) { fontSize = 19 });
                }
                else if (screen == GameScreen.HomeNotice)
                {
                    PanelUi(new Rect(w / 2 - 256, h / 2 - 112, 512, 248));
                    GUI.Label(new Rect(w / 2 - 226, h / 2 - 88, 452, 128), homeError, bodyStyle);
                }
                else if (CareerMenu) DrawCareer(w, h);
                else if (screen == GameScreen.Pause) { PanelUi(new Rect(w / 2 - 212, 40, 424, 604)); GUI.Label(new Rect(w / 2 - 180, 54, 360, 64), "JEDA", titleStyle); }
                else if (screen == GameScreen.Settings)
                {
                    if (cameraPreviewMode)
                    {
                        PanelUi(new Rect(24, 24, 520, 64));
                        GUI.Label(new Rect(40, 36, 490, 40), $"Preview Kamera · {CameraPreset} (Zoom {CameraZoom:P0} · Tinggi {CameraHeight:P0} · Sudut {CameraAngle:P0})", smallStyle);
                    }
                    else
                    {
                        PanelUi(new Rect(24, 24, w - 48, h - 48));
                        GUI.Label(new Rect(44, 40, 450, 58), "Pengaturan", titleStyle);
                        DrawSettings();
                    }
                }
                else if (screen == GameScreen.Credits)
                {
                    PanelUi(new Rect(24, 24, w - 48, h - 48)); GUI.Label(new Rect(44, 44, 500, 64), "Kredit", titleStyle);
                    settingsScroll = GUI.BeginScrollView(new Rect(44, 130, w - 88, h - 170), settingsScroll, new Rect(0, 0, w - 120, Mathf.Max(680, bodyStyle.CalcHeight(new GUIContent(CreditsText), w - 140))));
                    GUI.Label(new Rect(0, 0, w - 140, Mathf.Max(680, bodyStyle.CalcHeight(new GUIContent(CreditsText), w - 140))), CreditsText, bodyStyle); GUI.EndScrollView();
                }
                else if (screen == GameScreen.Confirm) { PanelUi(new Rect(w / 2 - 212, h / 2 - 92, 424, 212)); GUI.Label(new Rect(w / 2 - 180, h / 2 - 64, 360, 82), confirmAction == "Exit" ? "Keluar dari permainan?" : confirmAction == "Menu" ? "Tinggalkan pertandingan?" : "Mulai ulang pertandingan?", bodyStyle); }
            }
            else DrawGameHud(w, h);
            foreach (string action in UiActions) DrawUiButton(action);
            if (MenuNotice.Length > 0) GUI.Label(new Rect(24, h - 56, w - 48, 48), MenuNotice, smallStyle);
            if (ShowTouchOverlay) DrawTouchOverlay();
        }
        public bool ShowTouchOverlay { get; set; }
        readonly System.Collections.Generic.Dictionary<int, Vector2> activeTouches = new System.Collections.Generic.Dictionary<int, Vector2>();
        readonly System.Collections.Generic.List<(Vector2 point, float until)> recentTouches = new System.Collections.Generic.List<(Vector2, float)>();
        void RecordTouchDown(int id, Vector2 point)
        {
            if (!ShowTouchOverlay) return;
            activeTouches[id] = point;
            recentTouches.Add((point, Time.unscaledTime + .35f));
        }
        void RecordTouchMove(int id, Vector2 point) { if (ShowTouchOverlay && activeTouches.ContainsKey(id)) activeTouches[id] = point; }
        void RecordTouchUp(int id)
        {
            if (!ShowTouchOverlay) return;
            if (activeTouches.TryGetValue(id, out var p)) { recentTouches.Add((p, Time.unscaledTime + .25f)); activeTouches.Remove(id); }
        }
        void DrawTouchOverlay()
        {
            float now = Time.unscaledTime;
            for (int i = recentTouches.Count - 1; i >= 0; i--)
            {
                var item = recentTouches[i];
                if (now > item.until) { recentTouches.RemoveAt(i); continue; }
                MaskUi(new Rect(item.point.x - 24, item.point.y - 24, 48, 48), circleTexture, new Color(1, .855f, .271f, .45f));
            }
            foreach (var pair in activeTouches)
            {
                var p = pair.Value;
                MaskUi(new Rect(p.x - 28, p.y - 28, 56, 56), circleTexture, new Color(0, .92f, 1, .55f));
                MaskUi(new Rect(p.x - 10, p.y - 10, 20, 20), circleTexture, Color.white);
            }
        }
        public static Rect[] SettingsSliderRects(Vector2 size)
        {
            float x = Mathf.Max(500, size.x * .5f), w = size.x - x - 48;
            return new[] { new Rect(x, 160, w, 48), new Rect(x, 250, w, 48), new Rect(x, 340, w, 48), new Rect(x, 430, w, 48) };
        }
        float SettingsSlider(Rect rect, float value)
        {
            value = GUI.HorizontalSlider(rect, value, 0, 1, sliderStyle, sliderThumbStyle);
            FillUi(new Rect(rect.x + 24, rect.center.y - 3, rect.width - 48, 6), textColor * .5f);
            FillUi(new Rect(rect.x + 24, rect.center.y - 3, (rect.width - 48) * value, 6), accentColor);
            FillUi(new Rect(rect.x + (rect.width - 48) * value, rect.y, 48, 48), accentColor);
            return value;
        }
        void DrawSettings()
        {
            var rects = SettingsSliderRects(new Vector2(UiWidth, UiHeight));
            float x = rects[0].x, width = rects[0].width;
            if (settingsCameraTab)
            {
                GUI.Label(new Rect(x, 120, width, 36), "Zoom kamera  " + CameraZoom.ToString("P0"), bodyStyle);
                float zoom = SettingsSlider(rects[0], CameraZoom);
                GUI.Label(new Rect(x, 210, width, 36), "Tinggi kamera  " + CameraHeight.ToString("P0"), bodyStyle);
                float height = SettingsSlider(rects[1], CameraHeight);
                GUI.Label(new Rect(x, 300, width, 36), "Sudut kamera  " + CameraAngle.ToString("P0"), bodyStyle);
                float angle = SettingsSlider(rects[2], CameraAngle);
                if (Mathf.Abs(zoom - CameraZoom) > .001f || Mathf.Abs(height - CameraHeight) > .001f || Mathf.Abs(angle - CameraAngle) > .001f)
                {
                    ConfigureCamera(zoom, height, angle, "Kustom");
                    StageCameraPreview();
                }
                GUI.Label(new Rect(x, 400, width, 160), $"Preset aktif: {CameraPreset}\nStandar: pandangan rally penuh.\nTinggi: garis & posisi atlet lebih terbaca.\nDekat: aksi net dan smash lebih rapat.", smallStyle);
                return;
            }
            GUI.Label(new Rect(x, 120, width, 36), "Volume  " + Volume.ToString("P0"), bodyStyle);
            float volume = SettingsSlider(rects[0], Volume);
            if (Mathf.Abs(volume - Volume) > .001f) { Volume = volume; LocalGameData.SetFloat("volume", volume); }
            GUI.Label(new Rect(x, 210, width, 36), "Kecerahan jejak  " + trailBrightness.ToString("P0"), bodyStyle);
            float trail = SettingsSlider(rects[1], trailBrightness);
            GUI.Label(new Rect(x, 300, width, 36), "Kekuatan bayangan  " + shadowBrightness.ToString("P0"), bodyStyle);
            float shade = SettingsSlider(rects[2], shadowBrightness);
            if (Mathf.Abs(trail - trailBrightness) > .001f || Mathf.Abs(shade - shadowBrightness) > .001f) ConfigureVisibility(trail, shade, trailTint, shadowTint);
            GUI.Label(new Rect(x, 390, width, 36), "Sensitivitas joystick  " + Mathf.RoundToInt(Mathf.Lerp(50f, 150f, JoystickSensitivity)) + "%", bodyStyle);
            float sensitivity = SettingsSlider(rects[3], JoystickSensitivity);
            if (Mathf.Abs(sensitivity - JoystickSensitivity) > .001f) ConfigureJoystickSensitivity(sensitivity);
            GUI.Label(new Rect(x, 500, width, 150), "Manual: joystick menggerakkan kaki.\nAssisted: kaki dibantu; joystick memilih arah.\nKeyboard: WASD, 1–5 pukulan, Space lompat, L servis.", smallStyle);
        }
        string PointNotice
        {
            get
            {
                if (Match == null || (MatchState != "Point" && MatchState != "MatchEnd")) return "";
                string cause = pointCause switch
                {
                    PointCause.In => "Kok masuk", PointCause.Out => "Kok keluar",
                    PointCause.ServiceArea => "Servis di luar area", PointCause.BodyTouch => "Kok menyentuh badan",
                    PointCause.NetTouch => "Menyentuh net", PointCause.BelowNet => "Kok di bawah net",
                    _ => "Sebab poin tidak tersimpan"
                };
                return (Match.Server == 0 ? "Poin kamu" : "Poin lawan")
                    + (pointReview == PointReview.Overturned ? " (dikoreksi)" : pointReview == PointReview.Confirmed ? " (tetap)" : "") + "\n" + cause;
            }
        }
        string HudNotice
        {
            get
            {
                if (MatchState == "Point" || MatchState == "MatchEnd") return PointNotice;
                if (MatchState == "Serving") return HumanServe ? "Giliran servis kamu" : Match.Server == 0 ? "Servis Dimas" : "Servis lawan";
                const string miss = "Poor | miss: ";
                return (Match == null || MatchState == "Rally") && feedback.StartsWith(miss, StringComparison.Ordinal) ? feedback.Substring(miss.Length) : "";
            }
        }
        string HudScoreHeader => Match == null ? "LATIHAN" : "GAME " + DisplayGameNumber + " / " + ActionLabel(Difficulty);
        Rect HudNoticeRect => new Rect(24, 230, 350, 64);
        Rect FlowPanelRect => new Rect(24, 230, 350, 222);
        string ResultWinnerLabel => "Pemenang: " + TeamName(Presentation.Winner);
        string ResultGameLine(int game) => Presentation.ResultLine(game);
        public bool ShotPressed(int index) => pressedShot == index && shotFinger != -1;
        void DrawGameHud(float w, float h)
        {
            var display = Presentation;
            if (ShowMatchResult)
            {
                MenuSweep(h);
                GUI.Label(new Rect(48, 27, 400, 34), display.Event, smallStyle);
                DisplayWord(new Rect(44, 88, 430, 100), display.Winner == 0 ? "KAMU" : "LAGA", 76, textColor);
                DisplayWord(new Rect(34, 178, 440, 100), display.Winner == 0 ? "MENANG!" : "SELESAI", 76, accentColor);
                GUI.Label(new Rect(52, 280, 390, 32), ResultWinnerLabel, smallStyle);
                GUI.Label(new Rect(52, 316, 390, 30), display.Discipline, new GUIStyle(smallStyle) { fontSize = 20 });
                DisplayWord(new Rect(48, 342, 210, 68), display.GamesA + " : " + display.GamesB, 52, textColor, -2);
                GUI.Label(new Rect(220, 370, 120, 32), "GAME", smallStyle);
                GUI.Label(new Rect(52, 411, 390, 27), display.TeamA + " vs " + display.TeamB, new GUIStyle(smallStyle) { fontSize = 18 });
                var rowStyle = new GUIStyle(smallStyle) { fontSize = 20, wordWrap = false };
                for (int game = 0; game < display.GamesA + display.GamesB; game++)
                    GUI.Label(new Rect(52, 440 + game * 25, 390, 25), display.ResultLine(game), rowStyle);
                if (careerMatchId != null)
                    GUI.Label(new Rect(52, 515, w - 104, 32), CommittedResultLine, smallStyle);
                return;
            }
            Rect score = new Rect(24, 24, 350, Match == null ? 70 : 132); PanelUi(score);
            FillUi(new Rect(24, 24, 350, 5), accentColor);
            GUI.Label(new Rect(40, 32, 250, 26), HudScoreHeader, new GUIStyle(smallStyle) { fontSize = 18 });
            if (Match != null)
            {
                GUI.Label(new Rect(296, 32, 64, 24), "POIN", new GUIStyle(smallStyle) { fontSize = 16, alignment = TextAnchor.MiddleCenter });
                GUI.Label(new Rect(40, 58, 250, 32), (display.Server == 0 ? "•  " : "   ") + display.TeamA, bodyStyle);
                GUI.Label(new Rect(40, 92, 250, 32), (display.Server == 1 ? "•  " : "   ") + display.TeamB, bodyStyle);
                GUI.Label(new Rect(296, 54, 64, 40), display.PointA.ToString(), scoreStyle);
                GUI.Label(new Rect(296, 88, 64, 40), display.PointB.ToString(), scoreStyle);
                GUI.Label(new Rect(40, 128, 280, 24), display.GamesA + " : " + display.GamesB + " GAME", new GUIStyle(smallStyle) { fontSize = 18 });
            }
            FillUi(new Rect(24, score.yMax + 12, 180, 7), panelColor);
            FillUi(new Rect(24, score.yMax + 12, 180 * Energy / EnergyCapacity, 7), accentColor);
            GUI.Label(new Rect(216, score.yMax + 2, 160, 32), "ENERGI " + (Energy / EnergyCapacity).ToString("P0"), new GUIStyle(smallStyle) { fontSize = 18 });
            if (flowStage != null)
            {
                PanelUi(FlowPanelRect);
                GUI.Label(new Rect(40, 244, 318, 32), flowStage == "Warmup" ? display.Discipline : display.Event, smallStyle);
                GUI.Label(new Rect(40, 284, 318, 76), flowStage == "Warmup" ? display.TeamA + "\nvs " + display.TeamB : flowStage == "Ready" ? (display.Round == null ? "Siap servis" : display.Round + " · Siap servis") : flowStage == "GameEnd" ? "Game selesai" : flowStage == "Interval" ? "Istirahat" : "Ganti sisi lapangan", bodyStyle);
            }
            else GUI.Label(HudNoticeRect, HudNotice, smallStyle);
            if (replaying) return;
            if (TrainingControls)
            {
                MaskUi(StickRect, circleTexture, textColor);
                MaskUi(new Rect(StickRect.x + 4, StickRect.y + 4, StickRect.width - 8, StickRect.height - 8), circleTexture, inkColor);
                Vector2 dot = StickRect.center + analog * new Vector2(65, -65);
                MaskUi(new Rect(dot.x - 27, dot.y - 27, 54, 54), circleTexture, panelColor);
                if (jumpHeld) for (int i = 0; i < shots.Length; i++) DrawGuide(JumpRect.center, ShotRect(i).center);
                for (int i = 0; i < shots.Length; i++) DrawControl(ShotRect(i), (i == 1 ? "LOB" : shots[i].ToUpperInvariant()), ShotPressed(i), ShotPressed(i), 25);
                DrawControl(JumpRect, "LOMPAT", true, jumpHeld, 26);
            }
            if (DebugVisible) GUI.Label(new Rect(24, h - 40, w - 48, 36), ProfileSummary, smallStyle);
            if (Application.isEditor || Debug.isDebugBuild) DrawTester();
        }
    }
}
