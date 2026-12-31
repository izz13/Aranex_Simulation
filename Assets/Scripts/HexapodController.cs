using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HexapodRobot
{
    public enum HexapodGaitMode
    {
        Tripod, // 3 legs move at once (FL+MR+RL, then FR+ML+RR) - fast & agile
        Ripple  // 1-2 non-adjacent legs move at once - steady & insect-like
    }

    /// <summary>
    /// Smooth 360-degree magnetic-foot hexapod controller for crawling across
    /// complex multi-level exterior space station geometry without getting stuck
    /// or jittering on 90-degree corners.
    /// </summary>
    [RequireComponent(typeof(HexapodBuilder))]
    public class HexapodController : MonoBehaviour
    {
        [Header("Locomotion")]
        public float walkSpeed = 2.6f;
        public float sprintMultiplier = 1.65f;
        public float strafeSpeed = 2.0f;
        public float turnSpeedDeg = 100f;
        public float acceleration = 9f;
        public float deceleration = 11f;

        [Header("Body Posture & Magnetic Grip")]
        public float defaultRideHeight = 0.44f;
        public float minRideHeight = 0.24f;
        public float maxRideHeight = 0.62f;
        public float heightAdjustSpeed = 0.5f;
        public float bodyHeightSmooth = 10f;
        public float normalFilterSmooth = 7.5f;
        public float bodyAlignSmooth = 9.0f;
        public float bodyLeanSmooth = 8f;
        public float walkBobAmplitude = 0.012f;

        [Header("Gait Settings")]
        public HexapodGaitMode gaitMode = HexapodGaitMode.Tripod;
        public float stepTriggerDistance = 0.24f;
        public float settleTriggerDistance = 0.10f;
        public float stepDuration = 0.19f;
        public float stepHeight = 0.17f;
        public float velocityLeadFactor = 0.48f;

        [Header("Magnetic Surface Detection")]
        public LayerMask groundLayers = ~(1 << 2); // Everything except Ignore Raycast (layer 2)
        public float raycastStartHeight = 1.15f;
        public float raycastDistance = 4.5f;
        public float chassisCollisionRadius = 0.22f;

        // Runtime references
        private HexapodBuilder _builder;
        private Transform _chassis;
        private HexapodLegIK[] _legs;
        private SphereCollider _chassisCollider;
        private readonly Collider[] _overlapBuffer = new Collider[16];

        // Motion & smooth surface-normal state
        private Vector3 _currentWorldVelocity;
        private float _currentTurnSpeedDeg;
        private float _currentRideHeight;
        private Vector3 _smoothedSurfaceNormal = Vector3.up;
        private Vector3 _cornerHintNormal;
        private float _cornerHintWeight;
        private Vector3 _lastSafePos;
        private Vector3 _lastSafeNormal = Vector3.up;
        private int _lastTripodGroup = 1;
        private float _gaitClock;
        private bool _initialized;

        // Public telemetry for HUD / Camera
        public float CurrentSpeed => _currentWorldVelocity.magnitude;
        public float CurrentRideHeight => _currentRideHeight;
        public int GroundedLegCount
        {
            get
            {
                if (_legs == null) return 0;
                int count = 0;
                for (int i = 0; i < _legs.Length; i++)
                {
                    if (!_legs[i].isStepping && _legs[i].isGrounded) count++;
                }
                return count;
            }
        }

        private void Awake()
        {
            _builder = GetComponent<HexapodBuilder>();
            _currentRideHeight = defaultRideHeight;
        }

        private void Start()
        {
            InitializeRig();
        }

        public void InitializeRig()
        {
            if (_builder == null)
                _builder = GetComponent<HexapodBuilder>();
            if (_currentRideHeight <= 0.01f)
                _currentRideHeight = defaultRideHeight;

            Transform existingChassis = transform.Find("Chassis");
            HexapodLegIK[] existingLegs = GetComponentsInChildren<HexapodLegIK>();

            if (existingChassis != null && existingLegs.Length == 6)
            {
                _chassis = existingChassis;
                _legs = existingLegs;
            }
            else
            {
                (_chassis, _legs) = _builder.BuildHexapod();
            }

            // Put robot on Ignore Raycast (layer 2) and attach a lightweight SphereCollider
            // for solid-body depenetration without intercepting our own foot raycasts.
            gameObject.layer = 2;
            groundLayers &= ~(1 << 2);
            _chassisCollider = GetComponent<SphereCollider>();
            if (_chassisCollider == null)
                _chassisCollider = gameObject.AddComponent<SphereCollider>();
            _chassisCollider.radius = chassisCollisionRadius;
            _chassisCollider.center = new Vector3(0f, 0.05f, 0f);
            _chassisCollider.isTrigger = false;

            Vector3 avgGround = Vector3.zero;
            Vector3 avgNormal = Vector3.zero;
            int hitCount = 0;

            for (int i = 0; i < _legs.Length; i++)
            {
                Vector3 ideal = ComputeGroundTarget(_legs[i], Vector3.zero, 0f, out Vector3 normal, out bool hit);
                _legs[i].currentFootWorldPos = ideal;
                _legs[i].stepStartWorldPos = ideal;
                _legs[i].stepTargetWorldPos = ideal;
                _legs[i].desiredWorldPos = ideal;
                _legs[i].groundNormal = normal;
                _legs[i].isGrounded = hit;
                _legs[i].isStepping = false;
                _legs[i].stepProgress = 0f;

                if (hit)
                {
                    avgGround += ideal;
                    avgNormal += normal;
                    hitCount++;
                }
            }

            if (hitCount > 0)
            {
                avgGround /= hitCount;
                avgNormal.Normalize();
                transform.rotation = Quaternion.FromToRotation(transform.up, avgNormal) * transform.rotation;
                transform.position = avgGround + transform.up * _currentRideHeight;
                _smoothedSurfaceNormal = avgNormal;
                _lastSafePos = transform.position;
                _lastSafeNormal = avgNormal;
            }
            else
            {
                _smoothedSurfaceNormal = transform.up;
                _lastSafePos = transform.position;
                _lastSafeNormal = transform.up;
            }

            SolveAllLegs();
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized || _legs == null || _legs.Length == 0)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            ReadInput(dt, out float forwardInput, out float strafeInput, out float turnInput, out bool sprint);
            UpdateLocomotion(dt, forwardInput, strafeInput, turnInput, sprint);
            UpdateDesiredFootTargets();
            UpdateGait(dt, sprint);
            UpdateBodyPose(dt, forwardInput, strafeInput);
            SolveAllLegs();
        }

        private void ReadInput(float dt, out float forward, out float strafe, out float turn, out bool sprint)
        {
            forward = 0f;
            strafe = 0f;
            turn = 0f;
            sprint = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) forward += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) forward -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) turn += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) turn -= 1f;
                if (kb.eKey.isPressed) strafe += 1f;
                if (kb.qKey.isPressed) strafe -= 1f;
                sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

                if (kb.rKey.isPressed)
                    _currentRideHeight = Mathf.Clamp(_currentRideHeight + heightAdjustSpeed * dt, minRideHeight, maxRideHeight);
                if (kb.fKey.isPressed)
                    _currentRideHeight = Mathf.Clamp(_currentRideHeight - heightAdjustSpeed * dt, minRideHeight, maxRideHeight);
                if (kb.cKey.wasPressedThisFrame)
                    _currentRideHeight = defaultRideHeight;
                if (kb.gKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                    gaitMode = gaitMode == HexapodGaitMode.Tripod ? HexapodGaitMode.Ripple : HexapodGaitMode.Tripod;
            }
#else
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) forward += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) forward -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) turn += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) turn -= 1f;
            if (Input.GetKey(KeyCode.E)) strafe += 1f;
            if (Input.GetKey(KeyCode.Q)) strafe -= 1f;
            sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            if (Input.GetKey(KeyCode.R))
                _currentRideHeight = Mathf.Clamp(_currentRideHeight + heightAdjustSpeed * dt, minRideHeight, maxRideHeight);
            if (Input.GetKey(KeyCode.F))
                _currentRideHeight = Mathf.Clamp(_currentRideHeight - heightAdjustSpeed * dt, minRideHeight, maxRideHeight);
            if (Input.GetKeyDown(KeyCode.C))
                _currentRideHeight = defaultRideHeight;
            if (Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.Tab))
                gaitMode = gaitMode == HexapodGaitMode.Tripod ? HexapodGaitMode.Ripple : HexapodGaitMode.Tripod;
#endif
        }

        private void UpdateLocomotion(float dt, float forwardInput, float strafeInput, float turnInput, bool sprint)
        {
            float speedMult = sprint ? sprintMultiplier : 1f;

            Vector3 desiredVel = (transform.forward * (forwardInput * walkSpeed) + transform.right * (strafeInput * strafeSpeed)) * speedMult;
            float maxSpeed = walkSpeed * speedMult;
            if (desiredVel.magnitude > maxSpeed)
                desiredVel = desiredVel.normalized * maxSpeed;

            _currentWorldVelocity = Vector3.ProjectOnPlane(_currentWorldVelocity, transform.up);

            float accelRate = desiredVel.sqrMagnitude > 0.001f ? acceleration : deceleration;
            _currentWorldVelocity = Vector3.MoveTowards(_currentWorldVelocity, desiredVel, accelRate * dt);

            float targetTurn = turnInput * turnSpeedDeg * (sprint ? 1.25f : 1f);
            _currentTurnSpeedDeg = Mathf.MoveTowards(_currentTurnSpeedDeg, targetTurn, 360f * dt);

            // Reset per-frame corner hint (blended cleanly in UpdateBodyPose so there is zero oscillation)
            _cornerHintWeight = 0f;
            _cornerHintNormal = transform.up;

            Vector3 moveDelta = _currentWorldVelocity * dt;
            float moveDist = moveDelta.magnitude;

            if (moveDist > 0.0001f)
            {
                Vector3 moveDir = moveDelta / moveDist;
                Vector3 castOrigin = transform.position + transform.up * 0.06f;

                // 1. Inner 90-degree corner (climbing onto a vertical wall / module face)
                if (Physics.SphereCast(castOrigin, chassisCollisionRadius, moveDir, out RaycastHit wallHit, moveDist + 0.45f, groundLayers, QueryTriggerInteraction.Ignore))
                {
                    if (Vector3.Dot(wallHit.normal, transform.up) < 0.78f)
                    {
                        _cornerHintNormal = wallHit.normal;
                        _cornerHintWeight = 2.2f;

                        // Smoothly redirect forward drive UP along the wall face instead of stopping dead
                        Vector3 lateralSlide = Vector3.ProjectOnPlane(moveDelta, wallHit.normal);
                        Vector3 wallClimbUp = Vector3.ProjectOnPlane(transform.up, wallHit.normal);
                        if (wallClimbUp.sqrMagnitude > 0.001f)
                        {
                            float intoWall = Mathf.Max(0f, -Vector3.Dot(moveDelta, wallHit.normal));
                            moveDelta = lateralSlide + wallClimbUp.normalized * (intoWall * 0.90f);
                        }
                        else
                        {
                            moveDelta = lateralSlide;
                        }
                    }
                }
            }

            // 2. Check hull support at nextPos + outer 90-degree ledge wrap
            Vector3 nextPos = transform.position + moveDelta;
            Vector3 probeOrigin = nextPos + transform.up * raycastStartHeight;
            bool hullAhead = Physics.Raycast(probeOrigin, -transform.up, raycastDistance, groundLayers, QueryTriggerInteraction.Ignore);

            if (!hullAhead)
            {
                // Outer 90-degree ledge wrap: look inward/downward around the lip for the perpendicular face
                Vector3 wrapOrigin = nextPos + transform.up * 0.15f;
                Vector3 wrapDir = ((transform.position - transform.up * 1.15f) - wrapOrigin).normalized;
                if (Physics.Raycast(wrapOrigin, wrapDir, out RaycastHit ledgeHit, raycastDistance, groundLayers, QueryTriggerInteraction.Ignore))
                {
                    hullAhead = true;
                    _cornerHintNormal = ledgeHit.normal;
                    _cornerHintWeight = 2.4f;
                }
            }

            // NEVER permanently lock movement: if we're partially off a ledge, always allow moving back toward the last safe hull spot!
            bool movingBackToSafety = Vector3.Dot(moveDelta, _lastSafePos - transform.position) > 0f;
            if (hullAhead || movingBackToSafety)
            {
                transform.position = nextPos;
            }
            else
            {
                // Gently nudge back onto the hull edge instead of freezing
                Vector3 toSafe = Vector3.ProjectOnPlane(_lastSafePos - transform.position, transform.up);
                if (toSafe.sqrMagnitude > 0.001f)
                    transform.position += toSafe.normalized * (0.4f * dt);
                _currentWorldVelocity *= 0.5f;
            }

            // Yaw smoothly around the robot's local magnetic up
            transform.Rotate(transform.up, _currentTurnSpeedDeg * dt, Space.World);

            if (_currentWorldVelocity.magnitude > 0.05f || Mathf.Abs(_currentTurnSpeedDeg) > 1f)
                _gaitClock += dt * (sprint ? 1.4f : 1.0f);
        }

        private void UpdateDesiredFootTargets()
        {
            for (int i = 0; i < _legs.Length; i++)
            {
                HexapodLegIK leg = _legs[i];
                Vector3 target = ComputeGroundTarget(leg, _currentWorldVelocity, _currentTurnSpeedDeg, out Vector3 normal, out bool hit);
                leg.desiredWorldPos = target;
                leg.groundNormal = normal;
                leg.isGrounded = hit;
            }
        }

        private Vector3 ComputeGroundTarget(HexapodLegIK leg, Vector3 worldVel, float turnDegPerSec, out Vector3 normal, out bool hitGround)
        {
            Vector3 neutralWorld = transform.TransformPoint(leg.restPositionLocal);

            Vector3 offsetFromCenter = Vector3.ProjectOnPlane(neutralWorld - transform.position, transform.up);
            float turnRadPerSec = turnDegPerSec * Mathf.Deg2Rad;
            Vector3 rotationalVel = Vector3.Cross(transform.up * turnRadPerSec, offsetFromCenter);

            float leadTime = stepDuration * velocityLeadFactor;
            Vector3 leadOffset = Vector3.ProjectOnPlane(worldVel + rotationalVel, transform.up) * leadTime;
            leadOffset = Vector3.ClampMagnitude(leadOffset, stepTriggerDistance * 1.15f);

            Vector3 probeWorld = neutralWorld + leadOffset;

            // 0. Forward/outward wall-climb ray for inner 90-degree corners
            Vector3 bellyOrigin = transform.position + transform.up * 0.16f;
            Vector3 toProbe = probeWorld - bellyOrigin;
            float toProbeDist = toProbe.magnitude;
            if (toProbeDist > 0.05f && Physics.Raycast(bellyOrigin, toProbe / toProbeDist, out RaycastHit wallHit, toProbeDist + 0.25f, groundLayers, QueryTriggerInteraction.Ignore))
            {
                if (Vector3.Dot(wallHit.normal, transform.up) < 0.82f)
                {
                    normal = wallHit.normal;
                    hitGround = true;
                    return wallHit.point;
                }
            }

            // 1. Primary magnetic raycast along -transform.up
            Vector3 rayOrigin = probeWorld + transform.up * raycastStartHeight;
            if (Physics.Raycast(rayOrigin, -transform.up, out RaycastHit hit, raycastDistance, groundLayers, QueryTriggerInteraction.Ignore))
            {
                normal = hit.normal;
                hitGround = true;
                return hit.point;
            }

            // 2. Curved-hull / outer 90-degree ledge wrap raycast toward the hull under the belly
            Vector3 inwardOrigin = probeWorld + transform.up * 0.25f;
            Vector3 inwardDir = ((transform.position - transform.up * 1.35f) - inwardOrigin).normalized;
            if (Physics.Raycast(inwardOrigin, inwardDir, out hit, raycastDistance, groundLayers, QueryTriggerInteraction.Ignore))
            {
                normal = hit.normal;
                hitGround = true;
                return hit.point;
            }

            // 3. Fallback: keep foot tucked cleanly near the last grounded height instead of floating erratically
            normal = transform.up;
            hitGround = false;
            return neutralWorld - transform.up * _currentRideHeight;
        }

        private void UpdateGait(float dt, bool sprint)
        {
            float effectiveDuration = sprint ? stepDuration * 0.72f : stepDuration;
            bool isMoving = _currentWorldVelocity.magnitude > 0.08f || Mathf.Abs(_currentTurnSpeedDeg) > 2f;

            for (int i = 0; i < _legs.Length; i++)
            {
                HexapodLegIK leg = _legs[i];
                if (!leg.isStepping) continue;

                leg.stepProgress += dt / Mathf.Max(0.05f, effectiveDuration);
                leg.stepTargetWorldPos = leg.desiredWorldPos;

                if (leg.stepProgress >= 1f)
                {
                    leg.stepProgress = 0f;
                    leg.isStepping = false;
                    leg.currentFootWorldPos = leg.stepTargetWorldPos;
                }
                else
                {
                    float t = leg.stepProgress;
                    float smoothT = t * t * (3f - 2f * t);
                    Vector3 pos = Vector3.Lerp(leg.stepStartWorldPos, leg.stepTargetWorldPos, smoothT);

                    Vector3 arcUp = (transform.up + leg.groundNormal).normalized;
                    if (arcUp.sqrMagnitude < 0.01f) arcUp = transform.up;
                    float lift = Mathf.Sin(t * Mathf.PI) * stepHeight;
                    pos += arcUp * lift;
                    leg.currentFootWorldPos = pos;
                }
            }

            float threshold = isMoving ? stepTriggerDistance : settleTriggerDistance;
            if (gaitMode == HexapodGaitMode.Tripod)
                UpdateTripodTriggers(threshold);
            else
                UpdateRippleTriggers(threshold);
        }

        private void UpdateTripodTriggers(float threshold)
        {
            if (IsGroupStepping(0) || IsGroupStepping(1))
                return;

            float maxErr0 = GetGroupMaxError(0);
            float maxErr1 = GetGroupMaxError(1);

            int nextGroup = -1;
            if (maxErr0 >= threshold && maxErr1 >= threshold)
                nextGroup = (_lastTripodGroup == 0) ? 1 : 0;
            else if (maxErr0 >= threshold)
                nextGroup = 0;
            else if (maxErr1 >= threshold)
                nextGroup = 1;

            if (nextGroup != -1)
            {
                _lastTripodGroup = nextGroup;
                for (int i = 0; i < _legs.Length; i++)
                {
                    if (_legs[i].tripodGroup == nextGroup && GetFootError(_legs[i]) > 0.03f)
                        StartStep(_legs[i]);
                }
            }
        }

        private void UpdateRippleTriggers(float threshold)
        {
            int activeCount = 0;
            for (int i = 0; i < _legs.Length; i++)
                if (_legs[i].isStepping) activeCount++;

            if (activeCount >= 2) return;

            int bestIdx = -1;
            float bestErr = threshold;

            for (int i = 0; i < _legs.Length; i++)
            {
                if (_legs[i].isStepping) continue;
                if (HasAdjacentLegStepping(i)) continue;

                float err = GetFootError(_legs[i]);
                if (err > bestErr)
                {
                    bestErr = err;
                    bestIdx = i;
                }
            }

            if (bestIdx != -1)
                StartStep(_legs[bestIdx]);
        }

        private bool HasAdjacentLegStepping(int idx)
        {
            int[] neighbors;
            switch (idx)
            {
                case 0: neighbors = new[] { 1, 3 }; break;
                case 1: neighbors = new[] { 0, 2, 4 }; break;
                case 2: neighbors = new[] { 1, 5 }; break;
                case 3: neighbors = new[] { 0, 4 }; break;
                case 4: neighbors = new[] { 1, 3, 5 }; break;
                default: neighbors = new[] { 2, 4 }; break;
            }

            for (int i = 0; i < neighbors.Length; i++)
                if (_legs[neighbors[i]].isStepping) return true;
            return false;
        }

        private void StartStep(HexapodLegIK leg)
        {
            leg.isStepping = true;
            leg.stepProgress = 0f;
            leg.stepStartWorldPos = leg.currentFootWorldPos;
            leg.stepTargetWorldPos = leg.desiredWorldPos;
        }

        private bool IsGroupStepping(int group)
        {
            for (int i = 0; i < _legs.Length; i++)
                if (_legs[i].tripodGroup == group && _legs[i].isStepping)
                    return true;
            return false;
        }

        private float GetGroupMaxError(int group)
        {
            float maxErr = 0f;
            for (int i = 0; i < _legs.Length; i++)
            {
                if (_legs[i].tripodGroup == group)
                {
                    float err = GetFootError(_legs[i]);
                    if (err > maxErr) maxErr = err;
                }
            }
            return maxErr;
        }

        private float GetFootError(HexapodLegIK leg)
        {
            Vector3 diff = leg.desiredWorldPos - leg.currentFootWorldPos;
            Vector3 tangentDiff = Vector3.ProjectOnPlane(diff, transform.up);
            float normalDiff = Mathf.Abs(Vector3.Dot(diff, transform.up)) * 0.5f;
            return Mathf.Sqrt(tangentDiff.sqrMagnitude + normalDiff * normalDiff);
        }

        private void UpdateBodyPose(float dt, float forwardInput, float strafeInput)
        {
            Vector3 avgGroundPos = Vector3.zero;
            Vector3 combinedNormal = Vector3.zero;
            int groundedCount = 0;

            for (int i = 0; i < _legs.Length; i++)
            {
                if (_legs[i].isGrounded)
                {
                    avgGroundPos += _legs[i].desiredWorldPos;
                    combinedNormal += _legs[i].groundNormal;
                    groundedCount++;
                }
            }

            // Record last safe anchored position whenever at least 4 legs are solidly planted
            if (groundedCount >= 4)
            {
                _lastSafePos = transform.position;
                _lastSafeNormal = transform.up;
            }

            // Unified smooth normal blending (leg normals + optional corner climb/wrap hint)
            if (_cornerHintWeight > 0f)
                combinedNormal += _cornerHintNormal * _cornerHintWeight;

            if (groundedCount > 0 || _cornerHintWeight > 0f)
            {
                Vector3 rawTargetNormal = combinedNormal.sqrMagnitude > 0.0001f ? combinedNormal.normalized : transform.up;
                _smoothedSurfaceNormal = Vector3.Slerp(_smoothedSurfaceNormal, rawTargetNormal, 1f - Mathf.Exp(-normalFilterSmooth * dt)).normalized;

                Quaternion targetRot = Quaternion.FromToRotation(transform.up, _smoothedSurfaceNormal) * transform.rotation;
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-bodyAlignSmooth * dt));
            }

            if (groundedCount > 0)
            {
                avgGroundPos /= groundedCount;

                float speedRatio = Mathf.Clamp01(_currentWorldVelocity.magnitude / Mathf.Max(0.1f, walkSpeed));
                float bob = Mathf.Sin(_gaitClock * 12f) * walkBobAmplitude * speedRatio;

                Vector3 desiredPos = avgGroundPos + transform.up * (_currentRideHeight + bob);
                float heightError = Vector3.Dot(desiredPos - transform.position, transform.up);
                float maxStep = 2.6f * dt;
                float heightDelta = Mathf.Clamp(heightError * (1f - Mathf.Exp(-bodyHeightSmooth * dt)), -maxStep, maxStep);
                transform.position += transform.up * heightDelta;
            }
            else
            {
                // Magnetic rescue: if all 6 legs lose grip (e.g. slipping off a thin beam), smoothly reel back to last safe hull anchor
                transform.position = Vector3.MoveTowards(transform.position, _lastSafePos, 2.5f * dt);
                Quaternion safeRot = Quaternion.FromToRotation(transform.up, _lastSafeNormal) * transform.rotation;
                transform.rotation = Quaternion.Slerp(transform.rotation, safeRot, 1f - Mathf.Exp(-5f * dt));
            }

            // Solid-body depenetration so chassis never clips into solid station hardware
            ResolveChassisCollisions();

            // Subtle dynamic chassis lean into acceleration/strafing
            Quaternion targetLocalLean = Quaternion.Euler(forwardInput * 3.0f, 0f, -strafeInput * 3.5f);
            _chassis.localRotation = Quaternion.Slerp(_chassis.localRotation, targetLocalLean, 1f - Mathf.Exp(-bodyLeanSmooth * dt));
        }

        private void ResolveChassisCollisions()
        {
            if (_chassisCollider == null) return;

            Vector3 sphereCenter = transform.TransformPoint(_chassisCollider.center);
            int hitCount = Physics.OverlapSphereNonAlloc(
                sphereCenter,
                chassisCollisionRadius,
                _overlapBuffer,
                groundLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Collider other = _overlapBuffer[i];
                if (other == null || other == _chassisCollider) continue;

                if (Physics.ComputePenetration(
                    _chassisCollider, transform.position, transform.rotation,
                    other, other.transform.position, other.transform.rotation,
                    out Vector3 pushDir, out float pushDist))
                {
                    transform.position += pushDir * (pushDist + 0.004f);
                }
            }
        }

        private void SolveAllLegs()
        {
            for (int i = 0; i < _legs.Length; i++)
            {
                _legs[i].SolveIK(_legs[i].currentFootWorldPos);
            }
        }
    }
}
