using UnityEngine;

namespace MonkeyKing.CameraSystem
{
    /// <summary>
    /// Semi-locked landscape action camera tailored for phone readability:
    /// frames Sun Wukong slightly low-center so wide horizontal combat arenas remain clear.
    /// </summary>
    public class DynamicActionCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 6.8f, -10.5f);
        public float followSmooth = 7.5f;
        public float lookAheadHeight = 1.2f;
        public bool reducedShake;

        private Vector3 _velocity;

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = target.position + offset;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, 1f / Mathf.Max(1f, followSmooth));
            Vector3 lookPoint = target.position + Vector3.up * lookAheadHeight;
            transform.LookAt(lookPoint);
        }
    }
}
