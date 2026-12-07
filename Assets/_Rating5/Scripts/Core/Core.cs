using UnityEngine;

namespace Rating5
{
    public enum Difficulty { Easy, Medium, Hard }
    public enum CutsceneType { Intro, Ending }

    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string Cutscene = "Cutscene";
        public const string Gameplay = "Gameplay";
        public const string Credits = "Credits";
    }

    /// <summary>Data yang dibawa antar scene.</summary>
    public static class GameSession
    {
        public static Difficulty difficulty = Difficulty.Medium;
        public static CutsceneType cutscene = CutsceneType.Intro;
        public static bool skipCutscene = false;
        public static bool logoShown = false;
        public static bool tutorialShown = false;
        public static float musicVolume = 1f;
        public static float sfxVolume = 1f;

        // Hasil run terakhir (dipakai cutscene ending)
        public static int violations;
        public static int collisions;
    }
}

