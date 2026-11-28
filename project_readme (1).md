# VRehab: Virtual Reality-Based Rehabilitation System for Hand and Shoulder

**VRehab** is an interactive Virtual Reality (VR) rehabilitation prototype built in **Unity** for **Meta Quest** headsets. Designed to address low patient adherence and limited real-time feedback in traditional upper-limb physical therapy, VRehab guides patients through circular hand-and-shoulder tracing exercises using a virtual chalk/marker tool and evaluates motor performance in real time.

> **Academic Context:** Developed as a Computer Science Graduation Project at **Jamoum University College, Umm Al-Qura University** (Group 10, June 2026).

---

## Key Features

* **Interactive VR Therapy Environment:** Immersive clinical-style VR room featuring a virtual whiteboard, multi-marker support, and avatar hand/head tracking (`DirectHandFollower`, `HeadFollower`).
* **Real-Time Raycast Path Recording:** Tracks the virtual marker tip (`MarkerPathRecorder`) on contact with the drawing surface (`LayerMask`), filtering noise via minimum point-distance thresholds (`minPointDistance`).
* **6-Metric Kinematic Scoring Engine:** Evaluates every circular stroke across six weighted dimensions (`CircleTraceScorer`) with completion-factor scaling and overtrace penalties.
* **In-VR Rehabilitation Dashboard:** Displays live session duration (`HH:MM:SS`), patient name, valid attempt counts, last/best/average scores, attempt-over-attempt trend indicators (`▲`/`▼`), per-metric sub-score bars, and a scrollable attempt history log (`RehabDashboardManager`).
* **Immediate Visual & Audio Feedback:** Color-coded feedback tiers (`Very Bad` through `Perfect`) paired with audio cues upon target initialization (`CircleTarget`).

---

## System Architecture

VRehab follows a modular 3-tier design:

1. **Presentation Layer**
   * **VR Environment & Avatar Rig:** Unity 3D scene with XR Interaction Toolkit / BNG VR Framework integration, mapping VR controller and HMD transforms to avatar bones.
   * **World-Space UI:** Board-mounted score readout (`CircleScoreUI`) and wall-mounted session analytics panel (`RehabDashboardManager`).
2. **Application Layer**
   * **Movement Tracking (`MarkerPathRecorder`):** Fires `OnBoardTouchStart` / `OnBoardTouchEnd` events and records 3D surface hit points.
   * **Round Management (`MultiMarkerCircleTraceRoundController` & `CircleTraceRoundController`):** Coordinates single- or multi-marker sessions and filters valid attempts (`minimumScoreToCountAttempt`).
   * **Performance Evaluation (`CircleTraceScorer`):** Projects 3D points onto the target circle's local 2D plane and computes accuracy and completion metrics.
3. **Data Layer (Planned Extension)**
   * Conceptual ER schema (`Therapist`, `Patient`, `Exercise Plan`, `Exercise Session`, `Exercise Module`, `Assessment`) designed for future persistent storage and clinical progress tracking.

---

## Scoring Methodology

`CircleTraceScorer` projects recorded 3D points onto the target circle's plane (`center`, `right`, `up`) and evaluates six weighted metrics:

| Metric | Default Weight | Description |
| :--- | :---: | :--- |
| **Radial Accuracy** | `35%` | Measures deviation from the target radius (`perfectRadiusError = 2.5 mm`, `maxRadiusError = 35 mm`). |
| **Coverage** | `25%` | Percentage of angular buckets (`180` buckets / $2^\circ$ resolution) hit within `coverageRadiusTolerance`. |
| **Sweep** | `15%` | Total continuous angular travel ($0^\circ$–$360^\circ$) in the dominant drawing direction. |
| **Direction** | `10%` | Ratio of forward angular steps vs. reversals, scaled by an overtrace repetition penalty. |
| **Consistency** | `10%` | Standard deviation of radial error across the stroke to measure hand steadiness. |
| **Continuity** | `5%` | Penalizes sudden angular jumps exceeding `maxGapDegreesForContinuousStroke` ($14^\circ$). |

The weighted base score is multiplied by a non-linear **Completion Factor** ($\min(\text{Coverage}, \text{Sweep})$), requiring at least **25%** circle completion to register a non-zero score.

### Feedback Thresholds

| Score Range | Feedback Label |
| :--- | :--- |
| `95% – 100%` | **Perfect** |
| `85% – 94.9%` | **Excellent** |
| `75% – 84.9%` | **Great** |
| `65% – 74.9%` | **Good** |
| `50% – 64.9%` | **Fair** |
| `35% – 49.9%` | **Poor** |
| `15% – 34.9%` | **Bad** |
| `< 15%` | **Very Bad** (Excluded from valid attempt count by default) |

---

## Project Scripts Overview

```text
Assets/Scripts/
├── CircleTarget.cs                           # Generates & renders the target circle via LineRenderer and triggers start audio
├── MarkerPathRecorder.cs                     # Raycasts marker tip onto board layers and records 3D stroke points
├── CircleMarkerParticipant.cs                # Links a BNG Marker component with its MarkerPathRecorder
├── CircleTraceRoundController.cs             # Single-marker round lifecycle handler
├── MultiMarkerCircleTraceRoundController.cs  # Multi-marker round manager & valid attempt counter
├── CircleTraceScorer.cs                      # 6-metric geometric and kinematic circle evaluation engine
├── CircleScoreUI.cs                          # On-board percentage, feedback label, and attempt counter UI
├── RehabDashboardManager.cs                  # Full session dashboard, sub-score bars, history rows, & DashboardEventProxy
├── DirectHandFollower.cs                     # Maps VR controller targets to avatar hand bones with position/rotation offsets
└── HeadFollower.cs                           # Maps VR headset target to avatar head bone
```

---

## Prerequisites & Tech Stack

* **Engine:** Unity 3D (Unity 6 / URP with TextMeshPro)
* **Target Hardware:** Meta Quest VR Headset & Touch Controllers (Android VR build)
* **VR Frameworks:** Unity XR Interaction Toolkit & BNG VR Interaction Framework (`BNG.Marker`)
* **Language:** C#

---

## Setup & Scene Configuration

1. **Clone the Repository:**
   ```bash
   git clone https://github.com/Ammar-majed/D-last.git
   cd D-last
   ```
2. **Open in Unity:** Open the project folder in Unity Hub and ensure `TextMeshPro` and the required XR/BNG packages are imported.
3. **Configure the Target Board:**
   * Assign a Collider on a dedicated `Drawing` layer to your virtual whiteboard.
   * Attach `CircleTarget` with a configured `LineRenderer`, `AudioSource`, and target `Radius` (default `0.25m`).
4. **Configure Markers:**
   * Attach `Marker` (BNG), `MarkerPathRecorder` (set `markerTip` and `drawingLayers`), and `CircleMarkerParticipant` to each virtual chalk/marker prefab.
5. **Wire Up Controllers & UI:**
   * Assign all `CircleMarkerParticipant` instances, `CircleTraceScorer`, and `CircleScoreUI` to `MultiMarkerCircleTraceRoundController`.
   * Link `MultiMarkerCircleTraceRoundController` and `CircleTraceScorer` to `RehabDashboardManager` along with the TextMeshPro and UI Image references.
6. **Build & Deploy:** Switch platform to **Android** in Unity Build Settings and deploy to your Meta Quest headset.

---

## Current Limitations & Future Roadmap

* **Current Scope:** Implemented as a functional prototype focusing on circular hand-and-shoulder motion without persistent database storage or clinical trials.
* **Planned Exercises:** Pendulum exercises, isometric rotations, resistance band external rotations, wall slides/finger walks, scapular stabilization, and functional VR reach-and-grab tasks.
* **Planned Platform Features:** Long-term session persistence (SQLite/cloud backend), therapist monitoring portal, SPADI/pain assessment logging, and adaptive difficulty scaling.

---

## Team & Acknowledgments

* **Project Team (Group 10):**
  * Ammar Majed Alharbi
  * Nawaf Fahad Alsulami
  * Mohammed Zuhair Alsabhani
  * Abdulaziz Siraj Alqurashi
  * Bander Abdullah Allhyani
* **Supervisor:** Dr. Abdulaziz Alshaer — Department of Computer Science, Jamoum University College, Umm Al-Qura University.