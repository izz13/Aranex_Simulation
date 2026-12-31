# Aranex Simulation

A self-contained Unity 6 (`6000.5.6f1`) simulation of the **Aranex** 6-legged magnetic-foot spider robot crawling across the exterior of the International Space Station (modeled after Kibo, the vertical ELM-PS Logistics Module, the Exposed Facility "Porch", Harmony Node, and truss/solar arrays).

Everything—the robot, materials, ISS geometry, lighting, and repair objectives—is **procedurally generated in C#** with zero external asset dependencies.

---

## Quick Start

1. Clone this repository:
   ```bash
   git clone https://github.com/izz13/Aranex_Simulation.git
   ```
2. Open the cloned `Aranex_Simulation` folder in **Unity Hub** using **Unity `6000.5.6f1`** (or newer Unity 6).
   - *Note:* Unity will automatically regenerate the `Library/` folder on first open (this may take a minute).
3. Open `Assets/Scenes/HexapodDemo.unity`.
4. Press **Play** — the ISS environment, camera rig, repair objectives, and hexapod robot build automatically.
   - *(Optional)* To preview and inspect the scene in Edit Mode before pressing Play, click **Hexapod → Build Complete Demo Scene** in the top menu bar.

---

## Controls

| Key | Action |
|---|---|
| `W / S` or `Up / Down` | Walk forward / backward |
| `A / D` or `Left / Right` | Turn left / right |
| `Q / E` | Strafe left / right |
| `Left Shift` | Sprint |
| `R / F` | Raise / lower body ride height |
| `C` | Reset body ride height to default |
| `Space` (hold) | Fire welding repair laser when near a damaged station module |
| `G` or `Tab` | Toggle gait mode (**Tripod** / **Ripple**) |
| `Right-Click Drag` / `Scroll` | Orbit / zoom camera |

---

## How the Code & Physics Work

If you're new to game physics or robotics simulations, the most important thing to know is:

> **The hexapod does NOT use Unity's `Rigidbody` or standard gravity.**

In real-time games, simulating a 6-legged robot with physical `Rigidbody` hinges and downward gravity is notoriously jittery—and it breaks completely when you want a zero-G space robot to climb **90° vertical walls**, wrap around **sharp ledges**, and walk **upside down** on cylindrical station hulls.

Instead, this simulation uses **kinematic procedural locomotion** driven by Unity's **PhysX collision queries** (`Raycast`, `SphereCast`, `OverlapSphere`, and `ComputePenetration`) combined with **exact analytical Inverse Kinematics (IK)**.

### The Per-Frame Simulation Loop

Every frame, `HexapodController.Update()` runs a 5-stage pipeline:

```text
1. Read Input & Move Body Along Surface   (UpdateLocomotion)
        │
        ▼
2. Find Ideal Foot Positions via Raycasts (UpdateDesiredFootTargets)
        │
        ▼
3. Decide Which Legs Step & Animate Arcs  (UpdateGait)
        │
        ▼
4. Align Body to Surface & Prevent Clipping (UpdateBodyPose)
        │
        ▼
5. Solve Exact Joint Angles for All 6 Legs (SolveAllLegs -> HexapodLegIK)
```

Here is how each stage works in plain terms:

---

### 1. 360° Magnetic Locomotion & Corner Climbing (`HexapodController.UpdateLocomotion`)

- **Surface-Tangent Movement:** Instead of moving only on the world's flat XZ ground plane, your `WASD`/`QE` input is projected onto the robot's current local surface plane (perpendicular to `transform.up`). That way, "forward" always follows whatever surface the robot is currently clinging to—even sideways or upside down.
- **Smooth Acceleration:** Velocity smoothly ramps up/down (`acceleration = 9`, `deceleration = 11`) rather than snapping instantly.
- **Climbing Inner 90° Corners (Walls):** Before moving to `nextPos`, a forward `Physics.SphereCast` checks if a vertical wall or module is in front of the robot (`dot(wallNormal, transform.up) < 0.78`). Instead of stopping dead, the code redirects forward motion **up along the wall face** and sets a `_cornerHintNormal` so the robot smoothly pitches onto the wall.
- **Wrapping Around Outer 90° Ledges:** A downward raycast checks if there is still station hull underneath `nextPos`. If the hull drops off (an outer edge), a second "wrap ray" peeks inward and downward around the lip to find the perpendicular face below, letting the robot crawl smoothly over the edge.
- **Zero-G Safety Anchor:** Whenever at least 4 legs are solidly planted, the robot saves `_lastSafePos`. If you try to walk off into empty space where no surface exists, it gently nudges you back onto the hull—and if all 6 legs ever lose contact, it smoothly reels back to `_lastSafePos` instead of floating away forever.

---

### 2. Magnetic Foot Detection & Predictive Placement (`HexapodController.ComputeGroundTarget`)

Each of the 6 legs has a neutral resting spot (`restPositionLocal`) around the chassis. Each frame, the controller computes where each foot *wants* to be on the station hull:

1. **Velocity Lead (Predictive Stepping):** When walking or turning, the target is shifted slightly *ahead* of the leg's resting spot using both linear velocity and rotational velocity ($\vec{\omega} \times \vec{r}$). This makes the robot place its feet proactively in front of its motion rather than dragging them behind.
2. **3-Tier Raycast Probe:** To stick to curved cylinders, walls, and sharp ledges, each foot casts up to three rays against all station colliders (the robot itself sits on Unity's `Ignore Raycast` layer so its rays never hit its own body):
   - **Wall-climb ray:** Shoots outward from the robot's belly toward the foot probe to catch vertical walls ahead.
   - **Primary downward ray:** Shoots along `-transform.up` to find the hull directly beneath the foot.
   - **Ledge-wrap ray:** If the primary ray misses (hanging over a ledge), shoots inward/downward toward the belly to latch onto the side of the ledge.

---

### 3. Gait Scheduling & Stepping Arcs (`HexapodController.UpdateGait`)

A foot stays planted in world space while the chassis moves forward. As the chassis moves, the distance ("foot error") between where the foot is planted (`currentFootWorldPos`) and where it *wants* to be (`desiredWorldPos`) grows.

Once a leg's error exceeds `stepTriggerDistance` (`0.24 m` while moving, `0.10 m` when settling to a stop), the gait scheduler lifts it:

- **Tripod Gait** *(default — fast & agile)*: Splits the 6 legs into two alternating triangles:
  - **Group A:** Front-Left, Mid-Right, Rear-Left
  - **Group B:** Front-Right, Mid-Left, Rear-Right
  - One group of 3 legs stays anchored while the other 3 swing forward together, then they swap.
- **Ripple Gait** *(steady & insect-like)*: At most 2 legs move at once, and `HasAdjacentLegStepping()` guarantees **two neighboring legs never lift at the same time**.

**How a foot moves through the air:**
While a leg is stepping (`stepProgress` goes from `t = 0` to `t = 1` over `stepDuration = 0.19 s`):
- Horizontally, it glides from start to target using a **smoothstep** curve ($3t^2 - 2t^3$) so it accelerates gently off the hull and lands softly.
- Vertically, it lifts in a smooth **sine arc** ($\sin(\pi t) \times \text{stepHeight}$, where `stepHeight = 0.17 m`) along the average of `transform.up` and the surface normal.

---

### 4. Body Alignment, Suspension & Collision (`HexapodController.UpdateBodyPose`)

- **360° Surface Orientation:** The robot averages the surface normals of all grounded feet (plus any active corner-climb/ledge-wrap hint), smooths that normal using framerate-independent exponential damping (`1 - exp(-k * dt)`), and rotates `transform.up` to match using `Quaternion.FromToRotation` + `Slerp`.
- **Ride Height & Walk Bob:** The body smoothly tracks the average height of the grounded feet plus `_currentRideHeight` (`0.44 m` default) and a tiny sinusoidal walking bob (`±0.012 m`) scaled by movement speed.
- **Dynamic Lean:** The visual `Chassis` tilts slightly forward/back (`±3°`) and rolls into strafes (`±3.5°`) for a sense of weight and momentum.
- **Solid-Body Depenetration (`ResolveChassisCollisions`):** Even without a `Rigidbody`, the robot can't clip through handrails, trusses, or towers. A `SphereCollider` (`radius = 0.22 m`) on the root runs `Physics.OverlapSphereNonAlloc` + `Physics.ComputePenetration` every frame and pushes the chassis cleanly out of any overlapping station geometry.

---

### 5. Analytical 3-DOF Inverse Kinematics (`HexapodLegIK.SolveIK`)

Each leg is a 3-joint mechanical chain built by `HexapodBuilder`:

```text
Mount (fixed to chassis)
  └── CoxaJoint  (Y-axis yaw,   length = 0.22 m) — aims the leg horizontally
        └── FemurJoint (X-axis pitch, length = 0.48 m) — upper leg segment
              └── TibiaJoint (X-axis pitch, length = 0.68 m) — lower leg segment
                    └── FootTip (rubber pad)
```

Given a target 3D point in world space (`currentFootWorldPos`), **Inverse Kinematics (IK)** answers: *"What exact angles do the 3 servo motors need so `FootTip` lands on that point?"*

Instead of using an iterative approximation (which can oscillate or take many steps), `HexapodLegIK` solves it **analytically in one pass** using trigonometry:

1. **Coxa Yaw (Horizontal Aim):**
   Transforms the target point into the leg mount's local space (where `+Z` points straight outward) and computes:
   $$\text{yaw} = \operatorname{atan2}(x, z)$$
   clamped to the servo limit (`±68°`).

2. **Project into the 2D Vertical Leg Plane:**
   Transforms the target into the rotated coxa's local space and subtracts `coxaLength` (`0.22 m`). Now the problem is just a flat 2D triangle made of three known side lengths:
   - $L_f$ = `femurLength` (`0.48 m`)
   - $L_t$ = `tibiaLength` (`0.68 m`)
   - $d$ = straight-line distance from the femur joint to the foot target (clamped between $|L_f - L_t| + 0.02$ and $L_f + L_t - 0.005$ so the leg never overextends or produces `NaN`).

3. **Law of Cosines (Knee-Up Solution):**
   Using the Law of Cosines on that triangle:
   $$\cos(\alpha) = \frac{L_f^2 + d^2 - L_t^2}{2 L_f d}, \qquad \cos(\beta) = \frac{L_f^2 + L_t^2 - d^2}{2 L_f L_t}$$
   - `targetAngle = atan2(dUp, dForward)` is the angle straight to the foot.
   - Adding `alpha` lifts the femur **above** the target line (creating the spider-like "knee-up" posture), and `π - beta` bends the tibia downward to meet the foot.
   - In Unity's left-handed coordinate system, negative X-rotation pitches `+Z` upward and positive X-rotation pitches `+Z` downward, giving the final exact Euler angles for `femurJoint` and `tibiaJoint`.

---

## Script Reference

| File | Responsibility |
|---|---|
| `Assets/Scenes/HexapodDemo.unity` | Main demo scene containing the bootstrapper. |
| `Assets/Scripts/HexapodBuilder.cs` | Procedurally builds the chassis, visor, and 6 articulated 3-DOF legs from Unity primitives. |
| `Assets/Scripts/HexapodLegIK.cs` | Analytical 3-DOF knee-up inverse kinematics solver and per-leg stepping state. |
| `Assets/Scripts/HexapodController.cs` | Input, 360° magnetic locomotion, corner/ledge wrapping, Tripod & Ripple gaits, body alignment, and collision depenetration. |
| `Assets/Scripts/HexapodCameraFollow.cs` | Smooth orbital follow/zoom camera aligned to the robot. |
| `Assets/Scripts/HexapodHUD.cs` | On-screen controls guide and live telemetry overlay (speed, ride height, gait mode, grounded leg count, repair progress). |
| `Assets/Scripts/HexapodRepairTool.cs` | Detects nearby damaged station modules and fires an animated cyan welding laser (`LineRenderer`) when holding `Space`. |
| `Assets/Scripts/SpaceStationRepairPoint.cs` | Repairable station fault modules with pulsing warning beacons, animated electric sparks, and progress tracking. |
| `Assets/Scripts/HexapodSceneBootstrap.cs` | Procedurally builds the multi-level ISS exterior environment (Kibo, ELM-PS, Exposed Facility, JEMRMS arm, Harmony, Columbus, Destiny, trusses, solar arrays, Earth/stars) and 5 repair objectives. |
| `Assets/Scripts/HexapodMaterials.cs` | Procedural URP material and texture generators (ribbed ISS hull, solar cells, hazard stripes, Earth clouds). |
| `Assets/Scripts/Editor/HexapodEditorMenu.cs` | Unity Editor menu shortcuts (`Hexapod > Build Complete Demo Scene`, `Hexapod > Create Hexapod Robot Only`). |
| `Assets/Scripts/Editor/HexapodURPSetup.cs` | Configures Universal Render Pipeline (URP) assets for the project. |
