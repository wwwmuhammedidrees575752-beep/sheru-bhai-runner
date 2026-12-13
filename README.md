# Sheru Bhai Runner 🦁 (Unity 6, 3D, Android first)

A 3D endless runner. Sheru Bhai, a gangster lion in a white kurta, gold chains and black shades, sprints
through **Kuwait City at sunset**. He jumps over cones, double-jumps camels, runs across police-car roofs
and slides under flying chappals.

Everything is built from code: the 3D models, sky, UI and sounds all have placeholders, so the project runs
**with zero art files**. To use your own art, drop it into `Assets/Resources/` (see `Assets/_Sheru/ART_GUIDE.md`).

---

## Step 1: Install the tools (one time)

1. Install **Unity Hub**, then install **Unity 6 LTS** (6000.x).
   Tick **Android Build Support** with **OpenJDK** and **Android SDK & NDK Tools**.
   (Tick iOS Build Support later, when you want iOS.)
2. In Unity Hub: **Add > Add project from disk** and pick the `SheruBhaiRunner` folder. If Hub says the
   editor version (6000.3.0f1) isn't installed, choose any installed **Unity 6** version.
3. Open it. The first import downloads the packages listed in `Packages/manifest.json`:

| Package | Version | Why |
|---|---|---|
| `com.google.ads.mobile` (OpenUPM) | 11.7.0 | AdMob banner, interstitial, rewarded, consent (UMP) |
| `com.unity.purchasing` | 5.6.2 | Google Play Billing (in-app purchases) |
| `com.google.play.games` (OpenUPM) | 2.3.0 | Play Games Services v2 leaderboard |
| `com.unity.external-dependency-manager` | 2.1.1 | Resolves the Android libraries above |

> If Unity asks which **External Dependency Manager** to use, choose **"Use Unity's External Dependency Manager"**.
> If it asks to resolve Android dependencies, click **Enable / Resolve**.

All three plugins are optional at compile time. `Sheru.Runtime.asmdef` uses *version defines*
(`SHERU_ADMOB`, `SHERU_IAP`, `SHERU_GPGS`), so a missing plugin never breaks the build.
Ads and purchases are simulated in the Editor instead.

## Step 2: Set up the project

Menu **Sheru Bhai > 1. Setup Project**. This:
- Sets the package name `com.sherubhai.runner` (**change it to your own** in `Editor/SheruSetup.cs` or Player Settings).
- Selects IL2CPP, ARM64 + ARMv7, min API 24 (AdMob's minimum), target API = highest installed, and portrait.
- Creates `Assets/Scenes/Main.unity` and adds it to the build.
- Keeps the shaders and fog variants that the runtime-built visuals need.
- Uses `Assets/Resources/logo.png` as the app icon, if it's there.

Press **Play** to test in the Editor:

| Action | Phone | Keyboard |
|---|---|---|
| Jump (hold = higher) | tap / hold | Space, W, ↑ |
| Double jump | tap again in the air | press again |
| Slide (fast-fall in the air) | swipe down | S, ↓ |
| Change lane | swipe left / right | A/D, ←/→ |
| Pause / back | II button / Back | Esc |

Handy menus: **Sheru Bhai > Give 50,000 Test Coins** and **Reset Save Data**.

## Step 3: Add your art (optional)

- `Assets/Resources/logo.png` appears on the splash screen and the home screen, and is the app icon.
- `Assets/Resources/sheru/`: a 3D model with `Run/Jump/DoubleJump/Slide/Crash/Idle` animator states, **or**
  2D frames in `sheru/sprites/` (`run_00.png`, `jump_00.png`, `slide_00.png`, `crash_00.png`, ...).
- `Assets/Resources/audio/`: `music`, `jump`, `coin`, `crash`, `record`.

Details and hitbox sizes are in **`Assets/_Sheru/ART_GUIDE.md`**.

---

## How it works (file by file)

| Area | File | What it does |
|---|---|---|
| Boot | `Core/GameManager.cs` | Starts itself in any scene, sets up the sunset lighting, and runs the states Splash → Home → Playing → Dying → Revive offer → Game Over |
| Tuning | `Core/GameConfig.cs` | **All** numbers and IDs: speeds, jump feel, ad unit IDs, product IDs, leaderboard ID, rank thresholds |
| Save | `Core/SaveSystem.cs` | JSON in PlayerPrefs: coins, best score, XP, skins, streak, missions, purchases |
| World | `Gameplay/World.cs` | 3 parallax layers: **road, palms and buildings** at 1×, **hazy towers** at 0.35×, **Kuwait Towers skyline + Gulf** at 0.008× on a no-fog sky camera over a procedural sunset skybox. Spawns obstacle and coin patterns, pools all objects, and re-centres the world every 2 km for float precision. |
| Models | `Gameplay/ModelFactory.cs` | Procedural lion, cone, camel, police car (flashing lights), chappal, coin, palms, street lamps, buildings and Kuwait Towers. Each one can be replaced with your prefab. |
| Player | `Gameplay/PlayerController.cs` | **Jump buffering** (0.15 s), **coyote time** (0.10 s), **variable jump height** (hold = lower gravity for up to 0.22 s), double jump with a flip, slide, fast-fall, landing on car roofs, and a forgiving side-bump |
| Input | `Gameplay/InputHandler.cs` | Tap vs. hold vs. swipe detection with a 70 ms intent window, so swipes never trigger a jump by accident |
| Camera | `Gameplay/CameraRig.cs` | Smooth follow, cinematic home-screen shot, FOV adapted to tall phones, trauma-based **screen shake** |
| FX | `Gameplay/Fx.cs` | **Particles**: coin sparkle, running dust, landing puff, crash burst, confetti, speed lines |
| Audio | `Services/AudioManager.cs` | Music and sound effects. Coin pitch rises on streaks. Missing files are synthesized (including a dhol-style loop). |
| Meta | `Meta/Progression.cs` | Skins, levels/XP, ranks, 7-day login rewards, daily missions |
| UI | `UI/UIManager.cs`, `UI/UIKit.cs` | All screens and popups, built in code. **Hindi speech bubbles** follow Sheru's head. |
| Ads | `Services/AdsManager.cs` | The ad rules listed below |
| IAP | `Services/IAPManager.cs` | Unity IAP 5 `PurchasingController`, restores non-consumables automatically |
| Ranking | `Services/LeaderboardManager.cs` | Play Games Services v2 sign-in, score submission (with an offline retry queue), leaderboard UI |

### Gameplay rules
- Speed starts at 11 m/s and rises by 0.12 m/s every second, up to 30 m/s. Patterns get denser with distance.
- Obstacles unlock gradually: cones first, police cars after 80 m, camels after 160 m, chappals after 280 m, oncoming cars after 1.5 km.
- A tap jump (2.45 m) clears cones and lands you on police-car roofs. **Camels need a held jump (3.2 m) or a double jump (4.1 m).**
  Coin arcs show which one to use.
- Score = metres + 5 × coins. VIP doubles the coins you bank.
- Speech bubbles appear at the start ("Sheru ruk nahi sakta!"), every 500 m, on a new record, on a coin streak, when you dodge a chappal,
  when you land on a car roof, on a side bump, on a crash and on a revive.

### Retention
- **7-day login**: 100 / 200 / 300 / 400 / 600 / 800 / **1,500** coins. Missing a day restarts the streak at day 1.
- **3 daily missions**, picked from 8 types. Targets scale with your level, and claiming pays coins and XP.
- **Levels**: XP comes from distance and coins. Each level-up pays 250 coins.
- **Skins**: White kurta (free), **Gold kurta 2,000**, **Black suit 5,000**, **Royal sherwani 10,000**.
- **Ranks** (by best score): Chooza 0 → Gully Boy 1,500 → Gunda 4,000 → Don 9,000 → Bhai 18,000 → **Sheru Bhai 35,000**.

### Ad rules (exactly as specified)
- **Banner**: home screen only. It's hidden the moment a run starts.
- **Interstitial**: only after game over, when you leave the results screen with Retry or Home. It shows at most once every 3 runs
  and at least 2 minutes after any full-screen ad.
- **Rewarded (always optional)**: revive (once per run, 5-second offer), 2x coins on the results screen, and +100 coins (5 per day).
- **Remove Ads** removes the banner and interstitials. Rewarded ads stay available.
- GDPR consent (UMP) runs before any ad loads. A **Privacy options** button appears in Settings where the law requires one.

### In-app products: create these IDs in Play Console
| Product ID | Type | Grants |
|---|---|---|
| `starter_pack` | One-time (non-consumable) | 5,000 coins + Gold kurta |
| `coins_small` | Consumable | 1,000 coins |
| `coins_medium` | Consumable | 6,000 coins |
| `coins_large` | Consumable | 15,000 coins |
| `remove_ads` | One-time (non-consumable) | No banner or interstitials |
| `vip_pass` | One-time (non-consumable) | 2x coins from every run |

---

## Step 4: Connect Google services

### AdMob
1. Create the app in AdMob, then create Banner, Interstitial and Rewarded ad units.
2. Put the IDs in `Core/GameConfig.cs` (they're Google's **test IDs** now).
3. **Assets > Google Mobile Ads > Settings**: replace the test **App IDs** (`~3347511713` Android / `~1458002511` iOS).
4. Publish `app-ads.txt` on your developer website.
> Keep the test IDs while developing. Tapping your own real ads can get your AdMob account banned.

### Google Play Games Services (leaderboard)
1. In Play Console: **Play Games Services > Setup**. Create the **Android OAuth credentials** using the SHA-1 of your
   **upload key** *and* the **app-signing key** (Play Console > Test and release > App integrity).
2. **Leaderboards > Create** ("Sheru Bhai Ranking", integer, higher is better). Copy its ID into `GameConfig.LeaderboardId`.
3. **Leaderboards > Get resources**: copy the Android XML. In Unity, go to **Window > Google Play Games > Setup > Android setup**, paste it and click Setup.
4. Add yourself as a **tester** in Play Games Services while it's unpublished.

### In-app purchases
1. Upload one AAB to **Internal testing** first. Play only lets you create products once the app uses Billing.
2. **Monetize > Products > In-app products**: create the 6 IDs above and activate them.
3. **Settings > License testing**: add your Gmail address so test purchases are free.

---

## Step 5: Build an APK (to test on a phone)

1. **Sheru Bhai > Build Android APK (test)** creates `Builds/Android/SheruBhaiRunner-1.0.0-1.apk`.
2. Turn on USB debugging on your phone, then run `adb install -r Builds/Android/SheruBhaiRunner-1.0.0-1.apk`.
   (Or use **File > Build Profiles > Android > Build And Run** with the phone plugged in.)

An APK is only for testing. Google Play needs an AAB.

## Step 6: Build the AAB for Google Play

1. **Create an upload keystore** (one time, and **back it up**. Losing it means you can't update the app):
   **Project Settings > Player > Android > Publishing Settings > Keystore Manager > Create New > Anywhere**.
   Pick a password, alias and validity of 25+ years. Then select it under **Custom Keystore**.
2. Version: **Player > Version** (e.g. 1.0.1) and **Bundle Version Code**, which must go up on every upload
   (**Sheru Bhai > Increase Version Code**).
3. **Sheru Bhai > Build Android AAB (Google Play)** creates `Builds/Android/SheruBhaiRunner-<ver>-<code>.aab`.
   If no upload key is set, the Editor warns you (Play rejects debug-signed bundles) and the command-line build stops.
4. Play Console: **Create app > Test and release > Internal testing > Create release**, upload the `.aab`,
   and accept **Play App Signing**.
5. Before production, fill in: **App content** (ads = *Yes*, Data safety: AdMob collects the device/advertising ID,
   content rating, target audience: *not* children, because of the ads), store listing and screenshots.
   Then promote Internal → Closed → Production.

**Command line / CI build:**
```bash
export SHERU_KEYSTORE=/path/upload.keystore SHERU_KEYSTORE_PASS=*** SHERU_KEY_ALIAS=upload SHERU_KEY_PASS=***
"<Unity>/Editor/Unity" -batchmode -quit -projectPath . \
  -executeMethod Sheru.EditorTools.SheruBuild.BuildAabCli -logFile build.log
```
(`BuildApkCli` builds a test APK.)

### Cloud build with GitHub Actions (no Unity on your PC needed for builds)
`.github/workflows/build-android.yml` builds on GitHub's servers with GameCI (Unity 6000.3.30f1) on every push
to `main`, or when you click **Actions > Build Android > Run workflow**.

1. Put this project folder at the **root** of a GitHub repository and push it.
2. Get your license file once: in Unity Hub, **sign in > Preferences > Licenses > Add > Get a free personal license**.
   Then open the file (hidden folders):
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`

   Afterwards, sign out of Unity Hub to free the seat.
3. In the repo: **Settings > Secrets and variables > Actions > New repository secret**:
   - `UNITY_LICENSE`: the whole content of `Unity_lic.ulf`
   - `UNITY_EMAIL` / `UNITY_PASSWORD`: your Unity login (GameCI notes that special characters in the password can cause trouble)
4. Open **Actions**, run **Build Android**, and download **SheruBhaiRunner-apk-N** from the run's *Artifacts* (it's a zip with the APK).
   The first run takes about 30–45 minutes. Later runs are faster thanks to the Library cache.

**Play Store AAB from the cloud (optional):** add your upload key as secrets and the same workflow also produces a signed AAB:
- `ANDROID_KEYSTORE_BASE64`: run `base64 -w0 upload.keystore` (macOS: `base64 -i upload.keystore`). On Windows PowerShell, use
  `[Convert]::ToBase64String([IO.File]::ReadAllBytes("upload.keystore"))`
- `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`

The version code is the workflow run number, so every build installs over the previous one.
Without the keystore secrets, the APK is signed with a throwaway debug key, which is fine for testing. That key can change
between runs, so if Android refuses to update the app, uninstall the old test build first.

---

## iOS later
The code is already cross-platform: iOS ad unit IDs are in `GameConfig`, and IAP 5 picks the App Store automatically.
1. Install iOS Build Support. Switch the platform to iOS.
2. Put your real iOS AdMob App ID in the AdMob settings. Add an App Tracking Transparency message.
3. Leaderboard: in `LeaderboardManager.cs`, use Game Center (`Social.localUser.Authenticate` / `Social.ReportScore`)
   under `#if UNITY_IOS`.
4. Build the Xcode project on a Mac. CocoaPods are resolved by the External Dependency Manager.

## Release checklist
- [ ] Your own package name, logo, and art/sounds (optional)
- [ ] Real AdMob App ID and ad unit IDs, `app-ads.txt` live
- [ ] Leaderboard ID and Play Games resources pasted, both SHA-1s registered
- [ ] 6 in-app products active, test purchase done with a license tester
- [ ] Upload keystore backed up, version code increased
- [ ] Data safety and Ads declaration filled in
