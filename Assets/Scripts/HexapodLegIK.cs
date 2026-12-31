using UnityEngine;

namespace HexapodRobot
{
    /// <summary>
    /// Analytical 3-DOF Inverse Kinematics solver and step-state tracker for a single hexapod leg.
    /// Joint hierarchy: Mount -> Coxa (Y yaw) -> Femur (X pitch) -> Tibia (X pitch) -> FootTip.
    /// </summary>
    public class HexapodLegIK : MonoBehaviour
    {
        [Header("Leg Identity")]
        public int legIndex;
        [Tooltip("0 = Tripod Group A (FL, MR, RL), 1 = Tripod Group B (FR, ML, RR)")]
        public int tripodGroup;
        public string legName;

        [Header("Joint References")]
        public Transform mountTransform;
        public Transform coxaJoint;
        public Transform femurJoint;
        public Transform tibiaJoint;
        public Transform footTip;

        [Header("Segment Lengths (meters)")]
        public float coxaLength = 0.22f;
        public float femurLength = 0.48f;
        public float tibiaLength = 0.68f;

        [Header("Servo Limits (degrees)")]
        public float maxCoxaYaw = 68f;

        [Header("Rest Foot Target (in Chassis Local Space)")]
        public Vector3 restPositionLocal;

        // Live foot stepping state (managed by HexapodController)
        [HideInInspector] public Vector3 currentFootWorldPos;
        [HideInInspector] public Vector3 stepStartWorldPos;
        [HideInInspector] public Vector3 stepTargetWorldPos;
        [HideInInspector] public Vector3 desiredWorldPos;
        [HideInInspector] public Vector3 groundNormal = Vector3.up;
        [HideInInspector] public bool isStepping;
        [HideInInspector] public bool isGrounded = true;
        [HideInInspector] public float stepProgress; // 0..1

        /// <summary>
        /// Solves exact 3-DOF knee-up inverse kinematics so FootTip reaches worldTarget.
        /// </summary>
        public void SolveIK(Vector3 worldTarget)
        {
            if (mountTransform == null || coxaJoint == null || femurJoint == null || tibiaJoint == null)
                return;

            // 1. Coxa Yaw (horizontal aim in mount space where +Z points outward)
            Vector3 localToMount = mountTransform.InverseTransformPoint(worldTarget);
            float yawDeg = Mathf.Atan2(localToMount.x, localToMount.z) * Mathf.Rad2Deg;
            yawDeg = Mathf.Clamp(yawDeg, -maxCoxaYaw, maxCoxaYaw);
            coxaJoint.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            // 2. Project target into the vertical leg plane originating at the Femur joint
            Vector3 localToCoxa = coxaJoint.InverseTransformPoint(worldTarget);
            float dForward = localToCoxa.z - coxaLength;
            float dUp = localToCoxa.y;

            float dist = Mathf.Sqrt(dForward * dForward + dUp * dUp);
            float minReach = Mathf.Abs(femurLength - tibiaLength) + 0.02f;
            float maxReach = (femurLength + tibiaLength) - 0.005f;
            dist = Mathf.Clamp(dist, minReach, maxReach);

            // 3. Analytical 2-Bone Law of Cosines (knee-up / elbow-up configuration)
            float targetAngle = Mathf.Atan2(dUp, dForward);

            float cosAlpha = (femurLength * femurLength + dist * dist - tibiaLength * tibiaLength)
                             / (2f * femurLength * dist);
            cosAlpha = Mathf.Clamp(cosAlpha, -1f, 1f);
            float alpha = Mathf.Acos(cosAlpha);

            float cosBeta = (femurLength * femurLength + tibiaLength * tibiaLength - dist * dist)
                            / (2f * femurLength * tibiaLength);
            cosBeta = Mathf.Clamp(cosBeta, -1f, 1f);
            float beta = Mathf.Acos(cosBeta);

            // In Unity's left-handed frame, negative X rotation pitches +Z upward (+Y),
            // and positive X rotation pitches +Z downward (-Y).
            float femurPitchDeg = -(targetAngle + alpha) * Mathf.Rad2Deg;
            float tibiaPitchDeg = (Mathf.PI - beta) * Mathf.Rad2Deg;

            femurJoint.localRotation = Quaternion.Euler(femurPitchDeg, 0f, 0f);
            tibiaJoint.localRotation = Quaternion.Euler(tibiaPitchDeg, 0f, 0f);
        }

        private void OnDrawGizmosSelected()
        {
            if (footTip == null) return;

            Gizmos.color = isStepping ? Color.cyan : Color.green;
            Gizmos.DrawWireSphere(currentFootWorldPos, 0.045f);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(desiredWorldPos, 0.03f);
            Gizmos.DrawLine(currentFootWorldPos, desiredWorldPos);
        }
    }
}
