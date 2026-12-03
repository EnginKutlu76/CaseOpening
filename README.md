# Case Opening

A 3D case-opening game prototype developed with **Unity 6000.3.23f1** and the **Universal Render Pipeline (URP)**.

Open a case, watch its 3D lid animation, and reveal an item through a rarity-weighted drop system and roulette-style presentation.

<!-- Replace YOUTUBE_VIDEO_URL with the public YouTube video URL before publishing. -->
**[▶ Watch Gameplay Video](https://www.youtube.com/watch?v=kfSPkp86_oA)** · **[⬇ Download Android APK](https://github.com/EnginKutlu76/CaseOpening/releases/latest/download/CaseOpening.apk)**

## Screenshots

| 20:9 | 16:9 | 4:3 |
|---|---|---|
| ![Gameplay 20:9](Docs/Screenshots/screenshot_20x9.png) | ![Gameplay 16:9](Docs/Screenshots/screenshot_16x9.png) | ![Gameplay 4:3](Docs/Screenshots/screenshot_4x3.png) |

## Gameplay

- **Case opening:** Press **Open Case** to start the 3D case-opening sequence. The latch unlocks before the lid swings open.
- **Roulette reveal:** The main case displays a horizontally scrolling item strip that slows down and stops on the selected reward.
- **Weighted drops:** Item selection uses configurable weights from the case's drop entries. The final result is selected before the roulette animation begins.
- **Skip animation:** The roulette animation can be skipped without changing the selected result.
- **Rarity presentation:** Items are categorized from Consumer Grade through Extraordinary, with rarity-specific visual styling.
- **Weapon showcase:** The additional weapon-case flow presents a weapon directly on a 3D showcase stage rather than using the roulette strip.

## Features

- **3D case model:** A dedicated preview camera renders the case into the UI, with an animated latch and lid.
- **Data-driven drops:** Cases, items, drop weights, and rarity presentation are configured through ScriptableObjects.
- **Animation:** DOTween sequences coordinate case opening, roulette movement, and visual effects.
- **Audio feedback:** Separate sound events support button interaction, case opening, roulette ticks, and winning.
- **Separated gameplay logic:** Drop selection and roulette sequence generation are implemented as separate gameplay services.
- **EditMode tests:** Automated tests are included for the case drop service.

## Architecture

| Area | Responsibility |
|---|---|
| **Core** | Case flow, state transitions, and runtime composition |
| **Data** | Case, item, drop-entry, and rarity-style ScriptableObjects |
| **Gameplay** | Weighted drop selection and roulette sequence generation |
| **Interfaces** | Abstractions for random numbers, drops, and audio |
| **UI** | 3D case presentation, roulette, item cards, result panel, and effects |
| **Editor** | Project setup and UI layout tooling |
| **Tests** | EditMode tests for drop selection |

## Project Structure

```text
Assets/
  _Game/
    Scenes/
      SampleScene.unity
    Scripts/
      Core/
      Data/
      Gameplay/
      Interfaces/
      UI/
    Tests~/
      EditMode/
Builds/
  Android/
    CaseOpening.apk
Docs/
  Screenshots/
    screenshot_20x9.png
    screenshot_16x9.png
    screenshot_4x3.png
Packages/
ProjectSettings/
README.md
```

## Getting Started

### Requirements

- Unity **6000.3.23f1**
- Android Build Support, including Android SDK & NDK Tools and OpenJDK, to create Android builds.

### Run in Unity

1. Clone or download this repository.
2. Open the project in Unity Hub using Unity `6000.3.23f1`.
3. Open `Assets/_Game/Scenes/SampleScene.unity`.
4. Press **Play** in the Unity Editor.

### Run Automated Tests

1. Open **Window → General → Test Runner**.
2. Select **EditMode**.
3. Click **Run All**.

## Android Build

The Android APK can be published as a GitHub Release asset. Upload the build with the exact filename **`CaseOpening.apk`** for the download link below to work.

**[⬇ Download CaseOpening.apk](https://github.com/EnginKutlu76/CaseOpening/releases/latest/download/CaseOpening.apk)**

To create a new build:

1. Open **File → Build Profiles**.
2. Select Android and switch to the Android platform if necessary.
3. Ensure `SampleScene` is included in the build profile.
4. Disable **Build App Bundle** to generate an APK.
5. Click **Build** and choose an output location.

## Project Information

- **Project:** Case Opening
- **Engine:** Unity 6000.3.23f1
- **Render Pipeline:** Universal Render Pipeline (URP)
- **Platform:** Android
- **Project Type:** 3D game prototype
