using MonkeyKing.Combat;
using MonkeyKing.Data;
using UnityEngine;

namespace MonkeyKing.AI
{
    /// <summary>
    /// Simple readable melee enemy / mini-boss with colorblind-safe telegraphing
    /// (Gold = deflectable, Crimson = unblockable dodge), stagger bar, and optional
    /// illusion identity exposed by Wukong's Huoyan Jinjing (Golden Eye).
    /// </summary>
    public class EnemyController : MonoBehaviour, IDamageable, IGoldenEyeRevealable
    {
        public string enemyName = "Mountain Demon";
        public float maxHealth = 90f;
        public float currentHealth = 90f;
        public float maxPosture = 60f;
        public float posture = 0f;
        public float chaseRange = 14f;
        public float attackRange = 2.6f;
        public float moveSpeed = 3.1f;
        public float attackDamage = 14f;
        public bool isIllusion;

        public Renderer bodyRenderer;
        public Transform playerTarget;

        public bool IsAlive => currentHealth > 0f;
        public Transform Transform => transform;
        public bool IsIllusion => isIllusion;

        private Color _baseColor = new Color(0.58f, 0.22f, 0.24f);
        private float _attackCooldown = 1.4f;
        private float _telegraphTimer;
        private float _staggerTimer;
        private float _revealTimer;
        private AttackTelegraphType _pendingTelegraph = AttackTelegraphType.None;
        private int _attackIndex;

        private void Awake()
        {
            if (bodyRenderer != null && bodyRenderer.material != null)
            {
                _baseColor = bodyRenderer.material.color;
            }
        }

        public bool IsInDangerDodgeWindow()
        {
            return _telegraphTimer > 0f && _telegraphTimer <= 0.28f &&
                   _pendingTelegraph == AttackTelegraphType.CrimsonUnblockable;
        }

        private void Update()
        {
            if (!IsAlive || playerTarget == null) return;

            float dt = Time.deltaTime;
            if (_revealTimer > 0f)
            {
                _revealTimer -= dt;
                if (_revealTimer <= 0f) SetTint(_baseColor);
            }

            if (_staggerTimer > 0f)
            {
                _staggerTimer -= dt;
                SetTint(new Color(0.95f, 0.90f, 0.35f));
                if (_staggerTimer <= 0f)
                {
                    posture = 0f;
                    SetTint(_baseColor);
                }
                return;
            }

            Vector3 toPlayer = playerTarget.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (_telegraphTimer > 0f)
            {
                _telegraphTimer -= dt;
                if (_telegraphTimer <= 0f)
                {
                    PerformStrike();
                }
                return;
            }

            if (dist <= chaseRange && dist > attackRange)
            {
                Vector3 dir = toPlayer.normalized;
                transform.position += dir * (moveSpeed * dt);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation(dir, Vector3.up),
                    dt * 8f
                );
            }
            else if (dist <= attackRange)
            {
                transform.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                _attackCooldown -= dt;
                if (_attackCooldown <= 0f)
                {
                    BeginTelegraph();
                }
            }
        }

        private void BeginTelegraph()
        {
            _attackIndex++;
            // Alternate gold deflectable and crimson unblockable attacks for crisp readability.
            _pendingTelegraph = (_attackIndex % 3 == 0)
                ? AttackTelegraphType.CrimsonUnblockable
                : AttackTelegraphType.GoldDeflectable;
            _telegraphTimer = 0.65f;
            SetTint(_pendingTelegraph == AttackTelegraphType.GoldDeflectable
                ? new Color(1.0f, 0.84f, 0.12f)   // Gold deflect cue
                : new Color(0.95f, 0.18f, 0.18f)); // Crimson dodge cue
        }

        private void PerformStrike()
        {
            SetTint(_baseColor);
            _attackCooldown = 1.65f;

            if (playerTarget != null && Vector3.Distance(transform.position, playerTarget.position) <= attackRange + 0.9f)
            {
                var target = playerTarget.GetComponent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    var info = new DamageInfo
                    {
                        amount = attackDamage,
                        postureDamage = 0f,
                        hitPoint = playerTarget.position,
                        knockbackDir = (playerTarget.position - transform.position).normalized,
                        knockbackForce = 2.0f,
                        telegraphType = _pendingTelegraph,
                        attacker = gameObject
                    };
                    target.ApplyDamage(in info);
                }
            }
            _pendingTelegraph = AttackTelegraphType.None;
        }

        public void ApplyDamage(in DamageInfo info)
        {
            if (!IsAlive) return;

            float mult = isIllusion && _revealTimer > 0f ? 2.5f : 1.0f;
            currentHealth = Mathf.Max(0f, currentHealth - info.amount * mult);
            posture += info.postureDamage;

            transform.position += info.knockbackDir * (info.knockbackForce * 0.25f);

            if (posture >= maxPosture && _staggerTimer <= 0f)
            {
                ApplyPostureBreak(0f);
            }

            if (!IsAlive)
            {
                gameObject.SetActive(false);
            }
        }

        public void ApplyPostureBreak(float extraPosture)
        {
            posture += extraPosture;
            _telegraphTimer = 0f;
            _staggerTimer = 2.0f;
            SetTint(new Color(1f, 0.92f, 0.35f));
        }

        public void RevealByGoldenEye(float durationSeconds)
        {
            if (!isIllusion) return;
            _revealTimer = durationSeconds;
            SetTint(new Color(0.75f, 0.25f, 1.0f)); // Vivid violet reveal highlight
        }

        private void SetTint(Color c)
        {
            if (bodyRenderer != null && bodyRenderer.material != null)
            {
                bodyRenderer.material.color = c;
            }
        }
    }
}
