using System;
using System.Collections.Generic;
using MonkeyKing.Core;

namespace MonkeyKing.Progression
{
    [Serializable]
    public class AccessibilitySettings
    {
        public int difficultyMode = (int)DifficultyMode.SageBalanced;
        public bool leftHandedLayout;
        public bool reducedScreenShake;
        public bool highContrastTelegraphs = true;
        public float buttonScale = 1.0f;
        public float joystickDeadzone = 0.12f;
    }

    [Serializable]
    public class SaveData
    {
        public int schemaVersion = GameConfig.CurrentSaveSchemaVersion;
        public string profileId;
        public string lastModifiedUtcIso;
        public int highestUnlockedChapter = 1; // Prologue + Ch. 1 free
        public List<string> unlockedSkillIds = new List<string>();
        public List<string> processedPurchaseTokens = new List<string>();
        // Display cache ONLY; authoritative ownership reconciled via Google Play Billing / backend.
        public List<string> cachedEntitlementKeys = new List<string>();
        public AccessibilitySettings accessibility = new AccessibilitySettings();
        public bool pendingCloudSync;
    }
}
