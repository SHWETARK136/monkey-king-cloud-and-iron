using UnityEngine;

namespace MonkeyKing.Player
{
    /// <summary>
    /// Aggregates landscape touch HUD input (virtual joystick + thumb arc buttons)
    /// alongside keyboard fallback so the game plays immediately inside Unity Editor.
    /// </summary>
    public class TouchInputRouter : MonoBehaviour
    {
        public Vector2 MoveAxis { get; private set; }
        public bool LightPressed { get; private set; }
        public bool HeavyPressed { get; private set; }
        public bool DodgePressed { get; private set; }
        public bool TransformPressed { get; private set; }
        public bool GoldenEyePressed { get; private set; }
        public bool HealPressed { get; private set; }
        public bool CompanionPressed { get; private set; }
        public bool LightHeld { get; private set; }
        public bool LockOnTogglePressed { get; private set; }

        private Vector2 _touchMoveAxis;
        private bool _pendingLight;
        private bool _pendingHeavy;
        private bool _pendingDodge;
        private bool _pendingTransform;
        private bool _pendingGoldenEye;
        private bool _pendingHeal;
        private bool _pendingCompanion;
        private bool _pendingLockOn;
        private bool _touchLightHeld;

        public void SetTouchMoveAxis(Vector2 axis)
        {
            _touchMoveAxis = Vector2.ClampMagnitude(axis, 1f);
        }

        public void TriggerLightDown() { _pendingLight = true; _touchLightHeld = true; }
        public void TriggerLightUp() { _touchLightHeld = false; }
        public void TriggerHeavy() { _pendingHeavy = true; }
        public void TriggerDodge() { _pendingDodge = true; }
        public void TriggerTransform() { _pendingTransform = true; }
        public void TriggerGoldenEye() { _pendingGoldenEye = true; }
        public void TriggerHeal() { _pendingHeal = true; }
        public void TriggerCompanion() { _pendingCompanion = true; }
        public void TriggerLockOnToggle() { _pendingLockOn = true; }

        private void Update()
        {
            Vector2 kbMove = new Vector2(
                (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) -
                (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f),
                (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) -
                (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f)
            );
            if (kbMove.sqrMagnitude > 1f) kbMove.Normalize();

            MoveAxis = _touchMoveAxis.sqrMagnitude > 0.001f ? _touchMoveAxis : kbMove;

            LightPressed = _pendingLight || Input.GetKeyDown(KeyCode.J);
            HeavyPressed = _pendingHeavy || Input.GetKeyDown(KeyCode.K);
            DodgePressed = _pendingDodge || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift);
            TransformPressed = _pendingTransform || Input.GetKeyDown(KeyCode.L);
            GoldenEyePressed = _pendingGoldenEye || Input.GetKeyDown(KeyCode.E);
            HealPressed = _pendingHeal || Input.GetKeyDown(KeyCode.Q);
            CompanionPressed = _pendingCompanion || Input.GetKeyDown(KeyCode.R);
            LockOnTogglePressed = _pendingLockOn || Input.GetKeyDown(KeyCode.Tab);
            LightHeld = _touchLightHeld || Input.GetKey(KeyCode.J);

            _pendingLight = false;
            _pendingHeavy = false;
            _pendingDodge = false;
            _pendingTransform = false;
            _pendingGoldenEye = false;
            _pendingHeal = false;
            _pendingCompanion = false;
            _pendingLockOn = false;
        }
    }
}
