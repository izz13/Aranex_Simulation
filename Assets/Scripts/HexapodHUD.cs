using UnityEngine;

namespace HexapodRobot
{
    /// <summary>
    /// On-screen EVA HUD displaying keyboard controls, magnetic grip telemetry,
    /// and exterior space station repair objectives.
    /// </summary>
    public class HexapodHUD : MonoBehaviour
    {
        public HexapodController controller;
        public HexapodRepairTool repairTool;
        public bool showHud = true;

        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _textStyle;
        private GUIStyle _alertStyle;
        private GUIStyle _okStyle;

        private void Awake()
        {
            if (controller == null)
                controller = GetComponent<HexapodController>();
            if (repairTool == null)
                repairTool = GetComponent<HexapodRepairTool>();
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.hKey.wasPressedThisFrame)
                showHud = !showHud;
#else
            if (Input.GetKeyDown(KeyCode.H))
                showHud = !showHud;
#endif
        }

        private void OnGUI()
        {
            if (!showHud) return;

            EnsureStyles();

            GUILayout.BeginArea(new Rect(18, 18, 560, 415), _boxStyle);
            GUILayout.Label("EVA HEXAPOD — ORBITAL REPAIR", _headerStyle);
            GUILayout.Space(6);

            if (controller != null)
            {
                GUILayout.Label(
                    $"Speed: {controller.CurrentSpeed:0.0} m/s | Gait: {controller.gaitMode} | Grip: {controller.GroundedLegCount}/6",
                    _textStyle);
                GUILayout.Space(6);
            }

            if (repairTool != null && repairTool.TotalRepairPoints > 0)
            {
                if (repairTool.RepairedCount >= repairTool.TotalRepairPoints)
                {
                    GUILayout.Label($"STATION REPAIRED: {repairTool.RepairedCount}/{repairTool.TotalRepairPoints} (100%)", _okStyle);
                }
                else
                {
                    if (repairTool.ActiveRepairTarget != null)
                    {
                        int pct = Mathf.RoundToInt(repairTool.ActiveRepairTarget.RepairProgress * 100f);
                        GUILayout.Label($"Fixed {repairTool.RepairedCount}/{repairTool.TotalRepairPoints} — WELDING... {pct}%", _okStyle);
                    }
                    else if (repairTool.NearestDamaged != null)
                    {
                        float dist = Vector3.Distance(transform.position, repairTool.NearestDamaged.transform.position);
                        string status = dist <= repairTool.scanRadius
                            ? $"[HOLD SPACE] Fix {repairTool.NearestDamaged.moduleName}"
                            : $"Fixed {repairTool.RepairedCount}/{repairTool.TotalRepairPoints} | Next: {repairTool.NearestDamaged.moduleName} ({dist:0.0}m)";
                        GUILayout.Label(status, _alertStyle);
                    }
                }
                GUILayout.Space(8);
            }

            GUILayout.Label(
                "WASD / Arrows : Crawl & Turn\n" +
                "Q / E : Strafe  |  Shift : Fast Crawl\n" +
                "Hold Space : Fire Repair Laser\n" +
                "R / F : Height (C = Reset)  |  G : Gait\n" +
                "Right-Drag / Scroll : Orbit / Zoom\n" +
                "H : Hide / Show Menu",
                _textStyle);

            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            Texture2D bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.05f, 0.08f, 0.13f, 0.78f));
            bg.Apply();

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(18, 18, 16, 16)
            };
            _boxStyle.normal.background = bg;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold
            };
            _headerStyle.normal.textColor = new Color(0.25f, 0.90f, 1.0f);

            _textStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                richText = false
            };
            _textStyle.normal.textColor = new Color(0.95f, 0.97f, 1.0f);

            _alertStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            _alertStyle.normal.textColor = new Color(1.0f, 0.65f, 0.20f);

            _okStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            _okStyle.normal.textColor = new Color(0.25f, 1.0f, 0.55f);
        }
    }
}
