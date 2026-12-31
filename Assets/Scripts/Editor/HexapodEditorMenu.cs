#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HexapodRobot.Editor
{
    public static class HexapodEditorMenu
    {
        [MenuItem("Hexapod/Build Complete Demo Scene")]
        public static void BuildCompleteDemoScene()
        {
            GameObject existingEnv = GameObject.Find("HexapodTestEnvironment");
            if (existingEnv != null)
                Object.DestroyImmediate(existingEnv);

            HexapodSceneBootstrap.CreateEnvironment();

            HexapodController controller = Object.FindAnyObjectByType<HexapodController>();
            if (controller == null)
                controller = HexapodSceneBootstrap.CreateHexapodRobot(HexapodSceneBootstrap.DefaultSpawnPos);
            else
                controller.transform.SetPositionAndRotation(HexapodSceneBootstrap.DefaultSpawnPos, Quaternion.identity);

            // Build the visual model right in the Editor so it's visible before pressing Play
            controller.InitializeRig();

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                HexapodCameraFollow follow = mainCam.GetComponent<HexapodCameraFollow>();
                if (follow == null)
                    follow = mainCam.gameObject.AddComponent<HexapodCameraFollow>();
                follow.target = controller.transform;
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.005f, 0.008f, 0.018f);
                mainCam.farClipPlane = 600f;
                mainCam.transform.position = HexapodSceneBootstrap.DefaultSpawnPos + new Vector3(0f, 2.4f, -4.4f);
                mainCam.transform.LookAt(controller.transform.position + Vector3.up * 0.25f);
            }

            Selection.activeGameObject = controller.gameObject;
            Debug.Log("[Hexapod] ISS Kibo / Exposed Facility / ELM-PS demo built! Press Play, climb the modules, and hold Space to repair.");
        }

        [MenuItem("Hexapod/Create Hexapod Robot Only")]
        public static void CreateHexapodOnly()
        {
            HexapodController controller = HexapodSceneBootstrap.CreateHexapodRobot(new Vector3(0f, 0.55f, 0f));
            controller.InitializeRig();
            Selection.activeGameObject = controller.gameObject;
            Undo.RegisterCreatedObjectUndo(controller.gameObject, "Create Hexapod Robot");
        }
    }
}
#endif
