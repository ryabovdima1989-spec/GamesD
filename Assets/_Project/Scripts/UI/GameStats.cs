using UnityEngine;

namespace BoardGames.UI
{
    public static class GameStats
    {
        public static int GetWins(string gameKey) => PlayerPrefs.GetInt($"Wins_{gameKey}", 0);

        public static void AddWin(string gameKey)
        {
            int cur = GetWins(gameKey);
            PlayerPrefs.SetInt($"Wins_{gameKey}", cur + 1);
            PlayerPrefs.Save();
        }

        // 0 = Легкий (випадковий хід), 1 = Середній (пошук взяття/захисту)
        public static int BotDifficulty
        {
            get => PlayerPrefs.GetInt("Bot_Difficulty", 1);
            set
            {
                PlayerPrefs.SetInt("Bot_Difficulty", Mathf.Clamp(value, 0, 3));
                PlayerPrefs.Save();
            }
        }

        public static string DifficultyLabel => BotDifficulty == 0 ? "Бот: Легкий" : (BotDifficulty == 1 ? "Бот: Середній" : (BotDifficulty == 2 ? "Бот: Тяжко" : "Бот: Дуже тяжко"));
    }
}