using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HexapodRobot
{
    /// <summary>
    /// Ultra-smooth 360-degree orbital EVA follow camera.
    /// Uses a heavily low-pass-filtered target pose so micro-tilts and footsteps
    /// on bumpy space station hardware never cause camera vibration.
    /// </summary>
    public class HexapodCameraFollow : MonoBehaviour
    {
        public Transform target;
        public float lookAtHeightOffset = 0.25f;
        public float distance = 4.4f;
        public float minDistance = 2.0f;
        public float maxDistance = 12.0f;
        public float pitchDeg = 24f;
        public float yawOffsetDeg = 0f;
        public float positionSmoothTime = 0.16f;
        public float frameRotationSmooth = 4.2f;
        public float orbitSensitivity = 0.26f;
        public float zoomSensitivity = 0.7f;

        private Vector3 _smoothedTargetPos;
        private Vector3 _targetPosVel;
        private Quaternion _smoothedTargetRot = Quaternion.identity;
        private bool _initialized;

        private void LateUpdate()
        {
            if (target == null)
            {
                HexapodController found = FindAnyObjectByType<HexapodController>();
                if (found != null) target = found.transform;
                else return;
            }

            if (!_initialized)
            {
                _smoothedTargetPos = target.position;
                _smoothedTargetRot = target.rotation;
                _initialized = true;
            }

            HandleOrbitAndZoom();

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Smoothly filter BOTH the target's position and rotation before computing the camera boom.
            // This completely isolates the camera from high-frequency footstep/bump micro-jitter.
            _smoothedTargetPos = Vector3.SmoothDamp(_smoothedTargetPos, target.position, ref _targetPosVel, positionSmoothTime);
            _smoothedTargetRot = Quaternion.Slerp(_smoothedTargetRot, target.rotation, 1f - Mathf.Exp(-frameRotationSmooth * dt));

            Vector3 smoothedUp = _smoothedTargetRot * Vector3.up;
            Quaternion orbitRot = _smoothedTargetRot * Quaternion.Euler(pitchDeg, yawOffsetDeg, 0f);

            Vector3 pivot = _smoothedTargetPos + smoothedUp * lookAtHeightOffset;
            Vector3 desiredPos = pivot - (orbitRot * Vector3.forward) * distance;

            transform.position = desiredPos;

            Vector3 lookDir = (pivot - transform.position).normalized;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(lookDir, smoothedUp);
            }
        }

        private void HandleOrbitAndZoom()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    yawOffsetDeg += delta.x * orbitSensitivity;
                    pitchDeg = Mathf.Clamp(pitchDeg - delta.y * orbitSensitivity, 6f, 75f);
                }

                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * zoomSensitivity * 0.5f, minDistance, maxDistance);
                }
            }
#else
            if (Input.GetMouseButton(1))
            {
                yawOffsetDeg += Input.GetAxis("Mouse X") * 3.5f;
                pitchDeg = Mathf.Clamp(pitchDeg - Input.GetAxis("Mouse Y") * 3.5f, 6f, 75f);
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                distance = Mathf.Clamp(distance - scroll * zoomSensitivity * 4f, minDistance, maxDistance);
            }
#endif
        }
    }
}
