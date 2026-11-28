# D-last — VR Circle Tracing & Motor Rehabilitation System

A Unity Virtual Reality (VR) rehabilitation and motor-skill assessment application built with **BNG (VR Interaction Framework)** and **TextMeshPro**. Patients use virtual markers to trace a target circle on a drawing surface, while the system evaluates motor precision in real time across six geometric and kinematic metrics and logs performance to a live clinician/patient dashboard.

---

## Key Features

- **Multi-Marker VR Drawing & Tracking (`MarkerPathRecorder`, `CircleMarkerParticipant`):**
  - Uses physics raycasting from virtual marker tips onto configurable `drawingLayers` to capture 3D stroke coordinates in real time.
  - Supports multiple independent markers/hands (`MultiMarkerCircleTraceRoundController`), automatically managing active drawing sessions and attempt counting.
- **6-Metric Precision Scoring Engine (`CircleTraceScorer`):**
  - Evaluates each traced circle against a configurable target radius (`CircleTarget`) using weighted metrics:
    1. **Radial Accuracy (35%):** Measures distance deviation from the ideal circle radius.
    2. **Coverage (25%):** Checks angular bucket completion ($360^\circ$) within radial tolerance.
    3. **Sweep (15%):** Tracks total continuous angular progression around the circle.
    4. **Direction (10%):** Rewards consistent clockwise or counter-clockwise motion and penalizes reversals or overtracing.
    5. **Consistency (10%):** Evaluates standard deviation of radial error to measure hand steadiness.
    6. **Continuity (5%):** Penalizes fragmented strokes or large angular jumps.
  - Applies a non-linear **Completion Factor** so incomplete arcs cannot achieve inflated scores.
- **Rehabilitation Analytics Dashboard (`RehabDashboardManager`):**
  - Tracks live session duration (`HH:MM:SS`), total valid attempts, **Last Score**, **Best Score**, **Average Score**, and attempt-to-attempt **Trend** indicators.
  - Displays a live pulsing recording indicator while a stroke is in progress, sub-score progress bars, and a scrollable attempt history log (`AttemptHistoryRow`).
- **VR Avatar IK/Bone Following (`DirectHandFollower`, `HeadFollower`):**
  - Maps tracked VR head and hand targets onto avatar skeleton bones with customizable position and rotation offsets.

---

## Tech Stack & Dependencies

- **Engine:** Unity (3D / VR)
- **Language:** C#
- **Packages / Frameworks:**
  - **BNG (VR Interaction Framework)** — Required for the `Marker` component (`using BNG;`).
  - **TextMeshPro (`TMPro`)** — Required for all UI scorecards, timers, and history rows.
  - **Unity UI (`UnityEngine.UI`)** — Required for progress fill bars and dashboard panels.

---

## Project Architecture

```text
Scripts/
├── Core Tracing & Recording
│   ├── CircleTarget.cs                        # Generates and renders the 3D reference circle via LineRenderer
│   ├── MarkerPathRecorder.cs                  # Raycasts from marker tip to board and records 3D stroke points
│   └── CircleMarkerParticipant.cs             # Links a BNG Marker with its MarkerPathRecorder
│
├── Round Management & Scoring
│   ├── CircleTraceScorer.cs                   # Projects 3D points onto the circle plane & computes 6-metric score
│   ├── MultiMarkerCircleTraceRoundController.cs # Coordinates multi-marker rounds, active state & valid attempt counts
│   └── CircleTraceRoundController.cs          # Single-marker round controller (legacy/alternative setup)
│
├── UI & Rehabilitation Dashboard
│   ├── CircleScoreUI.cs                       # Displays immediate percentage score, qualitative label & attempt count
│   └── RehabDashboardManager.cs               # Full session telemetry, sub-score bars, history log & DashboardEventProxy
│
└── VR Avatar Tracking
    ├── DirectHandFollower.cs                  # Syncs left/right avatar hand bones to VR hand targets
    └── HeadFollower.cs                        # Syncs avatar head bone to VR headset target
```

---

## Scene Setup Guide

1. **Create the Target Circle:**
   - Add an empty GameObject with `CircleTarget`, a `LineRenderer`, and an `AudioSource`.
   - Configure the `Radius` (default `0.25m`) and `Sample Count` (default `120`).
2. **Configure the Drawing Board:**
   - Ensure the whiteboard/surface has a Collider assigned to the layer specified in `MarkerPathRecorder.drawingLayers`.
3. **Set Up VR Markers:**
   - Attach `Marker` (BNG), `MarkerPathRecorder`, and `CircleMarkerParticipant` to each marker prefab/object.
   - Assign the `markerTip` Transform at the nib of the marker (pointing along `markerTip.up`).
4. **Configure Scoring & Round Control:**
   - Add `CircleTraceScorer` to a manager object and link `CircleTarget`.
   - Add `MultiMarkerCircleTraceRoundController`, populate the `Marker Participants` array, and assign `CircleTraceScorer` and `CircleScoreUI`.
5. **Configure the Rehab Dashboard:**
   - Attach `RehabDashboardManager` to your Canvas/UI manager, assign `roundController`, `scorer`, and link the TextMeshPro labels, fill-bar `Image` components, and `AttemptHistoryRow` prefab.

---

## Scoring Thresholds

| Score Range | Feedback Label |
| :--- | :--- |
| `95% – 100%` | **Perfect** |
| `85% – 94.9%` | **Excellent** |
| `75% – 84.9%` | **Great** |
| `65% – 74.9%` | **Good** |
| `50% – 64.9%` | **Fair** |
| `35% – 49.9%` | **Poor** |
| `15% – 34.9%` | **Bad** |
| `< 15%` | **Very Bad** (Not counted as a valid attempt by default) |

---

## License

Specify your project license here (e.g., MIT License).