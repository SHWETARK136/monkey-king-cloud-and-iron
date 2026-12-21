using System;
using System.Collections;
using MonkeyKing.Combat;
using MonkeyKing.Core;
using MonkeyKing.Data;
using UnityEngine;

namespace MonkeyKing.Player
{
    /// <summary>
    /// Core Sun Wukong gameplay controller: responsive 3D movement, 4-hit Ruyi Jingu Bang combo,
    /// Size-Shift heavy finisher, Perfect Cloud-Dodge decoy burst, Staff-Parry deflect with hitstop,
    /// 72 Bian transformation toggle (Stone Ape / Wind Cicada), Golden Eye reveal pulse,
    /// Gourd heal, and Companion Assist trigger.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class WukongController : MonoBehaviour, IDamageable
    {
        [Header("References (Auto-assigned by bootstrap if empty)")]
        public TouchInputRouter inputRouter;
        public Transform cameraTransform;
        public Transform staffPivot;
        public Transform staffMesh;
        public Renderer bodyRenderer;

        [Header("Core Stats")]
        public float maxHealth = 120f;
        public float currentHealth = 120f;
        public float moveSpeed = 7.2f;
        public float turnSpeed = 14f;
        public float gravity = -22f;

        [Header("Focus, Spirit & Gourd")]
        public int maxFocusPips = 3;
        public int focusPips = 1;
        public float maxSpirit = 100f;
        public float currentSpirit = 60f;
        public int gourdCharges = 3;
        public int maxGourdCharges = 3;
        public float companionCharge = 100f; // 0..100

        [Header("Combat Feel")]
        public float dodgeSpeed = 14f;
        public float dodgeDuration = 0.24f;
        public float dodgeCooldown = 0.45f;
        public float goldenEyeRadius = 11f;
        public float goldenEyeCooldown = 4.0f;
        public DifficultyMode difficultyMode = DifficultyMode.SageBalanced;

        [Header("Transformations")]
        public TransformationFormId selectedForm = TransformationFormId.StoneApe;
        public TransformationFormId activeForm = TransformationFormId.None;

        public bool IsAlive => currentHealth > 0f;
        public Transform Transform => transform;
        public bool IsDodging => _dodgeTimer > 0f;
        public bool IsDeflectWindowActive => _parryWindowTimer > 0f;

        public event Action OnHudChanged;
        public event Action<string> OnFeedbackBanner;

        private CharacterController _cc;
        private Vector3 _baseStaffScale = new Vector3(0.14f, 1.4f, 0.14f);
        private Vector3 _baseBodyScale = Vector3.one;
        private Color _baseBodyColor = new Color(0.88f, 0.62f, 0.18f);

        private float _verticalVelocity;
        private float _attackTimer;
        private float _attackDuration;
        private float _attackHitTime;
        private bool _attackHitFired;
        private int _comboStep;
        private float _comboResetTimer;
        private bool _bufferedLight;
        private bool _bufferedHeavy;

        private float _dodgeTimer;
        private float _dodgeCooldownTimer;
        private Vector3 _dodgeDir;
        private float _parryWindowTimer;
        private float _activeFormTimer;
        private float _goldenEyeCooldownTimer;
        private float _hitstopTimer;
        private float _invulnTimer;

        private readonly Collider[] _overlapBuffer = new Collider[16];
        private AttackMoveData _currentMove;
        private AttackMoveData[] _lightCombo;
        private AttackMoveData _heavyFinisher;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _baseBodyScale = transform.localScale;
            if (staffMesh != null) _baseStaffScale = staffMesh.localScale;
            if (bodyRenderer != null && bodyRenderer.material != null)
            {
                _baseBodyColor = bodyRenderer.material.color;
            }
            BuildDefaultMovesIfMissing();
        }

        private void BuildDefaultMovesIfMissing()
        {
            _lightCombo = new[]
            {
                MakeMove("staff_l1", "Swift Sweep", 14f, 10f, 0, 0, 2.7f, 120f, 0.26f, 0.10f, 1.05f, 1.0f, 0.04f, 1.2f),
                MakeMove("staff_l2", "Backhand Arc", 16f, 12f, 0, 0, 2.8f, 125f, 0.28f, 0.11f, 1.15f, 1.0f, 0.04f, 1.4f),
                MakeMove("staff_l3", "Whirling Jab", 18f, 15f, 0, 1, 3.2f, 90f, 0.30f, 0.12f, 1.35f, 1.15f, 0.05f, 1.8f),
                MakeMove("staff_l4", "Cloud Breaker", 26f, 24f, 0, 1, 3.6f, 150f, 0.38f, 0.16f, 1.55f, 1.35f, 0.065f, 2.2f)
            };
            _heavyFinisher = MakeMove(
                "staff_heavy", "Thousand-Jin Extend", 38f, 40f, 1, 0, 5.2f, 140f, 0.44f, 0.18f, 2.5f, 2.1f, 0.075f, 2.6f
            );
        }

        private static AttackMoveData MakeMove(
            string id, string label, float dmg, float posture, int fCost, int fGain,
            float range, float arc, float dur, float hitT, float sLen, float sThick, float hitstop, float lunge)
        {
            var m = ScriptableObject.CreateInstance<AttackMoveData>();
            m.moveId = id;
            m.displayName = label;
            m.damage = dmg;
            m.postureDamage = posture;
            m.focusCost = fCost;
            m.focusGainOnHit = fGain;
            m.range = range;
            m.arcDegrees = arc;
            m.duration = dur;
            m.hitTime = hitT;
            m.staffLengthMultiplier = sLen;
            m.staffThicknessMultiplier = sThick;
            m.hitstopSeconds = hitstop;
            m.forwardLunge = lunge;
            return m;
        }

        private void Update()
        {
            if (!IsAlive || inputRouter == null) return;

            if (_hitstopTimer > 0f)
            {
                _hitstopTimer -= Time.unscaledDeltaTime;
                return;
            }

            float dt = Time.deltaTime;
            TickTimers(dt);
            HandleActionInputs();
            HandleMovement(dt);
            HandleAttackExecution(dt);
            UpdateVisualStaff(dt);
        }

        private void TickTimers(float dt)
        {
            if (_dodgeCooldownTimer > 0f) _dodgeCooldownTimer -= dt;
            if (_parryWindowTimer > 0f) _parryWindowTimer -= dt;
            if (_goldenEyeCooldownTimer > 0f) _goldenEyeCooldownTimer -= dt;
            if (_invulnTimer > 0f) _invulnTimer -= dt;

            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f) _comboStep = 0;
            }

            if (activeForm != TransformationFormId.None)
            {
                _activeFormTimer -= dt;
                if (_activeFormTimer <= 0f) EndTransformation();
            }
            else
            {
                currentSpirit = Mathf.Min(maxSpirit, currentSpirit + dt * 3.5f);
            }

            companionCharge = Mathf.Min(100f, companionCharge + dt * 4.5f);
        }

        private void HandleActionInputs()
        {
            if (inputRouter.HealPressed && gourdCharges > 0 && currentHealth < maxHealth)
            {
                gourdCharges--;
                currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * 0.45f);
                OnFeedbackBanner?.Invoke("Gourd of Calm Waters");
                OnHudChanged?.Invoke();
            }

            if (inputRouter.GoldenEyePressed && _goldenEyeCooldownTimer <= 0f)
            {
                TriggerGoldenEyePulse();
            }

            if (inputRouter.TransformPressed)
            {
                ToggleTransformation();
            }

            if (inputRouter.CompanionPressed && companionCharge >= 100f)
            {
                TriggerCompanionAssist();
            }

            if (inputRouter.DodgePressed && _dodgeCooldownTimer <= 0f && _dodgeTimer <= 0f)
            {
                StartDodge();
            }

            if (inputRouter.LightPressed)
            {
                if (_attackTimer > 0f) _bufferedLight = true;
                else StartLightCombo();
            }

            if (inputRouter.HeavyPressed)
            {
                if (_attackTimer > 0f) _bufferedHeavy = true;
                else StartHeavyOrParry();
            }

            // Story accessibility helper: holding Light widens deflect preparation briefly.
            if (inputRouter.LightHeld && _attackTimer <= 0f)
            {
                _parryWindowTimer = Mathf.Max(_parryWindowTimer, 0.14f);
            }
        }

        private void HandleMovement(float dt)
        {
            Vector3 desiredDir = GetCameraRelativeDirection(inputRouter.MoveAxis);

            if (_dodgeTimer > 0f)
            {
                _dodgeTimer -= dt;
                _cc.Move((_dodgeDir * dodgeSpeed + Vector3.up * _verticalVelocity) * dt);
            }
            else
            {
                float speedMult = activeForm == TransformationFormId.WindCicada ? 1.45f
                                : activeForm == TransformationFormId.StoneApe ? 0.85f : 1.0f;
                float moveFactor = _attackTimer > 0f ? 0.25f : 1.0f;
                Vector3 horiz = desiredDir * (moveSpeed * speedMult * moveFactor);

                if (desiredDir.sqrMagnitude > 0.01f && _attackTimer <= 0f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * dt);
                }

                if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
                _verticalVelocity += gravity * dt;

                _cc.Move((horiz + Vector3.up * _verticalVelocity) * dt);
            }
        }

        private Vector3 GetCameraRelativeDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.001f) return Vector3.zero;
            if (cameraTransform == null) return new Vector3(input.x, 0f, input.y).normalized;

            Vector3 fwd = cameraTransform.forward;
            fwd.y = 0f;
            fwd.Normalize();
            Vector3 right = cameraTransform.right;
            right.y = 0f;
            right.Normalize();
            return (fwd * input.y + right * input.x).normalized;
        }

        private void StartDodge()
        {
            Vector3 inputDir = GetCameraRelativeDirection(inputRouter.MoveAxis);
            _dodgeDir = inputDir.sqrMagnitude > 0.01f ? inputDir : transform.forward;
            transform.rotation = Quaternion.LookRotation(_dodgeDir, Vector3.up);
            _dodgeTimer = dodgeDuration;
            _dodgeCooldownTimer = dodgeCooldown;
            _attackTimer = 0f;
            _invulnTimer = dodgeDuration + (difficultyMode == DifficultyMode.PilgrimStory ? 0.16f : 0.06f);

            // Detect imminent crimson attacks to trigger Perfect Cloud-Dodge ("Phantom Hair").
            int count = Physics.OverlapSphereNonAlloc(transform.position, 4.5f, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                var enemy = _overlapBuffer[i].GetComponent<MonkeyKing.AI.EnemyController>();
                if (enemy != null && enemy.IsInDangerDodgeWindow())
                {
                    focusPips = Mathf.Min(maxFocusPips, focusPips + 1);
                    currentSpirit = Mathf.Min(maxSpirit, currentSpirit + 15f);
                    OnFeedbackBanner?.Invoke("Phantom Hair! +1 Focus");
                    SpawnDecoyFlash(transform.position);
                    OnHudChanged?.Invoke();
                    break;
                }
            }
        }

        private void StartLightCombo()
        {
            _currentMove = _lightCombo[_comboStep % _lightCombo.Length];
            _comboStep = (_comboStep + 1) % _lightCombo.Length;
            _comboResetTimer = 1.1f;
            BeginMove(_currentMove);
        }

        private void StartHeavyOrParry()
        {
            _parryWindowTimer = difficultyMode == DifficultyMode.PilgrimStory ? 0.34f : 0.24f;
            if (focusPips >= _heavyFinisher.focusCost)
            {
                focusPips -= _heavyFinisher.focusCost;
                _currentMove = _heavyFinisher;
                BeginMove(_currentMove);
                OnFeedbackBanner?.Invoke("Ruyi Jingu Bang — Extend!");
                OnHudChanged?.Invoke();
            }
            else
            {
                StartLightCombo();
            }
        }

        private void BeginMove(AttackMoveData move)
        {
            _attackTimer = move.duration;
            _attackDuration = move.duration;
            _attackHitTime = move.hitTime;
            _attackHitFired = false;
            _bufferedLight = false;
            _bufferedHeavy = false;
            _cc.Move(transform.forward * (move.forwardLunge * 0.28f));
        }

        private void HandleAttackExecution(float dt)
        {
            if (_attackTimer <= 0f) return;

            _attackTimer -= dt;
            float elapsed = _attackDuration - _attackTimer;

            if (!_attackHitFired && elapsed >= _attackHitTime && _currentMove != null)
            {
                _attackHitFired = true;
                ExecuteHitCheck(_currentMove);
            }

            if (_attackTimer <= 0f)
            {
                if (_bufferedHeavy) StartHeavyOrParry();
                else if (_bufferedLight) StartLightCombo();
            }
        }

        private void ExecuteHitCheck(AttackMoveData move)
        {
            float formMult = activeForm == TransformationFormId.StoneApe ? 1.55f
                           : activeForm == TransformationFormId.WindCicada ? 0.85f : 1.0f;

            Vector3 origin = transform.position + Vector3.up * 1.0f;
            int count = Physics.OverlapSphereNonAlloc(origin, move.range, _overlapBuffer);
            bool hitAny = false;

            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col.gameObject == gameObject) continue;

                var dmgTarget = col.GetComponentInParent<IDamageable>();
                if (dmgTarget == null || !dmgTarget.IsAlive) continue;

                Vector3 toTarget = dmgTarget.Transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, toTarget) > move.arcDegrees * 0.65f)
                    continue;

                var info = new DamageInfo
                {
                    amount = move.damage * formMult,
                    postureDamage = move.postureDamage * formMult,
                    hitPoint = col.ClosestPoint(origin),
                    knockbackDir = toTarget.normalized,
                    knockbackForce = move.focusCost > 0 ? 4.5f : 1.8f,
                    attacker = gameObject
                };

                dmgTarget.ApplyDamage(in info);
                hitAny = true;
            }

            if (hitAny)
            {
                _hitstopTimer = move.hitstopSeconds;
                currentSpirit = Mathf.Min(maxSpirit, currentSpirit + 8f);
                if (move.focusGainOnHit > 0 && focusPips < maxFocusPips)
                {
                    focusPips = Mathf.Min(maxFocusPips, focusPips + move.focusGainOnHit);
                }
                OnHudChanged?.Invoke();
            }
        }

        private void UpdateVisualStaff(float dt)
        {
            if (staffPivot == null || staffMesh == null) return;

            float t = _attackTimer > 0f && _attackDuration > 0f ? 1f - (_attackTimer / _attackDuration) : 0f;
            float swingAngle = _attackTimer > 0f ? Mathf.Lerp(-68f, 74f, t) : 16f;
            staffPivot.localRotation = Quaternion.Slerp(
                staffPivot.localRotation,
                Quaternion.Euler(12f, swingAngle, 6f),
                dt * 24f
            );

            Vector3 targetScale = _baseStaffScale;
            if (_attackTimer > 0f && _currentMove != null)
            {
                targetScale = new Vector3(
                    _baseStaffScale.x * _currentMove.staffThicknessMultiplier,
                    _baseStaffScale.y * _currentMove.staffLengthMultiplier,
                    _baseStaffScale.z * _currentMove.staffThicknessMultiplier
                );
            }
            staffMesh.localScale = Vector3.Lerp(staffMesh.localScale, targetScale, dt * 18f);
        }

        public void TriggerGoldenEyePulse()
        {
            _goldenEyeCooldownTimer = goldenEyeCooldown;
            int count = Physics.OverlapSphereNonAlloc(transform.position, goldenEyeRadius, _overlapBuffer);
            int revealed = 0;
            for (int i = 0; i < count; i++)
            {
                var rev = _overlapBuffer[i].GetComponentInParent<IGoldenEyeRevealable>();
                if (rev != null)
                {
                    rev.RevealByGoldenEye(5.0f);
                    revealed++;
                }
            }
            OnFeedbackBanner?.Invoke(revealed > 0
                ? $"Huoyan Jinjing! {revealed} illusion(s) exposed"
                : "Huoyan Jinjing pulse");
        }

        public void ToggleTransformation()
        {
            if (activeForm != TransformationFormId.None)
            {
                EndTransformation();
                return;
            }

            // Cycle between Stone Ape & Wind Cicada in MVP if Spirit is ready.
            if (currentSpirit < 35f)
            {
                OnFeedbackBanner?.Invoke("Need more Spirit to transform");
                return;
            }

            currentSpirit -= 35f;
            activeForm = selectedForm;
            selectedForm = selectedForm == TransformationFormId.StoneApe
                ? TransformationFormId.WindCicada
                : TransformationFormId.StoneApe;
            _activeFormTimer = 8f;

            if (activeForm == TransformationFormId.StoneApe)
            {
                transform.localScale = _baseBodyScale * 1.45f;
                SetBodyColor(new Color(0.55f, 0.50f, 0.45f));
                OnFeedbackBanner?.Invoke("72 Bian: Stone Ape!");
            }
            else
            {
                transform.localScale = _baseBodyScale * 0.65f;
                SetBodyColor(new Color(0.35f, 0.85f, 0.72f));
                OnFeedbackBanner?.Invoke("72 Bian: Wind Cicada!");
            }
            OnHudChanged?.Invoke();
        }

        private void EndTransformation()
        {
            activeForm = TransformationFormId.None;
            transform.localScale = _baseBodyScale;
            SetBodyColor(_baseBodyColor);
            OnHudChanged?.Invoke();
        }

        private void TriggerCompanionAssist()
        {
            companionCharge = 0f;
            int count = Physics.OverlapSphereNonAlloc(transform.position, 6.5f, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                var target = _overlapBuffer[i].GetComponentInParent<IDamageable>();
                if (target != null && target != (IDamageable)this && target.IsAlive)
                {
                    var info = new DamageInfo
                    {
                        amount = 28f,
                        postureDamage = 35f,
                        hitPoint = target.Transform.position,
                        knockbackDir = (target.Transform.position - transform.position).normalized,
                        knockbackForce = 5f,
                        attacker = gameObject
                    };
                    target.ApplyDamage(in info);
                }
            }
            OnFeedbackBanner?.Invoke("Bajie Assist: Earth-Shaker Slam!");
            OnHudChanged?.Invoke();
        }

        public void ApplyDamage(in DamageInfo info)
        {
            if (!IsAlive || _invulnTimer > 0f) return;

            // Staff-Parry / Deflect against Gold attacks.
            if (info.telegraphType == AttackTelegraphType.GoldDeflectable && IsDeflectWindowActive)
            {
                focusPips = Mathf.Min(maxFocusPips, focusPips + 1);
                currentSpirit = Mathf.Min(maxSpirit, currentSpirit + 18f);
                _hitstopTimer = GameConfig.DefaultHitstopSeconds;
                OnFeedbackBanner?.Invoke("Staff Deflect! +1 Focus");
                if (info.attacker != null)
                {
                    var attackerEnemy = info.attacker.GetComponent<MonkeyKing.AI.EnemyController>();
                    if (attackerEnemy != null) attackerEnemy.ApplyPostureBreak(45f);
                }
                OnHudChanged?.Invoke();
                return;
            }

            float dmgMult = difficultyMode == DifficultyMode.PilgrimStory ? 0.55f
                          : difficultyMode == DifficultyMode.GreatSageChallenge ? 1.35f : 1.0f;
            if (activeForm == TransformationFormId.StoneApe) dmgMult *= 0.6f;

            currentHealth = Mathf.Max(0f, currentHealth - info.amount * dmgMult);
            OnHudChanged?.Invoke();

            if (!IsAlive)
            {
                OnFeedbackBanner?.Invoke("Defeated — Tap Respawn at Shrine");
            }
        }

        public void RespawnAtShrine()
        {
            currentHealth = maxHealth;
            gourdCharges = maxGourdCharges;
            focusPips = 1;
            EndTransformation();
            transform.position = Vector3.zero;
            OnFeedbackBanner?.Invoke("Restored at Mountain Shrine");
            OnHudChanged?.Invoke();
        }

        private void SetBodyColor(Color c)
        {
            if (bodyRenderer != null && bodyRenderer.material != null)
                bodyRenderer.material.color = c;
        }

        private void SpawnDecoyFlash(Vector3 pos)
        {
            var decoy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            decoy.name = "PhantomHairDecoy";
            decoy.transform.position = pos + Vector3.up * 0.9f;
            decoy.transform.localScale = new Vector3(0.75f, 0.85f, 0.75f);
            var col = decoy.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var rend = decoy.GetComponent<Renderer>();
            if (rend != null) rend.material.color = new Color(1f, 0.88f, 0.25f);
            StartCoroutine(FadeAndDestroy(decoy, 0.45f));
        }

        private static IEnumerator FadeAndDestroy(GameObject go, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (go != null) Destroy(go);
        }
    }
}
