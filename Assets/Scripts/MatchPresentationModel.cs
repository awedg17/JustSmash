namespace JustSmash
{
    // Read-only scoreboard for the current court frame. Scoring and challenge rules stay in the match.
    internal readonly struct MatchPresentationModel
    {
        readonly int[] gamePoints;
        readonly bool doubles, resultVisible;
        readonly string player, eventName;
        public string Round { get; }
        public string Opponent { get; }
        public int Server { get; }
        public int Winner { get; }
        public int GameNumber { get; }
        public int PointA { get; }
        public int PointB { get; }
        public int GamesA { get; }
        public int GamesB { get; }
        public string Event => eventName?.ToUpperInvariant() ?? "JUST SMASH OPEN";
        public string Discipline => doubles ? "GANDA PUTRA" : "TUNGGAL PUTRA";
        public string TeamA => player ?? (doubles ? "Kamu + Dimas" : "Kamu");
        public string TeamB
        {
            get
            {
                if (!doubles) return Opponent;
                int space = Opponent.IndexOf(' ');
                return (space < 0 ? Opponent : Opponent.Substring(0, space)) + " + Fajar";
            }
        }
        public string Board => !resultVisible ? $"GAME {GameNumber}\n{PointA} : {PointB}" : $"HASIL\n{GamesA} : {GamesB}";
        public string ResultLine(int game)
        {
            int i = game * 2;
            return "Game " + (game + 1) + "    " + (gamePoints == null || i < 0 || i + 1 >= gamePoints.Length || gamePoints[i] < 0
                ? "Data lama tidak tersedia" : gamePoints[i] + " : " + gamePoints[i + 1]);
        }
        internal MatchPresentationModel(SinglesMatch match, int heldGame, bool doubles, bool resultVisible, string player,
            string opponent, string edition, string round, string difficulty)
        {
            this.doubles = doubles; this.resultVisible = resultVisible; this.player = player; eventName = edition; Round = round;
            Opponent = opponent ?? (difficulty == "Hard" ? "Raka Pradana" : difficulty == "Easy" ? "Bima Santosa" : "Arga Wijaya");
            Server = match?.Server ?? -1; Winner = match?.Winner ?? -1; gamePoints = match?.GamePoints;
            GameNumber = heldGame > 0 ? heldGame : match?.GameNumber ?? 0;
            GamesA = match?.Games[0] ?? 0; GamesB = match?.Games[1] ?? 0;
            int offset = (heldGame - 1) * 2;
            bool recorded = heldGame > 0 && gamePoints != null && offset + 1 < gamePoints.Length && gamePoints[offset] >= 0 && gamePoints[offset + 1] >= 0;
            PointA = recorded ? gamePoints[offset] : match?.Points[0] ?? 0;
            PointB = recorded ? gamePoints[offset + 1] : match?.Points[1] ?? 0;
        }
    }
}
