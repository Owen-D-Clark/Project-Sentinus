# Project Sentinus — Desktop completion package

## Scope
This package addresses the requested desktop changes: Sun/Earth/satellite visualization, attitude validation, file telemetry hardening, full-orbit timeline verification, deployable appendage behavior, eclipse indication, and a local status-word preview. It deliberately does NOT add VR or live TCP/WebSocket handling. Status bits RX_OK and DATA_FRESH cannot truthfully be set by an offline file player; they remain 0 (N/A), and nothing is sent to the simulator.

The scripts compile against the project's EXISTING `ITelemetrySource`, `SpacecraftState`, `TelemetryFrame`, `DeploymentData`, `HelloMessage`, `SunData`, `TelemetryCoordinates`, `OrbitCamera`, and `OrbitTrailController`. Do not duplicate these existing class declarations.

### 0. Backup your scene and scripts
* Duplicate `MainScene` and back up the existing `FileTelemetrySource.cs` and `TelemetryController.cs`.
* Stop Play mode before changing scripts.
* Replace the existing files with the two identically named files in `Scripts/`. Do not keep old and new copies with the same class names.
* Copy the other five scripts into `Assets/Scripts/Simulation` (or another scripts folder).
* Copy `sample_vr_frames.ndjson` into `Assets/StreamingAssets/`. It is 1,134 frames covering MET 0–5665 s. If you already have that file, you can use your existing copy.
* In `TelemetryManager > TelemetryController > File Name`, set **sample_vr_frames.ndjson**. Verify Satellite and Earth references remain assigned. `SpinFree` must stay disabled on Earth.

### 1. Sun and eclipse — main client requirement
1. Unity Hierarchy > Create Empty > `SunLightingManager` (root level).
2. Create a GameObject > Light > Directional Light named `TelemetrySun`. If there is already a directional light, use it rather than creating two active competing lights.
3. Add `SentinusSunLighting` to `SunLightingManager`.
4. Drag `TelemetryManager` into its **Telemetry** field and `TelemetrySun` into **Sun Light**.
5. Set **Full Sun Intensity** 1.25 and **Eclipse Intensity** 0. Leave **Use Sun Fraction** enabled.
6. Optional: create a TMP `SunStatusText` under `MissionUI`, assign it to **Sunlight Text**.
7. At MET 0 light is on; MET 1980–3995 sunlight is off; MET 4000 light is back on. Note: Unity ambient lighting can still illuminate shadowed objects when the direct light is zero; reduce Environment Lighting/Ambient Intensity if you need a visibly dramatic eclipse, while keeping UI text readable.
8. Optional: enable **Show Debug Rays** to verify the yellow arrow from the spacecraft points toward the Sun. The `sun.dir_eci` vector is Earth-centered inertial, not spacecraft-local.

### 2. Verify attitude and spacecraft +Z camera face — main client requirement
1. Hierarchy > Create Empty `AttitudeCheck`.
2. Add `SentinusAttitudeCheck`, assign **TelemetryManager**.
3. Optional: create `AttitudeStatusText` TMP inside `SatelliteInfoPanel` and assign it.
4. Enable **Draw Body Axes** and open Scene view during Play to see red (+X), green (+Y), blue (+Z) rays.
5. Seek MET 1300 or 1980: `+Z to Earth` should read ~0 degrees (subject to floating-point interpolation). Earlier tumbling/detumble frames need not be aligned. MET 4400 target tracking should show ~25 degrees; near MET 5000 it should return to ~0 degrees.
6. If the bus model's imager is not on the Unity local +Y face, reorient the `SatelliteModel` child visually; do not override the satellite parent quaternion.

### 3. File telemetry robustness, timeline, and large speed jumps
* The new `FileTelemetrySource` interpolates position, quaternion and GMST, holds discrete state labels until their timestamps, and skips malformed/duplicate/out-of-order state lines with warnings.
* Unknown JSON fields are ignored by Unity JsonUtility. No socket threading is necessary or implemented for file playback.
* At 64x, 5 seconds between frames corresponds to just 0.078 seconds. Playback never depends on one update per input frame; position and trail are reconstructed by mission time.
* To add seeking: Under `MissionUI`, create a UI Slider named `MissionTimelineSlider`; create a nearby TMP text `MissionTimeText`.
* Create empty `TimelineController` and add `SentinusTimelineUI`; assign `TelemetryManager`, Slider and text. No inspector OnValueChanged binding is required; the script handles it.
* Its script uses `Slider.SetValueWithoutNotify` to prevent recursive seeks. Slider range is normalized 0–1.
* Your existing `OrbitTrailController` reads `GetOrbitTrailPositions` from `TelemetryController`; it remains compatible.

### 4. Solar wing deployment, antenna, JAMMED state — stretch goals
1. **Remove/disable the old `SatelliteDeploymentController`** component from `Satellite` (otherwise it fights the new script).
2. Add `SentinusAppendages` to `Satellite`. Assign `TelemetryManager`, `SolarWing_PY`, `SolarWing_MY`, and `Antenna_Deployed`.
3. Leave **Fraction Controls Wing Extension** ON.
4. Optional: add TMP `DeploymentStatusText` inside your mission UI and assign it. It shows both wing fractions, antenna state and SADA angle.
5. At MET 600 antenna appears. At MET 1300–1330 +Y wing extends. At MET 1400–1430 -Y wing extends. At MET 1980 both fully deployed.
6. In this proof of concept, the panel cubes extend continuously from the bus instead of modeling two true folding plates. More faithful two-panel hinging still requires proper hinge pivots/model geometry. The SADA angle is displayed but not physically rotating the panels in this placeholder implementation.
7. If a live/edited telemetry frame says `antenna.state = JAMMED`, the antenna placeholder becomes red and the UI displays `! JAMMED !`. The supplied full-orbit recording never contains JAMMED; this state requires an explicit offline injection test.
8. Wing cubes must remain children of Satellite and be placed/rotated as described in the previous setup. Their initial position and scale are captured in `Awake` as the fully extended state. Do not disable `Satellite`.

### 5. Local status word — stretch goal, not a network transmission
1. Create root `StatusManager`, add `SentinusStatusWord`.
2. Assign `TelemetryManager` and `Main Camera`; optional TMP label.
3. CurrentWord is a numeric bitmask. File-mode RX_OK=0 and DATA_FRESH=0 because no actual live packets arrive. PARSE_OK (bit 1) is set only if the file loaded with zero rejected lines. RENDERING (bit 2) approximates an active enabled camera, DEPLOY_SHOWN (bit 4) means deployment data is present, and optional FRAMERATE_OK (bit 5) is locally estimated.
4. This is a **local status preview only**; the slideshow's 'send a status line back once a second' is reserved for the future live network implementation. Do not claim to have implemented outbound status messages yet.

### 6. Required timeline acceptance test
Press Play, switch to Earth View, enable orbital trail, add mission slider. Seek to the MET values below and confirm the UI/visual response. Use 1x near transitions. A spreadsheet summary of transitions is included as `TIMELINE_VERIFICATION.csv`.

| MET (s) | Expected |
|---:|---|
| 0 | tumbling (AOCS OFF), wings STOWED, antenna STOWED, sunlit |
| 300 | DETUMBLE starts |
| 600 | antenna DEPLOYED |
| 900 | AOCS NOMINAL begins; spacecraft still converging on nadir |
| 1300–1330 | +Y wing DEPLOYING to DEPLOYED |
| 1400–1430 | -Y wing DEPLOYING to DEPLOYED |
| 1980 | eclipse begins; Sun directional light should be off |
| 4000 | eclipse ends; Sun directional light restored |
| 4300 | AOCS SLEW begins |
| 4400–4700 | TARGET_TRACK; camera +Z approximately 25 degrees off nadir |
| 4700–4800 | return slew to NADIR |
| 5000 | camera +Z aligned with Earth again |
| 5665 | final recorded state (sample ends just short of stated 5670-s period) |

## What is and is not complete
* Implemented in code (Unity validation remains for you to run): Sun direction/eclipse, file seek/reverse/interpolation, invalid-line handling, attitude diagnostic, moving wing cubes, antenna JAMMED indication, offline status bitmask.
* Unimplemented by agreement: VR, network socket/live data, receiving/sending actual network status, chaos-network testing and threads. Also not implemented: physically accurate folding 2-panel meshes, SADA mechanical rotation.
* Existing core scripts such as OrbitCamera, SatelliteInfoUI, and OrbitTrailController do NOT need replacement.
* Be wary of Inspector serialization retaining your old filename after you replace TelemetryController.cs; change filename explicitly.
