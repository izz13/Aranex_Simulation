# Aranex Simulation

Unity 6 (`6000.5.6f1`) hexapod spider robot simulation for **Aranex**, featuring a procedurally constructed 6-legged mechanical model, analytical 3-DOF inverse kinematics (Coxa / Femur / Tibia), terrain-adaptive Tripod & Ripple gaits, a space-station repair tool, and keyboard controls.

## Quick Start

1. Clone this repository:
   ```bash
   git clone https://github.com/izz13/Aranex_Simulation.git
   ```
2. Open the cloned `Aranex_Simulation` folder in **Unity Hub** using **Unity `6000.5.6f1`** (or newer Unity 6).
   - *Note:* Unity will automatically regenerate the `Library/` folder on first open (this may take a minute).
3. Open `Assets/Scenes/HexapodDemo.unity`.
4. Press **Play** — the scene, camera rig, and hexapod robot build automatically.
   - *(Optional)* To preview and inspect the robot in Edit Mode before pressing Play, click **Hexapod → Build Complete Demo Scene** in the top menu bar.

## Controls

| Key | Action |
|---|---|
| `W / S` or `Up / Down` | Walk forward / backward |
| `A / D` or `Left / Right` | Turn left / right |
| `Q / E` | Strafe left / right |
| `Left Shift` | Sprint |
| `R / F` | Raise / lower body ride height |
| `Space` | Fire repair laser near damaged modules / reset body height |
| `G` or `Tab` | Toggle gait mode (**Tripod** / **Ripple**) |
| `Right-Click Drag` / `Scroll` | Orbit / zoom camera |

## Project Structure

- `Assets/Scenes/HexapodDemo.unity` — Main demo scene.
- `Assets/Scripts/HexapodBuilder.cs` — Procedurally builds the chassis, sensor visor, and 6 articulated 3-DOF legs.
- `Assets/Scripts/HexapodLegIK.cs` — Analytical 3-DOF knee-up inverse kinematics solver.
- `Assets/Scripts/HexapodController.cs` — Keyboard locomotion (supports both New Input System and Legacy Input), Tripod & Ripple gaits, raycast foot placement, and body pitch/roll stabilization.
- `Assets/Scripts/HexapodCameraFollow.cs` — Smooth follow/orbit/zoom camera.
- `Assets/Scripts/HexapodHUD.cs` — On-screen controls and live telemetry overlay.
- `Assets/Scripts/HexapodMaterials.cs` — Procedural URP material utilities.
- `Assets/Scripts/HexapodRepairTool.cs` & `SpaceStationRepairPoint.cs` — Exterior station repair laser and repairable target modules.
- `Assets/Scripts/HexapodSceneBootstrap.cs` — Generates the environment and terrain obstacles.
- `Assets/Scripts/Editor/HexapodEditorMenu.cs` & `HexapodURPSetup.cs` — Editor menu shortcuts (`Hexapod > Build Complete Demo Scene`, `Hexapod > Create Hexapod Robot Only`) and URP configuration.
