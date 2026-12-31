using UnityEngine;

namespace HexapodRobot
{
    /// <summary>
    /// Builds a detailed, multi-level exterior ISS architecture modeled after
    /// Kibo (JEM-PM), the vertical Logistics Module (ELM-PS), the Kibo Exposed Facility ("Porch")
    /// with cantilevered outrigger payloads and tall science towers, the JEMRMS robotic arm,
    /// Harmony Node, Columbus & Destiny labs, Z1/Integrated Lattice Truss, and giant solar arrays
    /// orbiting above a cloud-swirled Earth.
    /// </summary>
    public class HexapodSceneBootstrap : MonoBehaviour
    {
        [Header("Scene Generation")]
        public bool createGroundAndObstacles = true;
        public bool createHexapod = true;
        public bool configureCamera = true;

        public static readonly Vector3 DefaultSpawnPos = new Vector3(0f, 3.72f, -1.2f);

        private void Awake()
        {
            BuildSceneIfNeeded();
        }

        public void BuildSceneIfNeeded()
        {
            if (createGroundAndObstacles && GameObject.Find("HexapodTestEnvironment") == null)
            {
                CreateEnvironment();
            }

            HexapodController controller = FindAnyObjectByType<HexapodController>();
            if (createHexapod && controller == null)
            {
                controller = CreateHexapodRobot(DefaultSpawnPos);
            }

            if (configureCamera && controller != null)
            {
                Camera mainCam = Camera.main;
                if (mainCam == null)
                {
                    GameObject camObj = new GameObject("Main Camera");
                    camObj.tag = "MainCamera";
                    mainCam = camObj.AddComponent<Camera>();
                    camObj.AddComponent<AudioListener>();
                }

                HexapodCameraFollow follow = mainCam.GetComponent<HexapodCameraFollow>();
                if (follow == null)
                    follow = mainCam.gameObject.AddComponent<HexapodCameraFollow>();

                follow.target = controller.transform;
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.005f, 0.008f, 0.018f);
                mainCam.farClipPlane = 600f;
            }
        }

        public static HexapodController CreateHexapodRobot(Vector3 spawnPos)
        {
            GameObject robot = new GameObject("HexapodRobot");
            robot.transform.position = spawnPos;
            robot.transform.rotation = Quaternion.identity;

            robot.AddComponent<HexapodBuilder>();
            HexapodController controller = robot.AddComponent<HexapodController>();
            HexapodRepairTool repairTool = robot.AddComponent<HexapodRepairTool>();
            HexapodHUD hud = robot.AddComponent<HexapodHUD>();
            hud.controller = controller;
            hud.repairTool = repairTool;

            return controller;
        }

        public static GameObject CreateEnvironment()
        {
            GameObject env = new GameObject("HexapodTestEnvironment");

            // Crisp orbital sunlight + bright blue-white Earthshine from below
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.20f, 0.28f);
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.22f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.44f, 0.62f);
            RenderSettings.fog = false;

            // Materials
            Material issRibbedMat = HexapodMaterials.CreateISSHullRibbedMaterial();
            Material mliWhiteMat = HexapodMaterials.CreateLitMaterial("ISS_MLI_White", new Color(0.87f, 0.86f, 0.84f), 0.12f, 0.35f);
            Material mliSilverMat = HexapodMaterials.CreateLitMaterial("ISS_MLI_Silver", new Color(0.72f, 0.75f, 0.79f), 0.76f, 0.66f);
            Material darkMetalMat = HexapodMaterials.CreateLitMaterial("ISS_DarkMetal", new Color(0.14f, 0.16f, 0.20f), 0.78f, 0.56f);
            Material goldFoilMat = HexapodMaterials.CreateLitMaterial("ISS_GoldFoil", new Color(0.88f, 0.66f, 0.14f), 0.86f, 0.74f);
            Material copperRailMat = HexapodMaterials.CreateLitMaterial("ISS_HandrailCopper", new Color(0.84f, 0.46f, 0.14f), 0.82f, 0.76f);
            Material yellowGuideMat = HexapodMaterials.CreateLitMaterial("ISS_YellowGuide", new Color(0.95f, 0.78f, 0.12f), 0.20f, 0.50f);
            Material japanRedMat = HexapodMaterials.CreateLitMaterial("ISS_JapanRed", new Color(0.78f, 0.10f, 0.14f), 0.15f, 0.40f);
            Material hazardMat = HexapodMaterials.CreateHazardStripeMaterial();
            Material solarMat = HexapodMaterials.CreateSolarPanelMaterial();
            Material solarAmberMat = HexapodMaterials.CreateLitMaterial("ISS_SolarAmber", new Color(0.55f, 0.34f, 0.08f), 0.75f, 0.80f);
            Material radiatorMat = HexapodMaterials.CreateLitMaterial("ISS_Radiator", new Color(0.91f, 0.92f, 0.95f), 0.25f, 0.72f);
            Material cyanGlowMat = HexapodMaterials.CreateLitMaterial("ISS_ViewportGlow", new Color(0.18f, 0.85f, 1.0f), 0.1f, 0.9f, new Color(0.18f, 0.85f, 1.0f) * 2.0f);
            Material damagedRedMat = HexapodMaterials.CreateLitMaterial("DamagedRedGlow", new Color(1.0f, 0.20f, 0.10f), 0.1f, 0.9f, new Color(1.0f, 0.20f, 0.10f) * 3.2f);
            Material repairedGreenMat = HexapodMaterials.CreateLitMaterial("RepairedGreenGlow", new Color(0.15f, 1.0f, 0.45f), 0.1f, 0.9f, new Color(0.15f, 1.0f, 0.45f) * 2.6f);
            Material sparkMat = HexapodMaterials.CreateLitMaterial("RepairSparkMat", new Color(1.0f, 0.78f, 0.20f), 0f, 1f, new Color(1.0f, 0.72f, 0.15f) * 4.0f);

            // 1. Kibo Pressurized Module (JEM-PM) — horizontal ribbed cylinder along Z
            BuildKiboPressurizedModule(env.transform, issRibbedMat, mliWhiteMat, mliSilverMat, darkMetalMat, copperRailMat, japanRedMat, goldFoilMat);

            // 2. Kibo Logistics Module (ELM-PS) — towering vertical cylinder bolted onto Kibo's roof
            BuildKiboLogisticsModule(env.transform, issRibbedMat, mliWhiteMat, mliSilverMat, darkMetalMat, copperRailMat, cyanGlowMat);

            // 3. Kibo Exposed Facility (JEM-EF "The Porch") — cantilevered outrigger payloads + tall science towers
            BuildKiboExposedFacility(env.transform, mliWhiteMat, mliSilverMat, darkMetalMat, goldFoilMat, copperRailMat, yellowGuideMat, solarMat, cyanGlowMat);

            // 4. JEMRMS Articulated Robotic Arm arching from Kibo over the Exposed Facility
            BuildJEMRMSRoboticArm(env.transform, mliWhiteMat, mliSilverMat, darkMetalMat, goldFoilMat);

            // 5. Harmony Node (Node 2), Columbus Lab, Destiny Lab, Z1 Dark Truss & Giant ISS Solar Wings
            BuildHarmonyAndConnectedModules(env.transform, issRibbedMat, mliWhiteMat, mliSilverMat, darkMetalMat, goldFoilMat, copperRailMat, solarMat, solarAmberMat, radiatorMat, cyanGlowMat);

            // 6. Five Multi-Level Exterior Repair Faults across Kibo, ELM-PS roof, Porch outriggers, and Harmony
            BuildRepairObjectives(env.transform, darkMetalMat, hazardMat, damagedRedMat, repairedGreenMat, sparkMat);

            // 7. Cloud-Swirled Orbital Earth Horizon & 3D Starfield
            BuildOrbitalBackdrop(env.transform);

            // Immediately sync all scaled MeshColliders and BoxColliders into PhysX
            Physics.SyncTransforms();

            return env;
        }

        private static void BuildKiboPressurizedModule(
            Transform parent,
            Material ribbedMat,
            Material whiteMat,
            Material silverMat,
            Material darkMat,
            Material copperRailMat,
            Material japanRedMat,
            Material goldMat)
        {
            Transform group = new GameObject("ISS_Kibo_PM").transform;
            group.SetParent(parent, false);

            const float r = 3.2f;

            // Main pressurized cylinder (z = -7.0 to +7.0)
            CreateWalkableMesh(PrimitiveType.Cylinder, "Kibo_MainCylinder", group,
                new Vector3(0f, 0f, 0f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(r * 2f, 7.0f, r * 2f), ribbedMat);

            // Heavy circumferential external structural rings along Kibo
            float[] ringZs = { -6.4f, -4.4f, -2.2f, 0.2f, 2.6f, 5.2f, 6.6f };
            for (int i = 0; i < ringZs.Length; i++)
            {
                CreateWalkableMesh(PrimitiveType.Cylinder, $"Kibo_StructuralRing_{i}", group,
                    new Vector3(0f, 0f, ringZs[i]), Quaternion.Euler(90f, 0f, 0f),
                    new Vector3(r * 2f + 0.18f, 0.14f, r * 2f + 0.18f), silverMat);
            }

            // Aft conical end-bulkhead facing the Exposed Facility (z = +7.0 to +8.0)
            CreateWalkableMesh(PrimitiveType.Cylinder, "Kibo_AftBulkhead", group,
                new Vector3(0f, 0f, 7.35f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(5.6f, 0.45f, 5.6f), whiteMat);

            // Circular Science Airlock / CBM Hatch on aft bulkhead
            CreateWalkableMesh(PrimitiveType.Cylinder, "Kibo_AftAirlockRing", group,
                new Vector3(0f, 0f, 7.85f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(2.3f, 0.20f, 2.3f), silverMat);
            CreateDecorPart(PrimitiveType.Cube, "Kibo_AirlockDoorPlate", group,
                new Vector3(0f, 0f, 8.05f), Quaternion.identity,
                new Vector3(1.15f, 1.15f, 0.14f), whiteMat);

            // Iconic red circle JAPAN hull insignia on both flanks of Kibo
            for (int side = -1; side <= 1; side += 2)
            {
                CreateDecorPart(PrimitiveType.Cylinder, "Kibo_JapanFlagDot", group,
                    new Vector3(side * (r + 0.04f), -0.45f, 2.2f), Quaternion.Euler(0f, 0f, 90f),
                    new Vector3(0.85f, 0.04f, 0.85f), japanRedMat);
            }

            // Longitudinal external cable trays, handrails & radiator strips along Kibo's sides
            float[] railAngles = { -35f, 35f, -75f, 75f, -125f, 125f, 180f };
            for (int i = 0; i < railAngles.Length; i++)
            {
                float rad = railAngles[i] * Mathf.Deg2Rad;
                Vector3 n = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
                Quaternion rot = Quaternion.LookRotation(Vector3.forward, n);

                // Walkable cable spine
                CreateWalkableBox("Kibo_CableSpine", group,
                    n * (r + 0.09f) + new Vector3(0f, 0f, -0.5f), rot,
                    new Vector3(0.36f, 0.16f, 11.5f), (i % 2 == 0) ? whiteMat : darkMat);

                // Copper EVA handrail segments
                for (float z = -5.0f; z <= 5.0f; z += 3.2f)
                {
                    CreateDecorPart(PrimitiveType.Cylinder, "Kibo_Handrail", group,
                        n * (r + 0.24f) + new Vector3(0f, 0f, z), rot * Quaternion.Euler(90f, 0f, 0f),
                        new Vector3(0.045f, 0.75f, 0.045f), copperRailMat);
                }
            }

            // External pressurized equipment pods mounted on Kibo's aft collar
            for (int a = 0; a < 360; a += 60)
            {
                if (a == 0) continue; // keep top clear for ELM-PS
                float rad = a * Mathf.Deg2Rad;
                Vector3 n = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
                Quaternion rot = Quaternion.LookRotation(Vector3.forward, n);
                CreateWalkableBox("Kibo_AftCollarBox", group,
                    n * (r + 0.22f) + new Vector3(0f, 0f, 6.2f), rot,
                    new Vector3(0.75f, 0.42f, 0.95f), (a % 120 == 0) ? whiteMat : goldMat);
            }
        }

        private static void BuildKiboLogisticsModule(
            Transform parent,
            Material ribbedMat,
            Material whiteMat,
            Material silverMat,
            Material darkMat,
            Material copperRailMat,
            Material cyanGlowMat)
        {
            Transform group = new GameObject("ISS_Kibo_ELM_PS").transform;
            group.SetParent(parent, false);

            // Massive vertical cylinder bolted straight onto the TOP of Kibo (center z = 4.0, top roof at y = 8.0)
            const float r = 2.65f;
            const float baseY = 2.4f;
            const float height = 5.6f;
            const float centerY = baseY + height * 0.5f; // 5.2
            const float topY = baseY + height;           // 8.0
            const float zPos = 4.0f;

            CreateWalkableMesh(PrimitiveType.Cylinder, "ELM_MainCylinder", group,
                new Vector3(0f, centerY, zPos), Quaternion.identity,
                new Vector3(r * 2f, height * 0.5f, r * 2f), ribbedMat);

            // Horizontal structural ribs around the vertical cylinder
            for (float y = 3.4f; y <= 7.6f; y += 1.05f)
            {
                CreateWalkableMesh(PrimitiveType.Cylinder, "ELM_RibRing", group,
                    new Vector3(0f, y, zPos), Quaternion.identity,
                    new Vector3(r * 2f + 0.16f, 0.10f, r * 2f + 0.16f), silverMat);
            }

            // Sculpted roof crown with recessed dark wedge bays (iconic ELM-PS top profile from the photo!)
            CreateWalkableBox("ELM_RoofDarkBay_L", group,
                new Vector3(-1.1f, topY - 0.18f, zPos - 0.9f), Quaternion.Euler(0f, 25f, 0f),
                new Vector3(1.8f, 0.45f, 1.5f), darkMat);
            CreateWalkableBox("ELM_RoofDarkBay_R", group,
                new Vector3(1.1f, topY - 0.18f, zPos - 0.9f), Quaternion.Euler(0f, -25f, 0f),
                new Vector3(1.8f, 0.45f, 1.5f), darkMat);

            // Raised white forward equipment housing + circular docking hatch on ELM-PS roof edge
            CreateWalkableBox("ELM_RoofHatchHousing", group,
                new Vector3(0f, topY + 0.25f, zPos - 1.65f), Quaternion.identity,
                new Vector3(1.45f, 0.60f, 1.25f), whiteMat);
            CreateWalkableMesh(PrimitiveType.Cylinder, "ELM_TopDockingPort", group,
                new Vector3(0f, topY + 0.58f, zPos - 1.65f), Quaternion.identity,
                new Vector3(1.05f, 0.12f, 1.05f), silverMat);
            CreateDecorPart(PrimitiveType.Cylinder, "ELM_TopDockingCenter", group,
                new Vector3(0f, topY + 0.66f, zPos - 1.65f), Quaternion.identity,
                new Vector3(0.45f, 0.06f, 0.45f), darkMat);

            // Circular dark side porthole window & vertical EVA climb handrails
            CreateDecorPart(PrimitiveType.Cylinder, "ELM_SidePorthole", group,
                new Vector3(-r - 0.02f, 5.1f, zPos), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.95f, 0.08f, 0.95f), darkMat);
            CreateDecorPart(PrimitiveType.Cylinder, "ELM_SidePortholeGlass", group,
                new Vector3(-r - 0.06f, 5.1f, zPos), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.55f, 0.06f, 0.55f), cyanGlowMat);

            // Vertical climb handrails leading up the front face of ELM-PS from Kibo's roof
            for (int side = -1; side <= 1; side += 2)
            {
                CreateDecorPart(PrimitiveType.Cylinder, "ELM_ClimbRail", group,
                    new Vector3(side * 0.65f, 5.6f, zPos - r - 0.14f), Quaternion.identity,
                    new Vector3(0.05f, 2.2f, 0.05f), copperRailMat);
            }

            // Transition collar ramp at the base of ELM-PS so the hexapod climbs smoothly onto the 90-deg wall
            CreateWalkableBox("ELM_ClimbTransition", group,
                new Vector3(0f, 3.35f, zPos - r - 0.15f), Quaternion.Euler(45f, 0f, 0f),
                new Vector3(1.8f, 0.35f, 1.1f), silverMat);
        }

        private static void BuildKiboExposedFacility(
            Transform parent,
            Material whiteMat,
            Material silverMat,
            Material darkMat,
            Material goldMat,
            Material copperRailMat,
            Material yellowGuideMat,
            Material solarMat,
            Material cyanGlowMat)
        {
            Transform group = new GameObject("ISS_Kibo_ExposedFacility_Porch").transform;
            group.SetParent(parent, false);

            // 1. Berthing Bridge (EFBM) connecting Kibo's aft end (z=7.4) to the Porch (z=9.6)
            CreateWalkableBox("Porch_BerthingBridge", group,
                new Vector3(0f, 0.1f, 8.6f), Quaternion.identity,
                new Vector3(2.8f, 1.8f, 2.4f), darkMat);

            // Walkable sloped EVA gangway connecting Kibo's top hull (y=3.2, z=6.6) down onto the Porch deck (y=0.9, z=10.2)
            CreateWalkableBox("Kibo_To_Porch_Gangway", group,
                new Vector3(0f, 2.05f, 8.35f), Quaternion.Euler(32f, 0f, 0f),
                new Vector3(2.2f, 0.30f, 4.3f), silverMat);

            // 2. Main Exposed Facility "Porch" Platform (7.6m wide x 1.8m thick x 8.4m long, top surface at y = 0.9)
            const float porchTopY = 0.9f;
            CreateWalkableBox("Porch_MainDeck", group,
                new Vector3(0f, 0.0f, 13.8f), Quaternion.identity,
                new Vector3(7.6f, 1.8f, 8.4f), whiteMat);

            // Structural dark truss skirt underneath the Porch
            CreateDecorPart(PrimitiveType.Cube, "Porch_UnderTruss", group,
                new Vector3(0f, -1.05f, 13.8f), Quaternion.identity,
                new Vector3(7.0f, 0.45f, 7.8f), darkMat);

            // Yellow curved berthing alignment guides on Porch corners (iconic detail in the photo!)
            Vector3[] yellowPositions =
            {
                new Vector3(-3.95f, 0.2f, 10.6f),
                new Vector3(-3.95f, 0.2f, 17.2f),
                new Vector3(3.95f, 0.2f, 10.6f),
                new Vector3(3.95f, 0.2f, 17.2f)
            };
            for (int i = 0; i < yellowPositions.Length; i++)
            {
                CreateDecorPart(PrimitiveType.Cylinder, "Porch_YellowGuide", group,
                    yellowPositions[i], Quaternion.Euler(0f, 0f, 90f),
                    new Vector3(0.65f, 0.12f, 0.65f), yellowGuideMat);
            }

            // 3. FOUR HUGE Cantilevered Outrigger Experiment Units (EFUs) jutting straight out over Earth!
            // Port side (-X): 4 massive white rectangular payload boxes sticking out 3.2m into space
            float[] efuZs = { 10.7f, 12.6f, 14.5f, 16.4f };
            float[] efuLengths = { 3.1f, 2.6f, 3.4f, 3.3f };
            for (int i = 0; i < efuZs.Length; i++)
            {
                float len = efuLengths[i];
                float cx = -3.8f - len * 0.5f;

                // Walkable cantilevered experiment box (top flush with Porch deck so hexapod can crawl right out onto it!)
                CreateWalkableBox($"EFU_Outrigger_Port_{i + 1}", group,
                    new Vector3(cx, 0.15f, efuZs[i]), Quaternion.identity,
                    new Vector3(len, 1.50f, 1.38f), whiteMat);

                // Dark metallic mounting collar at the root
                CreateWalkableBox("EFU_MountCollar", group,
                    new Vector3(-3.9f, 0.15f, efuZs[i]), Quaternion.identity,
                    new Vector3(0.35f, 1.58f, 1.46f), darkMat);

                // Circular dark sensor/telescope aperture on top of each outrigger box
                CreateDecorPart(PrimitiveType.Cylinder, "EFU_SensorAperture", group,
                    new Vector3(cx + 0.25f, porchTopY + 0.04f, efuZs[i]), Quaternion.identity,
                    new Vector3(0.78f, 0.08f, 0.78f), darkMat);
                CreateDecorPart(PrimitiveType.Cylinder, "EFU_SensorRing", group,
                    new Vector3(cx + 0.25f, porchTopY + 0.09f, efuZs[i]), Quaternion.identity,
                    new Vector3(0.42f, 0.06f, 0.42f), silverMat);
            }

            // Aft (+Z) cantilevered outrigger box sticking off the far end of the Porch (just like the photo!)
            CreateWalkableBox("EFU_Outrigger_Aft", group,
                new Vector3(-1.4f, 0.15f, 19.6f), Quaternion.identity,
                new Vector3(1.55f, 1.45f, 3.2f), whiteMat);
            CreateDecorPart(PrimitiveType.Cylinder, "EFU_AftAperture", group,
                new Vector3(-1.4f, porchTopY + 0.04f, 19.8f), Quaternion.identity,
                new Vector3(0.82f, 0.08f, 0.82f), darkMat);

            // 4. TALL VERTICAL SCIENCE TOWERS & DENSE EXPERIMENT RACKS on top of the Porch!
            // (a) Tall Optical Telescope / Solar-Head Tower (3.8m tall, like the tall box with dark top cube in the photo!)
            CreateWalkableBox("Porch_TallScienceTower", group,
                new Vector3(2.2f, porchTopY + 1.45f, 12.6f), Quaternion.identity,
                new Vector3(1.45f, 2.90f, 1.45f), whiteMat);
            CreateDecorPart(PrimitiveType.Cube, "Tower_LatticeNeck", group,
                new Vector3(2.2f, porchTopY + 3.15f, 12.6f), Quaternion.identity,
                new Vector3(0.85f, 0.55f, 0.85f), silverMat);
            CreateWalkableBox("Tower_TopSensorHead", group,
                new Vector3(2.2f, porchTopY + 3.85f, 12.6f), Quaternion.identity,
                new Vector3(1.35f, 0.95f, 1.25f), darkMat);
            CreateDecorPart(PrimitiveType.Cube, "Tower_TopSolarCap", group,
                new Vector3(2.2f, porchTopY + 4.34f, 12.6f), Quaternion.identity,
                new Vector3(1.28f, 0.06f, 1.18f), solarMat);

            // (b) Parabolic Comm Dish Tower on the Porch (like the white dish in the middle-left of the photo!)
            CreateWalkableBox("Porch_DishPedestal", group,
                new Vector3(2.3f, porchTopY + 0.65f, 16.2f), Quaternion.identity,
                new Vector3(0.95f, 1.30f, 0.95f), whiteMat);
            CreateDecorPart(PrimitiveType.Cylinder, "Porch_DishMast", group,
                new Vector3(2.3f, porchTopY + 1.95f, 16.2f), Quaternion.identity,
                new Vector3(0.22f, 0.75f, 0.22f), silverMat);
            CreateDecorPart(PrimitiveType.Cylinder, "Porch_ParabolicDish", group,
                new Vector3(2.3f, porchTopY + 2.75f, 16.2f), Quaternion.Euler(28f, -20f, 0f),
                new Vector3(1.55f, 0.14f, 1.55f), whiteMat);

            // (c) Dense cluster of ribbed multi-height ORU avionics racks across the Porch deck
            Vector3[] rackPos =
            {
                new Vector3(-1.8f, porchTopY, 11.4f),
                new Vector3(-0.3f, porchTopY, 11.6f),
                new Vector3(-2.1f, porchTopY, 13.8f),
                new Vector3(-0.4f, porchTopY, 14.2f),
                new Vector3(0.9f,  porchTopY, 14.4f),
                new Vector3(-1.9f, porchTopY, 16.2f),
                new Vector3(0.1f,  porchTopY, 16.6f),
                new Vector3(2.4f,  porchTopY, 10.8f),
            };
            Vector3[] rackSizes =
            {
                new Vector3(1.1f, 0.95f, 1.2f),
                new Vector3(1.0f, 1.35f, 0.9f),
                new Vector3(1.2f, 0.75f, 1.1f),
                new Vector3(0.9f, 1.65f, 1.0f),
                new Vector3(1.1f, 0.85f, 1.2f),
                new Vector3(1.3f, 1.10f, 1.0f),
                new Vector3(1.0f, 0.65f, 1.1f),
                new Vector3(1.1f, 1.25f, 1.1f),
            };

            for (int i = 0; i < rackPos.Length; i++)
            {
                Vector3 sz = rackSizes[i];
                Vector3 p = rackPos[i] + Vector3.up * (sz.y * 0.5f);
                Material mat = (i % 4 == 0) ? silverMat : (i % 5 == 0 ? goldMat : whiteMat);
                CreateWalkableBox($"Porch_ExperimentRack_{i + 1}", group, p, Quaternion.identity, sz, mat);

                // Dark top instrument manifold & circular grapple fixture
                CreateDecorPart(PrimitiveType.Cylinder, "Rack_TopFixture", group,
                    rackPos[i] + Vector3.up * (sz.y + 0.08f), Quaternion.identity,
                    new Vector3(0.55f, 0.08f, 0.55f), darkMat);
                CreateDecorPart(PrimitiveType.Cube, "Rack_StatusLED", group,
                    rackPos[i] + new Vector3(0f, sz.y * 0.7f, -sz.z * 0.52f), Quaternion.identity,
                    new Vector3(0.16f, 0.08f, 0.04f), cyanGlowMat);
            }

            // Copper EVA handrails crisscrossing the Porch deck
            CreateDecorPart(PrimitiveType.Cylinder, "Porch_Handrail_1", group,
                new Vector3(-3.55f, porchTopY + 0.16f, 13.8f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.045f, 3.8f, 0.045f), copperRailMat);
            CreateDecorPart(PrimitiveType.Cylinder, "Porch_Handrail_2", group,
                new Vector3(3.55f, porchTopY + 0.16f, 13.8f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.045f, 3.8f, 0.045f), copperRailMat);
        }

        private static void BuildJEMRMSRoboticArm(
            Transform parent,
            Material whiteMat,
            Material silverMat,
            Material darkMat,
            Material goldMat)
        {
            Transform group = new GameObject("ISS_JEMRMS_RoboticArm").transform;
            group.SetParent(parent, false);

            // Shoulder base mounted on Kibo's upper-aft bulkhead, arching dramatically out over the Porch!
            Vector3 shoulder = new Vector3(1.85f, 3.15f, 7.25f);
            Vector3 elbow = new Vector3(2.35f, 8.25f, 10.6f);
            Vector3 wrist = new Vector3(0.45f, 4.15f, 13.5f);
            Vector3 endEffector = new Vector3(0.45f, 2.55f, 13.5f);

            // Joint housings
            CreateDecorPart(PrimitiveType.Cylinder, "Arm_ShoulderJoint", group, shoulder, Quaternion.Euler(90f, 0f, 0f), new Vector3(0.75f, 0.55f, 0.75f), whiteMat);
            CreateDecorPart(PrimitiveType.Sphere, "Arm_ElbowJoint", group, elbow, Quaternion.identity, Vector3.one * 0.82f, silverMat);
            CreateDecorPart(PrimitiveType.Cylinder, "Arm_ElbowMotor", group, elbow + Vector3.right * 0.35f, Quaternion.Euler(0f, 0f, 90f), new Vector3(0.50f, 0.45f, 0.50f), darkMat);
            CreateDecorPart(PrimitiveType.Sphere, "Arm_WristJoint", group, wrist, Quaternion.identity, Vector3.one * 0.68f, silverMat);
            CreateDecorPart(PrimitiveType.Cylinder, "Arm_EndEffector", group, endEffector, Quaternion.identity, new Vector3(0.42f, 0.65f, 0.42f), darkMat);
            CreateDecorPart(PrimitiveType.Cylinder, "Arm_GoldCollar", group, wrist + Vector3.down * 0.45f, Quaternion.identity, new Vector3(0.50f, 0.14f, 0.50f), goldMat);

            // Upper & lower articulated white booms connecting the joints
            CreateBoomSegment(group, "Arm_UpperBoom", shoulder, elbow, 0.34f, whiteMat);
            CreateBoomSegment(group, "Arm_LowerBoom", elbow, wrist, 0.30f, whiteMat);
            CreateBoomSegment(group, "Arm_WristStem", wrist, endEffector, 0.24f, silverMat);
        }

        private static void BuildHarmonyAndConnectedModules(
            Transform parent,
            Material ribbedMat,
            Material whiteMat,
            Material silverMat,
            Material darkMat,
            Material goldMat,
            Material copperRailMat,
            Material solarMat,
            Material solarAmberMat,
            Material radiatorMat,
            Material cyanGlowMat)
        {
            Transform group = new GameObject("ISS_Harmony_And_Truss").transform;
            group.SetParent(parent, false);

            // 1. Harmony Node (Node 2) — horizontal ribbed cylinder orthogonal to Kibo (along X, at z = -9.8)
            const float nodeZ = -9.8f;
            CreateWalkableMesh(PrimitiveType.Cylinder, "Harmony_Node2", group,
                new Vector3(0f, 0f, nodeZ), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(6.2f, 5.2f, 6.2f), ribbedMat);

            // Walkable berthing collar connecting Kibo (-Z) to Harmony
            CreateWalkableMesh(PrimitiveType.Cylinder, "Kibo_Harmony_Berth", group,
                new Vector3(0f, 0f, -7.2f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(4.6f, 0.9f, 4.6f), silverMat);

            // 2. Columbus European Lab continuing straight across on the -Z side of Harmony
            CreateWalkableMesh(PrimitiveType.Cylinder, "Columbus_Lab", group,
                new Vector3(0f, 0f, -17.2f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(5.8f, 4.8f, 5.8f), ribbedMat);
            CreateWalkableMesh(PrimitiveType.Sphere, "Columbus_EndCone", group,
                new Vector3(0f, 0f, -22.0f), Quaternion.identity,
                new Vector3(5.8f, 5.8f, 3.0f), whiteMat);

            // Columbus External Payload Facility (EPF) boxes sticking off the far end
            CreateWalkableBox("Columbus_EPF_Upper", group, new Vector3(1.6f, 1.4f, -23.4f), Quaternion.identity, new Vector3(1.4f, 1.3f, 1.8f), whiteMat);
            CreateWalkableBox("Columbus_EPF_Lower", group, new Vector3(-1.6f, -0.8f, -23.4f), Quaternion.identity, new Vector3(1.4f, 1.3f, 1.8f), silverMat);

            // 3. Pressurized Mating Adapter (PMA-2) — dark conical docking port on +X end of Harmony (like right side of photo!)
            CreateWalkableMesh(PrimitiveType.Cylinder, "Harmony_PMA2", group,
                new Vector3(6.6f, 0f, nodeZ), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(3.4f, 1.8f, 3.4f), darkMat);
            CreateDecorPart(PrimitiveType.Cylinder, "PMA2_DockingRing", group,
                new Vector3(8.5f, 0f, nodeZ), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(2.4f, 0.25f, 2.4f), goldMat);

            // 4. US Lab Destiny extending along -X from Harmony
            CreateWalkableMesh(PrimitiveType.Cylinder, "US_Lab_Destiny", group,
                new Vector3(-10.5f, 0f, nodeZ), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(6.0f, 6.2f, 6.0f), ribbedMat);

            // Dark metallic Z1 Integrated Truss Tower mounted above Destiny/Harmony (matches upper-right dark structure in photo!)
            CreateWalkableBox("Z1_TrussCore", group,
                new Vector3(-10.5f, 4.6f, nodeZ), Quaternion.identity,
                new Vector3(3.8f, 3.8f, 3.8f), darkMat);
            CreateDecorPart(PrimitiveType.Cylinder, "Z1_TopDockingRing", group,
                new Vector3(-10.5f, 6.6f, nodeZ), Quaternion.identity,
                new Vector3(2.4f, 0.25f, 2.4f), silverMat);

            // 5. Main Integrated Lattice Truss Backbone extending far out along ±Z from Destiny (x = -12.5)
            const float trussX = -12.5f;
            for (int sy = -1; sy <= 1; sy += 2)
            {
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    CreateDecorPart(PrimitiveType.Cube, "MainTrussLongeron", group,
                        new Vector3(trussX + sx * 1.1f, 4.6f + sy * 1.1f, nodeZ), Quaternion.identity,
                        new Vector3(0.18f, 0.18f, 52.0f), silverMat);
                }
            }
            for (float tz = nodeZ - 24f; tz <= nodeZ + 24f; tz += 3.2f)
            {
                CreateDecorPart(PrimitiveType.Cube, "MainTrussCross", group,
                    new Vector3(trussX, 4.6f, tz), Quaternion.Euler(45f, 0f, 0f),
                    new Vector3(2.3f, 0.12f, 2.3f), darkMat);
            }

            // 6. Giant ISS Solar Array Wing Pairs (iconic golden-amber & photovoltaic panels!)
            float[] solarZs = { nodeZ - 21f, nodeZ - 15f, nodeZ + 15f, nodeZ + 21f };
            for (int i = 0; i < solarZs.Length; i++)
            {
                // Rotary SARJ joint
                CreateDecorPart(PrimitiveType.Cylinder, "SolarSARJ", group,
                    new Vector3(trussX, 4.6f, solarZs[i]), Quaternion.Euler(90f, 0f, 0f),
                    new Vector3(1.8f, 0.8f, 1.8f), goldMat);

                for (int dirX = -1; dirX <= 1; dirX += 2)
                {
                    CreateDecorPart(PrimitiveType.Cube, "ISS_SolarWing", group,
                        new Vector3(trussX + dirX * 11.5f, 4.6f, solarZs[i]),
                        Quaternion.Euler(0f, 0f, 12f),
                        new Vector3(18.0f, 0.10f, 4.2f), (i % 2 == 0) ? solarAmberMat : solarMat);
                }
            }

            // Large white ISS Thermal Radiator Panels extending off the truss
            for (int side = -1; side <= 1; side += 2)
            {
                CreateDecorPart(PrimitiveType.Cube, "ISS_RadiatorArray", group,
                    new Vector3(trussX + 5.5f, 4.6f, nodeZ + side * 8.5f),
                    Quaternion.Euler(0f, 15f, 0f),
                    new Vector3(9.5f, 0.08f, 3.2f), radiatorMat);
            }

            // Exterior copper handrails & status viewports on Harmony
            CreateDecorPart(PrimitiveType.Cube, "Harmony_Viewport", group,
                new Vector3(0f, 3.12f, nodeZ), Quaternion.identity,
                new Vector3(1.4f, 0.10f, 0.65f), cyanGlowMat);
            CreateDecorPart(PrimitiveType.Cylinder, "Harmony_Handrail", group,
                new Vector3(0f, 3.28f, nodeZ + 1.2f), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.05f, 3.6f, 0.05f), copperRailMat);
        }

        private static void BuildRepairObjectives(
            Transform parent,
            Material darkMat,
            Material hazardMat,
            Material damagedMat,
            Material repairedMat,
            Material sparkMat)
        {
            Transform group = new GameObject("RepairObjectives").transform;
            group.SetParent(parent, false);

            // (1) Kibo Aft Thermal Manifold — right ahead on Kibo's upper hull near the Porch gangway
            CreateRepairPoint(group, "Kibo Aft Thermal Manifold",
                new Vector3(1.1f, 3.05f, 5.4f), new Vector3(1.1f, 3.05f, 0f).normalized,
                darkMat, hazardMat, damagedMat, repairedMat, sparkMat);

            // (2) ELM-PS Roof Docking Sensor — climb 90° straight up the vertical Logistics Module!
            CreateRepairPoint(group, "ELM-PS Roof Sensor",
                new Vector3(0f, 8.02f, 4.7f), Vector3.up,
                darkMat, hazardMat, damagedMat, repairedMat, sparkMat);

            // (3) JEM-EF Outrigger Payload #2 — walk out onto the cantilevered experiment box hanging over Earth!
            CreateRepairPoint(group, "Porch Outrigger EFU-2",
                new Vector3(-5.3f, 0.90f, 12.6f), Vector3.up,
                darkMat, hazardMat, damagedMat, repairedMat, sparkMat);

            // (4) Exposed Facility Dish Relay — across the crowded Porch deck near the comm dish
            CreateRepairPoint(group, "Porch Comm Dish Relay",
                new Vector3(1.1f, 0.90f, 16.0f), Vector3.up,
                darkMat, hazardMat, damagedMat, repairedMat, sparkMat);

            // (5) Harmony Node Port Junction — back over Kibo onto Harmony Node 2
            CreateRepairPoint(group, "Harmony Node Junction",
                new Vector3(2.2f, 3.10f, -9.8f), Vector3.up,
                darkMat, hazardMat, damagedMat, repairedMat, sparkMat);
        }

        private static void CreateRepairPoint(
            Transform parent,
            string moduleName,
            Vector3 surfacePos,
            Vector3 surfaceNormal,
            Material boxMat,
            Material hazardMat,
            Material damagedMat,
            Material repairedMat,
            Material sparkMat)
        {
            GameObject root = new GameObject($"Repair_{moduleName.Replace(" ", "_")}");
            root.transform.SetParent(parent, false);
            root.transform.position = surfacePos;
            root.transform.rotation = Quaternion.FromToRotation(Vector3.up, surfaceNormal.normalized);

            CreateDecorPart(PrimitiveType.Cube, "ModuleHousing", root.transform,
                new Vector3(0f, 0.16f, 0f), Quaternion.identity,
                new Vector3(0.72f, 0.32f, 0.72f), boxMat);

            CreateDecorPart(PrimitiveType.Cube, "HazardBase", root.transform,
                new Vector3(0f, 0.03f, 0f), Quaternion.identity,
                new Vector3(0.88f, 0.06f, 0.88f), hazardMat);

            GameObject beacon = CreateDecorPart(PrimitiveType.Cylinder, "StatusBeacon", root.transform,
                new Vector3(0f, 0.38f, 0f), Quaternion.identity,
                new Vector3(0.22f, 0.12f, 0.22f), damagedMat);

            // Animated spark particles (non-colliding visual sparks)
            Transform[] sparks = new Transform[5];
            for (int i = 0; i < sparks.Length; i++)
            {
                GameObject sp = CreateNonCollidingPart(PrimitiveType.Cube, $"Spark_{i}", root.transform,
                    new Vector3(0f, 0.28f, 0f), Quaternion.identity,
                    Vector3.one * 0.06f, sparkMat);
                sparks[i] = sp.transform;
            }

            SpaceStationRepairPoint rp = root.AddComponent<SpaceStationRepairPoint>();
            rp.InitializeVisuals(moduleName, beacon.GetComponent<Renderer>(), sparks, damagedMat, repairedMat);
        }

        private static void BuildOrbitalBackdrop(Transform parent)
        {
            Transform group = new GameObject("DeepSpaceBackdrop").transform;
            group.SetParent(parent, false);

            // Huge cloud-swirled Earth filling the orbital horizon below the ISS
            Material earthMat = HexapodMaterials.CreateOrbitalEarthMaterial();
            Material atmoRimMat = HexapodMaterials.CreateLitMaterial(
                "EarthAtmoLimb",
                new Color(0.32f, 0.68f, 1.0f),
                0f, 0.1f,
                new Color(0.22f, 0.54f, 0.95f) * 1.4f);

            CreateNonCollidingPart(PrimitiveType.Sphere, "OrbitalEarth", group,
                new Vector3(0f, -210f, 25f), Quaternion.Euler(15f, 35f, 0f),
                Vector3.one * 380f, earthMat);

            // Subtle glowing blue atmospheric limb just behind the Earth curve
            CreateNonCollidingPart(PrimitiveType.Sphere, "EarthAtmosphereLimb", group,
                new Vector3(0f, -214f, 25f), Quaternion.identity,
                Vector3.one * 385f, atmoRimMat);

            // 3D Starfield dome in the black space above
            Material starWhiteMat = HexapodMaterials.CreateLitMaterial("StarWhite", Color.white, 0f, 0f, Color.white * 2.5f);
            Material starBlueMat = HexapodMaterials.CreateLitMaterial("StarBlue", new Color(0.7f, 0.85f, 1f), 0f, 0f, new Color(0.7f, 0.85f, 1f) * 2.5f);

            System.Random rng = new System.Random(42069);
            for (int i = 0; i < 180; i++)
            {
                double u = rng.NextDouble();
                double v = rng.NextDouble();
                double theta = 2.0 * System.Math.PI * u;
                double phi = System.Math.Acos(2.0 * v - 1.0);
                float r = 240f + (float)rng.NextDouble() * 60f;

                Vector3 starPos = new Vector3(
                    r * (float)(System.Math.Sin(phi) * System.Math.Cos(theta)),
                    r * (float)System.Math.Cos(phi),
                    r * (float)(System.Math.Sin(phi) * System.Math.Sin(theta)));

                if (starPos.y < -30f) continue; // keep stars in the black sky above Earth

                float starSize = 0.35f + (float)rng.NextDouble() * 0.55f;
                CreateNonCollidingPart(PrimitiveType.Sphere, "Star", group, starPos, Quaternion.identity, Vector3.one * starSize, (i % 4 == 0) ? starBlueMat : starWhiteMat);
            }
        }

        private static void CreateBoomSegment(Transform parent, string name, Vector3 a, Vector3 b, float diameter, Material mat)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 dir = b - a;
            float len = dir.magnitude;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            CreateDecorPart(PrimitiveType.Cylinder, name, parent, mid, rot, new Vector3(diameter, len * 0.5f, diameter), mat);
        }

        private static GameObject CreateWalkableBox(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateWalkableMesh(PrimitiveType type, string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.convex = true;
            return go;
        }

        /// <summary>
        /// Creates a solid station component (handrails, robotic arm, antennas, dishes, trusses, hatches)
        /// with an exact solid collider so the robot cannot pass through any part of the station.
        /// </summary>
        private static GameObject CreateDecorPart(PrimitiveType type, string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            if (type == PrimitiveType.Cube)
                return CreateWalkableBox(name, parent, pos, rot, scale, mat);

            return CreateWalkableMesh(type, name, parent, pos, rot, scale, mat);
        }

        private static GameObject CreateNonCollidingPart(PrimitiveType type, string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            return go;
        }
    }
}
