namespace WindowStrike.Gameplay
{
    public enum WindowStrikeGameMode
    {
        Hard = 0,
        Classic = 1,
        Cheat = 2
    }

    public readonly struct WindowStrikeModeRules
    {
        public WindowStrikeModeRules(
            WindowStrikeGameMode mode,
            string displayName,
            int totalLives,
            int initialReserveLives,
            bool hasUnlimitedLives)
        {
            Mode = mode;
            DisplayName = displayName;
            TotalLives = totalLives;
            InitialReserveLives = initialReserveLives;
            HasUnlimitedLives = hasUnlimitedLives;
        }

        public WindowStrikeGameMode Mode { get; }

        public string DisplayName { get; }

        /// <summary>
        /// Total lives including the currently active life. Zero represents an
        /// unlimited-life mode rather than an empty life pool.
        /// </summary>
        public int TotalLives { get; }

        /// <summary>
        /// Contra.Player stores reserve lives, excluding the active life.
        /// </summary>
        public int InitialReserveLives { get; }

        public bool HasUnlimitedLives { get; }

        public int ApplyLifeLoss(int reserveLives)
        {
            return HasUnlimitedLives ? reserveLives : reserveLives - 1;
        }

        public bool IsGameOver(int reserveLives)
        {
            return !HasUnlimitedLives && reserveLives < 0;
        }

        public static WindowStrikeModeRules For(WindowStrikeGameMode mode)
        {
            switch (mode)
            {
                case WindowStrikeGameMode.Hard:
                    return new WindowStrikeModeRules(mode, "HARD", 1, 0, false);
                case WindowStrikeGameMode.Cheat:
                    return new WindowStrikeModeRules(mode, "CHEAT", 0, 3, true);
                default:
                    return new WindowStrikeModeRules(
                        WindowStrikeGameMode.Classic,
                        "CLASSIC",
                        3,
                        2,
                        false);
            }
        }
    }

    /// <summary>
    /// Process-local run choice. It survives Title -> gameplay scene changes
    /// and is intentionally reset when the application exits.
    /// </summary>
    public static class WindowStrikeRunSettings
    {
        public static WindowStrikeGameMode CurrentMode { get; private set; }
            = WindowStrikeGameMode.Classic;

        public static WindowStrikeModeRules CurrentRules
            => WindowStrikeModeRules.For(CurrentMode);

        public static void SelectMode(WindowStrikeGameMode mode)
        {
            CurrentMode = WindowStrikeModeRules.For(mode).Mode;
        }
    }
}
