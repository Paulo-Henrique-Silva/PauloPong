using PauloPong.Library.Storage;
using System;

namespace PauloPong.Core
{
    /// <summary>How strong the computer player is.</summary>
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard,
        Insane,
    }

    /// <summary>
    /// Player options and statistics, saved between sessions.
    /// </summary>
    public sealed class GameSettings
    {
        private const string StorageKey = "settings";
        private static readonly JsonStorage s_storage = new("PauloPong");
        private static GameSettings s_current;

        /// <summary>Settings in use. Loaded from disk on first access.</summary>
        public static GameSettings Current => s_current ??= s_storage.Load<GameSettings>(StorageKey).Sanitize();

        /// <summary>Allowed values for <see cref="PointsToWin"/>.</summary>
        public static readonly int[] PointsOptions = [3, 5, 7, 11, 15];

        // ---- Options ----
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;
        public int PointsToWin { get; set; } = 7;
        public bool PowerUpsEnabled { get; set; } = true;
        public bool IsMuted { get; set; }

        // ---- Statistics ----
        public int BestRally { get; set; }
        public int MatchesPlayed { get; set; }
        public int WinsVsCpu { get; set; }
        public int LossesVsCpu { get; set; }

        /// <summary>Writes the settings to disk.</summary>
        public void Save() => s_storage.Save(StorageKey, this);

        /// <summary>Moves to the next difficulty, wrapping around.</summary>
        public void CycleDifficulty()
        {
            int count = Enum.GetValues<Difficulty>().Length;
            Difficulty = (Difficulty)(((int)Difficulty + 1) % count);
        }

        /// <summary>Moves to the next "points to win" option, wrapping around.</summary>
        public void CyclePointsToWin()
        {
            int index = Array.IndexOf(PointsOptions, PointsToWin);
            PointsToWin = PointsOptions[(index + 1) % PointsOptions.Length];
        }

        // Protects against hand-edited or old save files.
        private GameSettings Sanitize()
        {
            if (!Enum.IsDefined(Difficulty)) Difficulty = Difficulty.Normal;
            if (Array.IndexOf(PointsOptions, PointsToWin) < 0) PointsToWin = 7;
            BestRally = Math.Max(0, BestRally);
            return this;
        }
    }
}
