using UnityEngine;

namespace MonkeyKing.Data
{
    public enum AttackTelegraphType
    {
        None = 0,
        GoldDeflectable = 1,
        CrimsonUnblockable = 2
    }

    [CreateAssetMenu(fileName = "AttackMove_", menuName = "MonkeyKing/Attack Move Data")]
    public class AttackMoveData : ScriptableObject
    {
        public string moveId = "staff_light_1";
        public string displayName = "Light Staff Strike";
        public float damage = 16f;
        public float postureDamage = 12f;
        public int focusCost = 0;
        public int focusGainOnHit = 1;
        public float range = 2.6f;
        public float arcDegrees = 110f;
        public float duration = 0.30f;
        public float hitTime = 0.12f;
        public float staffLengthMultiplier = 1.0f;
        public float staffThicknessMultiplier = 1.0f;
        public float hitstopSeconds = 0.05f;
        public float forwardLunge = 1.2f;
        public AttackTelegraphType telegraphType = AttackTelegraphType.None;
    }
}
