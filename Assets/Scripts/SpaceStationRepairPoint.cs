using UnityEngine;

namespace HexapodRobot
{
    /// <summary>
    /// An exterior space station component (coolant valve, junction box, hull breach, etc.)
    /// that starts damaged (pulsing red + sparks) and can be repaired by the hexapod's welding beam.
    /// </summary>
    public class SpaceStationRepairPoint : MonoBehaviour
    {
        public string moduleName = "Hull Junction";
        public float repairDuration = 2.0f;
        public float interactRadius = 2.8f;

        public bool IsRepaired { get; private set; }
        public float RepairProgress { get; private set; } // 0..1

        private Renderer _statusLightRenderer;
        private Transform[] _sparks;
        private Material _damagedGlowMat;
        private Material _repairedGlowMat;
        private float _pulsePhase;

        public void InitializeVisuals(string displayName, Renderer statusLight, Transform[] sparkParts, Material damagedMat, Material repairedMat)
        {
            moduleName = displayName;
            _statusLightRenderer = statusLight;
            _sparks = sparkParts;
            _damagedGlowMat = damagedMat;
            _repairedGlowMat = repairedMat;
            _pulsePhase = Random.Range(0f, Mathf.PI * 2f);
        }

        public void ApplyRepair(float dt)
        {
            if (IsRepaired) return;

            RepairProgress = Mathf.Clamp01(RepairProgress + dt / Mathf.Max(0.2f, repairDuration));
            if (RepairProgress >= 1f)
            {
                IsRepaired = true;
                OnRepaired();
            }
        }

        private void OnRepaired()
        {
            if (_statusLightRenderer != null && _repairedGlowMat != null)
                _statusLightRenderer.sharedMaterial = _repairedGlowMat;

            if (_sparks != null)
            {
                for (int i = 0; i < _sparks.Length; i++)
                {
                    if (_sparks[i] != null)
                        _sparks[i].gameObject.SetActive(false);
                }
            }
        }

        private void Update()
        {
            if (IsRepaired) return;

            _pulsePhase += Time.deltaTime * 6f;

            // Animate electric damage sparks jumping off the broken panel
            if (_sparks != null)
            {
                for (int i = 0; i < _sparks.Length; i++)
                {
                    if (_sparks[i] == null) continue;
                    float t = Mathf.Repeat(_pulsePhase * 0.45f + i * 0.37f, 1f);
                    float angle = i * 2.1f + Mathf.Floor(_pulsePhase * 0.45f + i * 0.37f) * 1.7f;
                    Vector3 offset = new Vector3(
                        Mathf.Cos(angle) * t * 0.32f,
                        0.12f + Mathf.Sin(t * Mathf.PI) * 0.28f,
                        Mathf.Sin(angle) * t * 0.32f);
                    _sparks[i].localPosition = offset;
                    float scale = (1f - t) * 0.055f;
                    _sparks[i].localScale = Vector3.one * scale;
                }
            }

            // Pulse the warning beacon scale slightly
            if (_statusLightRenderer != null)
            {
                float pulse = 1f + Mathf.Sin(_pulsePhase) * 0.14f;
                _statusLightRenderer.transform.localScale = new Vector3(0.18f * pulse, 0.10f * pulse, 0.18f * pulse);
            }
        }
    }
}
