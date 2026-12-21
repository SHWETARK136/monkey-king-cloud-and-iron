# Monkey King: Cloud & Iron (Unity Android — Landscape)

Starter Unity 6 LTS codebase implementing the blueprint for an accessible 3D Sun Wukong action-adventure brawler on Android, locked to **Landscape** mode (`Landscape Left` / `Landscape Right`, portrait disabled), with **automated Editor setup**, **automated headless APK/AAB build script**, and ready-to-wire **Google Play Games Services v2** & **Google Play Billing (Unity IAP 5.x)** integrations.

> **Note:** This repository contains Unity C# source files and project configuration. Because Unity Editor is not installed on the generation VM, no `.apk`/`.aab` binary has been compiled yet.

---

## Quick Start (Open & Play in Minutes)

1. Open **Unity Hub** and add the folder `MonkeyKingCloudAndIron/` with **Unity 6 LTS** (and the **Android Build Support** module: SDK/NDK/OpenJDK).
2. Wait for Unity to import packages from `Packages/manifest.json`.
3. In the Unity menu bar, click:
   **`Monkey King` → `1. Auto-Setup Landscape Android Project`**
   This automatically:
   - Enforces Landscape orientation (Left & Right only; Portrait disabled).
   - Configures Android **IL2CPP**, **ARM64**, **ASTC**, and `minSdkVersion` API 29+.
   - Generates starter `ScriptableObject` assets (`Form_StoneApe`, `Form_WindCicada`, and ethical non-P2W shop items).
   - Creates and registers `Assets/_Project/Scenes/Chapter1_AutoSetup.unity`.
4. Press **Play** in Unity Editor (or build to an Android phone via **`Monkey King` → `2. Build Android APK (Landscape)`**).
   - *Keyboard test fallback inside Editor:* `WASD` move, `J` strike (hold briefly to prepare deflect), `K` heavy / *Ruyi Jingu Bang* extend, `Space` Cloud Dodge, `L` 72 Bian transformation (*Stone Ape* / *Wind Cicada*), `E` *Huoyan Jinjing* Golden Eye reveal (exposes the violet illusion enemy!), `Q` Gourd heal, `R` Bajie assist.
   - *On Android touchscreen:* Left-thumb virtual joystick + right-thumb safe-area action arc + `Menu / Store` drawer (accessibility flip left/right, difficulty toggle, Sign in with Google, Cloud Save sync, Ethical Store with confirmation modal & Restore Purchases).

---

## Connecting Live Google Play Services & Billing

### 1. Google Play Games Services v2 (Sign-In & Cloud Saves)
1. Download the official **Google Play Games plugin for Unity (v2)** `.unitypackage` from Google's GitHub (`playgameservices/play-games-plugin-for-unity`) and import it. *(Do not install Unity's `Platform Toolkit for Google Play Games Services` in the same project to avoid dependency conflicts.)*
2. Configure your app ID and **both** Upload and Play App Signing SHA-1 fingerprints in Google Play Console, then paste the Android XML resources into **`Window` → `Google Play Games` → `Setup` → `Android setup`**.
3. Add the scripting define symbol **`HAS_PLAY_GAMES_V2`** in **Project Settings → Player → Android → Other Settings → Scripting Define Symbols**.
   - `PgsAuthService` automatically uses `PlayGamesPlatform.Instance.Authenticate`, `ManuallyAuthenticate`, and `RequestServerSideAccess`.
   - `PgsCloudSaveService` automatically uses `ISavedGameClient` (`OpenWithAutomaticConflictResolution`, `ReadBinaryData`, `CommitUpdate`).

### 2. Google Play Billing (Unity IAP 5.x / Billing Library 8.x+)
- `Packages/manifest.json` includes `com.unity.purchasing` (`5.0.4`, which bundles Google Play Billing Library 8.x). Confirm the latest compatible patch in Unity Package Manager before releasing.
- Create matching **non-consumable** product IDs in Play Console:
  - `unlock_full_story`
  - `cosmetic_autumn_ink`
  - `cosmetic_golden_lotus`
- Wire the Unity IAP 5.x Coded IAP sample callbacks into `PlayBillingService.HandleStorePending`, `HandleStorePurchased`, and `HandleStoreFailed`.
- **Production verification:** Send `(productId, purchaseToken)` to your HTTPS backend to verify via the Google Play Developer API and acknowledge purchases within **3 days** (unacknowledged purchases auto-refund on Google Play).

---

## Automated Android Builds

- **Local CLI:** Run `Build/build_android.sh` (set `UNITY_BIN` to your Unity executable path).
- **GitHub Actions:** `.github/workflows/unity-android-build.yml` builds an Android Landscape APK on demand once you configure `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` secrets.

## Current Play Store Compliance Checklist (Verify Before Submission)
- Confirm **Target API level** meets current Google Play requirement (API 36+ required as of Aug 31, 2026).
- Confirm **16 KB memory page size** compatibility for ARM64 `.so` libraries in Unity + any third-party plugins.
- Complete **Data Safety** form, add **Privacy Policy URL**, and provide **in-app / web account deletion** if linking player accounts to a backend server.
