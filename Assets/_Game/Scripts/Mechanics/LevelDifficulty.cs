namespace SunnyFishing
{
    public enum Difficulty { Normal, Hard, SuperHard }

    /// <summary>Độ khó theo số màn (GAME_DESIGN luật 14): chia hết cho GameConfig.SuperHardEvery = Siêu khó,
    /// chia hết cho HardEvery = Khó. Số màn tính từ 1; màn lẻ (Index −1) = thường.</summary>
    public static class LevelDifficulty
    {
        public static Difficulty Of(GameConfig config, int levelIndex)
        {
            int n = levelIndex + 1;
            if (levelIndex < 0) return Difficulty.Normal;
            if (config.SuperHardEvery > 0 && n % config.SuperHardEvery == 0) return Difficulty.SuperHard;
            return config.HardEvery > 0 && n % config.HardEvery == 0 ? Difficulty.Hard : Difficulty.Normal;
        }
    }
}
