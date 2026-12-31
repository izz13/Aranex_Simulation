using System.Collections.Generic;
using UnityEngine;

namespace HexapodRobot
{
    /// <summary>
    /// Procedurally constructs a detailed 6-legged mechanical hexapod robot model
    /// using built-in Unity primitives so it works immediately with zero external asset dependencies.
    /// </summary>
    public class HexapodBuilder : MonoBehaviour
    {
        [Header("Chassis Dimensions")]
        public float chassisLength = 1.15f;
        public float chassisWidth = 0.62f;
        public float chassisHeight = 0.20f;

        [Header("Leg Dimensions")]
        public float coxaLength = 0.22f;
        public float femurLength = 0.48f;
        public float tibiaLength = 0.68f;
        public float footSpreadRadius = 0.78f;

        [Header("Colors")]
        public Color primaryArmorColor = new Color(0.18f, 0.21f, 0.26f);
        public Color accentArmorColor = new Color(0.90f, 0.38f, 0.10f);
        public Color jointMetalColor = new Color(0.45f, 0.48f, 0.52f);
        public Color footRubberColor = new Color(0.10f, 0.11f, 0.12f);
        public Color visorGlowColor = new Color(0.10f, 0.85f, 1.00f);

        private Material _armorMat;
        private Material _accentMat;
        private Material _metalMat;
        private Material _rubberMat;
        private Material _glowMat;

        private struct LegSpec
        {
            public string name;
            public int tripodGroup;
            public Vector3 mountLocalPos;
            public float mountYawDeg;
            public float restOutwardDistance;
            public float restForwardOffset;
        }

        /// <summary>
        /// Builds the hexapod visual body and all 6 articulated 3-DOF legs under this GameObject.
        /// Returns the created chassis Transform and the 6 HexapodLegIK components.
        /// </summary>
        public (Transform chassis, HexapodLegIK[] legs) BuildHexapod()
        {
            // Clear any previously generated rig
            Transform existing = transform.Find("Chassis");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            CreateMaterials();

            // Root chassis object (moves slightly in local height/pitch/roll for suspension)
            GameObject chassisObj = new GameObject("Chassis");
            chassisObj.transform.SetParent(transform, false);
            chassisObj.transform.localPosition = Vector3.zero;
            chassisObj.transform.localRotation = Quaternion.identity;

            BuildChassisGeometry(chassisObj.transform);

            float halfW = chassisWidth * 0.5f;
            float frontZ = chassisLength * 0.34f;
            float rearZ = -chassisLength * 0.34f;

            // 6 legs in alternating tripod groups:
            // Group 0 (A): Front-Left, Mid-Right, Rear-Left
            // Group 1 (B): Front-Right, Mid-Left, Rear-Right
            LegSpec[] specs = new LegSpec[]
            {
                new LegSpec { name = "Leg_FL", tripodGroup = 0, mountLocalPos = new Vector3(-halfW, 0f, frontZ),  mountYawDeg = -55f,  restOutwardDistance = footSpreadRadius, restForwardOffset = 0.08f },
                new LegSpec { name = "Leg_ML", tripodGroup = 1, mountLocalPos = new Vector3(-halfW - 0.04f, 0f, 0f), mountYawDeg = -90f,  restOutwardDistance = footSpreadRadius + 0.05f, restForwardOffset = 0.0f },
                new LegSpec { name = "Leg_RL", tripodGroup = 0, mountLocalPos = new Vector3(-halfW, 0f, rearZ),   mountYawDeg = -125f, restOutwardDistance = footSpreadRadius, restForwardOffset = -0.08f },

                new LegSpec { name = "Leg_FR", tripodGroup = 1, mountLocalPos = new Vector3(halfW, 0f, frontZ),   mountYawDeg = 55f,   restOutwardDistance = footSpreadRadius, restForwardOffset = 0.08f },
                new LegSpec { name = "Leg_MR", tripodGroup = 0, mountLocalPos = new Vector3(halfW + 0.04f, 0f, 0f),  mountYawDeg = 90f,   restOutwardDistance = footSpreadRadius + 0.05f, restForwardOffset = 0.0f },
                new LegSpec { name = "Leg_RR", tripodGroup = 1, mountLocalPos = new Vector3(halfW, 0f, rearZ),    mountYawDeg = 125f,  restOutwardDistance = footSpreadRadius, restForwardOffset = -0.08f },
            };

            List<HexapodLegIK> legs = new List<HexapodLegIK>(6);
            for (int i = 0; i < specs.Length; i++)
            {
                legs.Add(BuildLeg(chassisObj.transform, i, specs[i]));
            }

            return (chassisObj.transform, legs.ToArray());
        }

        private void CreateMaterials()
        {
            _armorMat = HexapodMaterials.CreateLitMaterial("HexapodArmor", primaryArmorColor, 0.35f, 0.55f);
            _accentMat = HexapodMaterials.CreateLitMaterial("HexapodAccent", accentArmorColor, 0.20f, 0.65f);
            _metalMat = HexapodMaterials.CreateLitMaterial("HexapodMetal", jointMetalColor, 0.75f, 0.70f);
            _rubberMat = HexapodMaterials.CreateLitMaterial("HexapodRubber", footRubberColor, 0.05f, 0.25f);
            _glowMat = HexapodMaterials.CreateLitMaterial("HexapodGlow", visorGlowColor, 0.1f, 0.9f, visorGlowColor * 2.2f);
        }

        private void BuildChassisGeometry(Transform chassis)
        {
            // Main lower structural frame
            CreatePart(PrimitiveType.Cube, "LowerDeck", chassis,
                new Vector3(0f, -0.02f, 0f), Quaternion.identity,
                new Vector3(chassisWidth, chassisHeight * 0.65f, chassisLength * 0.85f), _armorMat);

            // Tapered nose and tail sections
            CreatePart(PrimitiveType.Cube, "FrontNose", chassis,
                new Vector3(0f, -0.01f, chassisLength * 0.44f), Quaternion.Euler(10f, 0f, 0f),
                new Vector3(chassisWidth * 0.72f, chassisHeight * 0.58f, chassisLength * 0.24f), _armorMat);

            CreatePart(PrimitiveType.Cube, "RearTail", chassis,
                new Vector3(0f, -0.01f, -chassisLength * 0.44f), Quaternion.Euler(-8f, 0f, 0f),
                new Vector3(chassisWidth * 0.68f, chassisHeight * 0.55f, chassisLength * 0.22f), _armorMat);

            // Upper armored carapace
            CreatePart(PrimitiveType.Cube, "UpperCarapace", chassis,
                new Vector3(0f, chassisHeight * 0.48f, -0.02f), Quaternion.identity,
                new Vector3(chassisWidth * 0.80f, chassisHeight * 0.45f, chassisLength * 0.68f), _accentMat);

            // Central power core / battery pack
            CreatePart(PrimitiveType.Cylinder, "PowerCore", chassis,
                new Vector3(0f, chassisHeight * 0.78f, -0.08f), Quaternion.identity,
                new Vector3(0.28f, 0.045f, 0.28f), _metalMat);

            CreatePart(PrimitiveType.Cylinder, "CoreStatusRing", chassis,
                new Vector3(0f, chassisHeight * 0.84f, -0.08f), Quaternion.identity,
                new Vector3(0.16f, 0.02f, 0.16f), _glowMat);

            // Forward sensor head / lidar visor so front direction is unmistakable
            CreatePart(PrimitiveType.Cube, "SensorHead", chassis,
                new Vector3(0f, chassisHeight * 0.42f, chassisLength * 0.46f), Quaternion.identity,
                new Vector3(chassisWidth * 0.48f, chassisHeight * 0.46f, 0.22f), _metalMat);

            CreatePart(PrimitiveType.Cube, "VisorLightStrip", chassis,
                new Vector3(0f, chassisHeight * 0.43f, chassisLength * 0.575f), Quaternion.identity,
                new Vector3(chassisWidth * 0.38f, 0.038f, 0.025f), _glowMat);

            // Twin optical sensors
            CreatePart(PrimitiveType.Sphere, "LeftEye", chassis,
                new Vector3(-0.085f, chassisHeight * 0.46f, chassisLength * 0.57f), Quaternion.identity,
                new Vector3(0.055f, 0.055f, 0.04f), _glowMat);

            CreatePart(PrimitiveType.Sphere, "RightEye", chassis,
                new Vector3(0.085f, chassisHeight * 0.46f, chassisLength * 0.57f), Quaternion.identity,
                new Vector3(0.055f, 0.055f, 0.04f), _glowMat);
        }

        private HexapodLegIK BuildLeg(Transform chassis, int index, LegSpec spec)
        {
            // 1. Mount (fixed to chassis, +Z points outward along neutral leg direction)
            GameObject mountObj = new GameObject(spec.name);
            mountObj.transform.SetParent(chassis, false);
            mountObj.transform.localPosition = spec.mountLocalPos;
            mountObj.transform.localRotation = Quaternion.Euler(0f, spec.mountYawDeg, 0f);

            // Hip servo housing on mount
            CreatePart(PrimitiveType.Cylinder, "HipServo", mountObj.transform,
                Vector3.zero, Quaternion.identity,
                new Vector3(0.11f, 0.075f, 0.11f), _metalMat);

            // 2. Coxa Joint (rotates around local Y)
            GameObject coxaObj = new GameObject("CoxaJoint");
            coxaObj.transform.SetParent(mountObj.transform, false);
            coxaObj.transform.localPosition = Vector3.zero;
            coxaObj.transform.localRotation = Quaternion.identity;

            CreatePart(PrimitiveType.Cube, "CoxaLink", coxaObj.transform,
                new Vector3(0f, 0f, coxaLength * 0.5f), Quaternion.identity,
                new Vector3(0.085f, 0.085f, coxaLength), _armorMat);

            // 3. Femur Joint (at tip of Coxa, rotates around local X)
            GameObject femurObj = new GameObject("FemurJoint");
            femurObj.transform.SetParent(coxaObj.transform, false);
            femurObj.transform.localPosition = new Vector3(0f, 0f, coxaLength);
            femurObj.transform.localRotation = Quaternion.identity;

            CreatePart(PrimitiveType.Cylinder, "FemurServo", femurObj.transform,
                Vector3.zero, Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.095f, 0.065f, 0.095f), _metalMat);

            CreatePart(PrimitiveType.Cube, "FemurLink", femurObj.transform,
                new Vector3(0f, 0f, femurLength * 0.5f), Quaternion.identity,
                new Vector3(0.075f, 0.095f, femurLength * 0.92f), _accentMat);

            CreatePart(PrimitiveType.Cube, "FemurStrut", femurObj.transform,
                new Vector3(0f, 0.045f, femurLength * 0.5f), Quaternion.identity,
                new Vector3(0.04f, 0.03f, femurLength * 0.76f), _armorMat);

            // 4. Tibia Joint (at tip of Femur, rotates around local X)
            GameObject tibiaObj = new GameObject("TibiaJoint");
            tibiaObj.transform.SetParent(femurObj.transform, false);
            tibiaObj.transform.localPosition = new Vector3(0f, 0f, femurLength);
            tibiaObj.transform.localRotation = Quaternion.identity;

            CreatePart(PrimitiveType.Cylinder, "KneeServo", tibiaObj.transform,
                Vector3.zero, Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.085f, 0.06f, 0.085f), _metalMat);

            // Upper tibia segment
            CreatePart(PrimitiveType.Cube, "TibiaUpper", tibiaObj.transform,
                new Vector3(0f, 0f, tibiaLength * 0.30f), Quaternion.identity,
                new Vector3(0.065f, 0.075f, tibiaLength * 0.56f), _armorMat);

            // Tapered lower tibia spike/leg
            CreatePart(PrimitiveType.Cylinder, "TibiaLower", tibiaObj.transform,
                new Vector3(0f, 0f, tibiaLength * 0.72f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.048f, tibiaLength * 0.28f, 0.048f), _metalMat);

            // 5. Foot Tip (at end of Tibia)
            GameObject footObj = new GameObject("FootTip");
            footObj.transform.SetParent(tibiaObj.transform, false);
            footObj.transform.localPosition = new Vector3(0f, 0f, tibiaLength);
            footObj.transform.localRotation = Quaternion.identity;

            CreatePart(PrimitiveType.Sphere, "FootPad", footObj.transform,
                Vector3.zero, Quaternion.identity,
                new Vector3(0.075f, 0.075f, 0.075f), _rubberMat);

            // Compute ideal resting foot position in chassis local space
            Vector3 outwardDir = Quaternion.Euler(0f, spec.mountYawDeg, 0f) * Vector3.forward;
            Vector3 restLocal = spec.mountLocalPos + outwardDir * spec.restOutwardDistance;
            restLocal.z += spec.restForwardOffset;
            restLocal.y = 0f;

            // Attach IK component
            HexapodLegIK legIK = mountObj.AddComponent<HexapodLegIK>();
            legIK.legIndex = index;
            legIK.tripodGroup = spec.tripodGroup;
            legIK.legName = spec.name;
            legIK.mountTransform = mountObj.transform;
            legIK.coxaJoint = coxaObj.transform;
            legIK.femurJoint = femurObj.transform;
            legIK.tibiaJoint = tibiaObj.transform;
            legIK.footTip = footObj.transform;
            legIK.coxaLength = coxaLength;
            legIK.femurLength = femurLength;
            legIK.tibiaLength = tibiaLength;
            legIK.restPositionLocal = restLocal;

            return legIK;
        }

        private static GameObject CreatePart(
            PrimitiveType type,
            string partName,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            // Remove colliders on visual limb primitives so they don't interfere with ground raycasts
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && material != null)
                rend.sharedMaterial = material;

            return go;
        }
    }
}
