using UnityEngine;
using MonkeyKing.Data;

namespace MonkeyKing.Combat
{
    public struct DamageInfo
    {
        public float amount;
        public float postureDamage;
        public Vector3 hitPoint;
        public Vector3 knockbackDir;
        public float knockbackForce;
        public AttackTelegraphType telegraphType;
        public GameObject attacker;
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        Transform Transform { get; }
        void ApplyDamage(in DamageInfo info);
    }

    public interface IGoldenEyeRevealable
    {
        bool IsIllusion { get; }
        void RevealByGoldenEye(float durationSeconds);
    }
}
