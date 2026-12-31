using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HexapodRobot
{
    /// <summary>
    /// Allows the hexapod to detect nearby damaged exterior station modules and
    /// fire an animated welding repair laser beam by holding Space.
    /// </summary>
    public class HexapodRepairTool : MonoBehaviour
    {
        public float scanRadius = 3.2f;

        public SpaceStationRepairPoint NearestDamaged { get; private set; }
        public SpaceStationRepairPoint ActiveRepairTarget { get; private set; }
        public int RepairedCount { get; private set; }
        public int TotalRepairPoints { get; private set; }

        private LineRenderer _beam;
        private Transform _emitter;
        private SpaceStationRepairPoint[] _allPoints;

        private void Start()
        {
            SetupBeam();
            RefreshPoints();
        }

        private void SetupBeam()
        {
            GameObject beamObj = new GameObject("RepairLaserBeam");
            beamObj.transform.SetParent(transform, false);

            _beam = beamObj.AddComponent<LineRenderer>();
            _beam.positionCount = 2;
            _beam.startWidth = 0.045f;
            _beam.endWidth = 0.025f;
            _beam.useWorldSpace = true;
            _beam.enabled = false;

            Material beamMat = HexapodMaterials.CreateLitMaterial(
                "RepairBeamMat",
                new Color(0.2f, 0.95f, 1.0f),
                0f, 1f,
                new Color(0.2f, 0.95f, 1.0f) * 4.0f);
            _beam.sharedMaterial = beamMat;
        }

        public void RefreshPoints()
        {
            _allPoints = FindObjectsByType<SpaceStationRepairPoint>(FindObjectsSortMode.None);
            TotalRepairPoints = _allPoints.Length;
        }

        private void Update()
        {
            if (_allPoints == null || _allPoints.Length == 0)
                RefreshPoints();

            if (_emitter == null)
            {
                Transform chassis = transform.Find("Chassis");
                if (chassis != null)
                    _emitter = chassis.Find("VisorLightStrip") ?? chassis;
            }

            // Find nearest damaged point and tally progress
            NearestDamaged = null;
            float bestDist = float.MaxValue;
            int fixedCount = 0;

            for (int i = 0; i < _allPoints.Length; i++)
            {
                SpaceStationRepairPoint pt = _allPoints[i];
                if (pt == null) continue;

                if (pt.IsRepaired)
                {
                    fixedCount++;
                    continue;
                }

                float d = Vector3.Distance(transform.position, pt.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    NearestDamaged = pt;
                }
            }

            RepairedCount = fixedCount;

            bool repairHeld = IsRepairKeyHeld();
            bool inRange = NearestDamaged != null && bestDist <= Mathf.Max(scanRadius, NearestDamaged.interactRadius);

            if (repairHeld && inRange)
            {
                ActiveRepairTarget = NearestDamaged;
                ActiveRepairTarget.ApplyRepair(Time.deltaTime);

                if (_beam != null)
                {
                    Vector3 startPos = _emitter != null ? _emitter.position : transform.position + transform.forward * 0.5f;
                    Vector3 jitter = Random.insideUnitSphere * 0.03f;
                    _beam.enabled = true;
                    _beam.SetPosition(0, startPos);
                    _beam.SetPosition(1, ActiveRepairTarget.transform.position + ActiveRepairTarget.transform.up * 0.12f + jitter);
                }
            }
            else
            {
                ActiveRepairTarget = null;
                if (_beam != null)
                    _beam.enabled = false;
            }
        }

        private static bool IsRepairKeyHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && kb.spaceKey.isPressed;
#else
            return Input.GetKey(KeyCode.Space);
#endif
        }
    }
}
