using UnityEngine;

namespace MonkeyKing.Core
{
    public enum DifficultyMode
    {
        PilgrimStory = 0,
        SageBalanced = 1,
        GreatSageChallenge = 2
    }

    /// <summary>
    /// Central runtime constants for landscape Android execution, combat tuning defaults,
    /// and product IDs (display prices always come from Google Play Billing, never hardcoded).
    /// </summary>
    public static class GameConfig
    {
        public const string GameTitle = "Monkey King: Cloud & Iron";
        public const string DefaultPackageId = "com.yourstudio.monkeyking.cloudandiron";
        public const int CurrentSaveSchemaVersion = 1;
        public const int TargetFrameRateCap = 60;
        public const float DefaultHitstopSeconds = 0.055f;
        public const float PerfectDodgeWindowSeconds = 0.18f;

        // Ethical non-consumable Google Play product IDs (configure matching IDs in Play Console).
        public const string ProductUnlockFullStory = "unlock_full_story";
        public const string ProductCosmeticAutumnInk = "cosmetic_autumn_ink";
        public const string ProductCosmeticGoldenLotus = "cosmetic_golden_lotus";

        // Cloud save slot key (non-URL-reserved chars, 1-100 chars for Play Games Services).
        public const string CloudSaveFilename = "wukong_pilgrimage_slot1";

        /// <summary>
        /// Enforces Landscape orientation (Left/Right auto-rotation only) at runtime.
        /// Portrait modes are explicitly disabled.
        /// </summary>
        public static void EnforceLandscapeOrientation()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Application.targetFrameRate = TargetFrameRateCap;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
