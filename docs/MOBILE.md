# Gabalio's Den on iOS and Android

*Formerly "Galio's Den". The repository, the web address, the bundle identifier and the code keep the old spelling.*

The game is prepared for both stores: the code runs on a phone, the player settings, icons and privacy manifest are in the project, and each build is one command. What is left needs things only Egecan can do: install the Unity modules and Xcode, open the two store accounts, create the signing keys and fill in the store forms.

Nothing here has been compiled for iOS or Android yet, because the machine this was prepared on had neither module. The repository holds no record of a device build. [What is not verified](#what-is-not-verified) lists exactly what that leaves open.

- [What you must do yourself](#what-you-must-do-yourself)
- [What is already done](#what-is-already-done)
- [Build commands](#build-commands)
- [Store forms, answered](#store-forms-answered)
- [Screenshots](#screenshots)
- [Risks](#risks)
- [What is not verified](#what-is-not-verified)

## What you must do yourself

In this order. Steps 1 to 3 cost nothing and can be done today; steps 4 and 5 cost money and take days to be approved, so start them early.

### 1. Finish the rename first

The game's title is **Gabalio's Den**: the Hall, the web page and, since 1.0.0, the name under the app's icon (`ProjectSetup.ProductName`) all say it. No save depends on that name. Only the editor's own menu keeps the old spelling. Read [the name risk](#1-the-name) too. The bundle identifier `com.egecanaktan.galiosden` and the store name cannot be changed quietly after the first release, so it is cheap to settle now and expensive later. The identifier is already neutral.

### 2. Install a Unity editor that the stores accept, with both modules

The project is on Unity 6000.3.30f1; install that version. It was on Unity 2022.3.27f1 (May 2024), which can export a build but is too old for a store release in December 2026 (see [the Unity version risk](#2-the-unity-version-is-too-old-for-the-stores)). The two ways forward that were weighed:

| Way | What to install in Unity Hub | Notes |
| --- | --- | --- |
| Stay on 2022.3 | The last public 2022.3 patch (2022.3.62f2 at the time of writing) | Smallest change. Still shows the "Made with Unity" splash on a Personal licence. Check that it can target Android API 36 before relying on it |
| Move to Unity 6 LTS | The current 6000.x LTS | Supported until 2027 and later, targets current Android and iOS, and the splash screen can be turned off on Personal. The project has to be upgraded and retested first |

Whichever you choose, in Unity Hub go to Installs, click the cog on that version, choose Add modules and tick:

- **iOS Build Support**
- **Android Build Support**, with **OpenJDK** and **Android SDK & NDK Tools** under it

If the version changes, open the project once in the new editor, let it upgrade, run the tests (`Window > General > Test Runner`, EditMode and PlayMode) and commit the result. The build scripts read the version from `unity/ProjectSettings/ProjectVersion.txt`, so they follow automatically.

### 3. Install Xcode

Free, from the Mac App Store; a large download, so leave time for it. Apple requires uploads to be built with Xcode 26 or later. Open it once so it installs its components and accept the licence.

### 4. Join the Apple Developer Program (99 USD a year)

<https://developer.apple.com/programs/enroll/>. Enrol as an individual; the seller name on the store will be your legal name. Approval usually takes a day or two. You need an Apple Account with two-factor authentication.

Then, in App Store Connect (<https://appstoreconnect.apple.com>):

1. Under Certificates, Identifiers & Profiles, register the App ID `com.egecanaktan.galiosden` (Xcode can do this for you with automatic signing).
2. My Apps, the plus button, New App: platform iOS, name `Gabalio's Den`, primary language English, bundle ID as above, SKU `galiosden`.

### 5. Open a Google Play Console account (25 USD, once)

<https://play.google.com/console/signup>. Choose a personal account. Google verifies your identity with an ID document and may ask you to confirm that you have an Android device; this can take several days.

Know this before you plan a date: a personal account created after 13 November 2023 cannot publish to production straight away. You must first run a **closed test with at least 12 testers who stay opted in for 14 days in a row**, then apply for production access. Find the 12 people early.

Google shows a contact e-mail address publicly on the store page. Use an address you are happy to have public.

### 6. Create the Android upload key and back it up

The key that signs your uploads. Create it once, outside the repository:

```bash
mkdir -p ~/keys
keytool -genkeypair -v -keystore ~/keys/galios-den-upload.keystore -alias upload \
  -keyalg RSA -keysize 2048 -validity 10000
```

`keytool` comes with any JDK; after step 2 there is one inside the Unity Android module (`PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool`).

- Keep the keystore file and its two passwords in at least two places that are not this laptop: a password manager and an offline copy.
- Never put the keystore or the passwords in the repository. `.gitignore` already refuses `*.keystore` and `*.jks`, and the build reads them from environment variables only.
- When you create the app in Play Console, keep **Play App Signing** on (the default). Google then holds the real app signing key and yours is only the upload key: if you lose it, Google can replace it. Without Play App Signing, a lost key means you can never update the app.

### 7. Publish the privacy policy

`docs/privacy.html` is served at <https://egecan33.github.io/galios-den/privacy.html>, because GitHub Pages serves the `docs` folder of `main`. Both stores ask for this address.

### 8. Build, and play it on a real phone

See [Build commands](#build-commands). Before any upload, play a full run on at least one iPhone and one Android phone and go through [What is not verified](#what-is-not-verified).

### 9. iOS: TestFlight, then review

1. `tools/build-ios.sh`, then open `build/ios/Unity-iPhone.xcodeproj` in Xcode.
2. Select the `Unity-iPhone` target, Signing & Capabilities, tick Automatically manage signing and choose your team. (Or set `GALIOSDEN_APPLE_TEAM_ID` before building and this is filled in.)
3. Plug in your iPhone and run it once from Xcode.
4. Product > Archive, then Distribute App > App Store Connect > Upload.
5. In App Store Connect, the build appears under TestFlight after processing (10 to 30 minutes). Add yourself as an internal tester and install it with the TestFlight app.
6. Fill in the forms ([answers below](#app-store-connect)), add screenshots, choose the build and submit for review.

### 10. Android: internal test, closed test, production

1. Build the signed AAB (see [Build commands](#build-commands)).
2. Play Console, Create app: name `Gabalio's Den`, language English, Game, Free.
3. Testing > Internal testing > Create new release, upload `build/android/galios-den.aab`. Add your own Google account as a tester and install from the link. Internal testing has no review and no waiting.
4. Fill in App content ([answers below](#google-play-console)) and the store listing.
5. Testing > Closed testing: add 12 or more testers, publish the release, wait the 14 days, then Apply for production.

### 11. Every later upload

Each upload needs a higher build number. Set it on the command line; no commit is needed:

```bash
GALIOSDEN_BUILD_NUMBER=2 tools/build-ios.sh
GALIOSDEN_BUILD_NUMBER=2 tools/build-android.sh
```

For a new store version also set `GALIOSDEN_VERSION=1.0.3`.

## What is already done

### In the game code

| Area | What it does on a phone | Where |
| --- | --- | --- |
| Web-only code | The JavaScript bridge (`DllImport("__Internal")`) is compiled only into the WebGL player. Every other platform takes a plain C# path | `Scripts/Game/Platform/WebBridge.cs` |
| Saves | On iOS and Android the family is written to `galiosden.save.json` in `Application.persistentDataPath`: first to a temporary file, flushed to disk, then swapped in, with the previous file kept as `.bak`. A crash mid-write leaves the old save whole. The web build still uses PlayerPrefs, as before | `SaveStore.cs`, `SaveService.cs` |
| Launch options | `?seed`, `?autopilot`, `?speed`, `?fresh` and `?lab` come from the URL on the web. A phone has no URL and gets the plain game; release builds on phones ignore command-line switches too | `WebBridge.cs`, `LaunchOptions` |
| Safe area | The HUD, the Hall, the heir picker, the run summary, the gate and pause screens and every overlay keep their controls out of the notch, the Dynamic Island, the home indicator and Android cutouts. Dark scrims and the top and bottom shades still run to the edge of the glass. The 1080 x 1920 layout is fitted into the safe rectangle | `Scripts/Game/UI/SafeArea.cs` |
| Backgrounding | When the app loses focus or is paused by the system, the run pauses, the family is saved and all audio stops. It resumes on the pause screen | `GameDirector.cs`, `Phone.cs` |
| Screen sleep | The screen stays awake during a run and goes back to the system setting in menus and on the pause screen | `Phone.KeepAwake` |
| Android back | In a run: opens the pause menu, and closes it again. In the Hall: closes an open sheet or card; with nothing open, saves and sends the app to the background. It never quits a run | `Phone.Back`, `GameDirector.cs` |
| Frame rate | 60 fps target on phones, vSync off, 2x anti-aliasing, four pixel lights, no shadows: the same look as the web build | `GameBootstrap.cs` |
| Haptics | A light tap on a Perfect, a heavier one when the heir is hit. Android uses `VibrationEffect` (plain `vibrate` below Android 8); iOS uses `UIImpactFeedbackGenerator` through a small native plugin; other platforms do nothing | `Haptics.cs`, `Plugins/iOS/GaliosDenHaptics.mm` |
| Settings | A Haptics switch in Settings, shown on phones, saved with the family and on by default. Old saves read as on | `SettingsSheet.cs`, Core `SettingsRecord.hapticsOff` |

The web build behaves as before: every phone-only behaviour above is switched on only when the game runs as an installed iOS or Android app.

### In the project settings

| Setting | Value |
| --- | --- |
| Product name | `Gabalio's Den` (`ProjectSetup.ProductName`), the name under the icon since 1.0.0 |
| Bundle identifier (iOS) | `com.egecanaktan.galiosden` |
| Application id (Android) | `com.egecanaktan.gabaliosden` (`MobileBuild.AndroidId`) |
| Version / build | 1.0.3 / 1003 (iOS build number and Android version code) |
| Orientation | Portrait only; status bar hidden |
| iOS | IL2CPP, ARM64, iOS 15.0 or later, iPhone and iPad, requires full screen, other apps' audio keeps playing, launch screen in one plain colour, the first swipe from the bottom edge only wakes the home bar |
| Android | IL2CPP, ARM64 and ARMv7, Android 7.1 (API 25) or later, target API "highest installed", OpenGL ES 3, App Bundle (AAB), internet permission declared (the online leaderboards and the cloud save), no storage permission |
| Splash and launch colour | `#1B1426`, the dusk colour the game opens on |
| Quality level | Medium on phones (Unity's default); the lights, shadows and anti-aliasing that matter are set in code |
| Packages | `com.unity.modules.androidjni` added (needed to talk to the Android vibrator) |

`MobileBuild.Configure` applies all of this again at the start of every mobile build, so a setting changed by hand in the editor cannot leak into a release.

### Icons

Rendered from the game itself (Gatekeeper Galio's face over the den's entrance), not drawn by hand: the editor menu item `Galio's Den > Mobile > Render App Icons` remakes them whenever the den's look changes.

- `unity/Assets/GaliosDen/Art/AppIcon/icon-1024.png`: the master, no transparency, set as the project's default icon.
- `ios/`: 180, 167, 152, 120, 87, 80, 76, 60, 58, 40, 29, 20.
- `android/`: legacy 192 to 36, round 192 to 36, adaptive foreground 432 to 81 and a flat adaptive background.
- `docs/store/`: the App Store 1024 icon, the Play 512 icon and the Play 1024 x 500 feature graphic.

Unity only has per-size icon slots for a platform whose module is installed. The first mobile build fills those slots from these files automatically; until then every platform falls back to the 1024 master.

### Build tooling

- `tools/build-ios.sh` and `tools/build-android.sh`: check that the editor and the module exist, explain what to install if not, run the build and print what to do next.
- `GaliosDen.Editor.MobileBuild` (`BuildIOS`, `BuildAndroid`, `Configure`), also under the `Galio's Den > Mobile` menu.
- `GaliosDen.Editor.IosPostBuild` writes `ITSAppUsesNonExemptEncryption = NO` into the exported `Info.plist`, so uploads are not held for the export-compliance question.
- `build/` is in `.gitignore`.

### Apple privacy manifest

`unity/Assets/Plugins/iOS/PrivacyInfo.xcprivacy` says three things:

- **No tracking** (`NSPrivacyTracking` false, no tracking domains).
- **Two collected data types, for the online leaderboards and the cloud save** (`NSPrivacyCollectedDataTypes`): *Gameplay Content* (the run's score, floor, Blight, board) and *User ID* (the house name shown on the board, and the random game id the board keeps a hash of). The cloud copy of the save is gameplay content too, under a random house key. All are linked to that random id (not to a person), not used for tracking, and collected for *App Functionality* only. See `docs/LEADERBOARDS.md`.
- **Four "required reason" APIs**, which Apple wants explained even when nothing leaves the device:

| API category | Reason | Why the app touches it |
| --- | --- | --- |
| User defaults | CA92.1, read and write the app's own values | Unity keeps its own settings in `NSUserDefaults`, and so does `PlayerPrefs` |
| File timestamp | C617.1, files inside the app's own container | Writing and replacing the save file, and Unity's own file handling |
| System boot time | 35F9.1, measure time between events inside the app | Unity's clock: frame timing and the timing windows of the fights |
| Disk space | E174.1, check there is room to write a file | Unity's engine code can ask how much space is free before it writes; declared so that use is covered |

Unity ships its own manifest for the engine and merges this one with it when it exports the Xcode project. After the first upload, Apple e-mails a warning (ITMS-91053) if any API still lacks a reason; add it to this file if that happens.

### Tests

`unity/Assets/GaliosDen/Tests/Platform` (EditMode, 49 tests; they are part of the 1504 EditMode tests): the file save (round trip, replace, cut-short write, `.bak` fallback, migration), launch options with no URL, safe-area maths and the fitter on a simulated iPhone 15 Pro (1179 x 2556, 59 pt top, 34 pt bottom) and other screens, back-button decisions, silence in the background, haptics gating, the committed player settings, the icon set and the privacy manifest.

## Build commands

From the repository root.

**iOS** (writes `build/ios/Unity-iPhone.xcodeproj`):

```bash
tools/build-ios.sh
```

**Android, signed for Google Play** (writes `build/android/galios-den.aab`):

```bash
export GALIOSDEN_KEYSTORE="$HOME/keys/galios-den-upload.keystore"
export GALIOSDEN_KEY_ALIAS=upload
read -s "GALIOSDEN_KEYSTORE_PASS?Keystore password: " && export GALIOSDEN_KEYSTORE_PASS
read -s "GALIOSDEN_KEY_PASS?Key password: " && export GALIOSDEN_KEY_PASS
tools/build-android.sh
```

`read -s` (zsh) keeps the passwords out of the shell history.

**Android, a quick APK for your own phone** (debug-signed, no keystore needed):

```bash
GALIOSDEN_APK=1 tools/build-android.sh
adb install -r build/android/galios-den.apk
```

| Variable | Meaning | Default |
| --- | --- | --- |
| `GALIOSDEN_KEYSTORE` | Path of the upload keystore, outside the repository | none (debug key) |
| `GALIOSDEN_KEYSTORE_PASS` | Keystore password | none |
| `GALIOSDEN_KEY_ALIAS` | Key alias inside the keystore | none |
| `GALIOSDEN_KEY_PASS` | Key password | none |
| `GALIOSDEN_APK` | `1` builds an APK instead of the AAB | AAB |
| `GALIOSDEN_VERSION` | Store version | 1.0.3 |
| `GALIOSDEN_BUILD_NUMBER` | iOS build number and Android version code | 1 |
| `GALIOSDEN_APPLE_TEAM_ID` | Apple team for automatic signing | chosen in Xcode |
| `UNITY_EDITOR_HOME` | Folder of the editor version, if not Unity Hub's default | `/Applications/Unity/Hub/Editor/<version>` |

The same builds without the scripts:

```bash
UNITY=/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity
$UNITY -batchmode -quit -projectPath unity -buildTarget iOS     -executeMethod GaliosDen.Editor.MobileBuild.BuildIOS     -logFile build/logs/ios.log
$UNITY -batchmode -quit -projectPath unity -buildTarget Android -executeMethod GaliosDen.Editor.MobileBuild.BuildAndroid -logFile build/logs/android.log
```

Close the Unity editor first: two Unity processes cannot share one project. The web build is unchanged: `-executeMethod GaliosDen.Editor.BuildScript.BuildWebGL`.

## Store forms, answered

The facts every answer rests on:

- The game sends two things, both described in `docs/LEADERBOARDS.md`: board entries and the cloud save. When a run sets a best, it sends the house name, the run's score, floor, Blight and whether it escaped, the board and its period, and a random game id made on the device; when a board opens, it asks for that board's top. The cloud save sends the family's backup code under a random house key made on the device. Both go to the game's own server (Cloudflare), which stores the id and the key only as hashes and stores no IP address. Settings > Online turns both off (then nothing is sent or fetched). The Android and iOS builds do not count players; only the browser version does. The project contains no ads, analytics or crash-reporting package, and every Unity service is off. The other use of Unity's request API is the music player, which reads the game's own music files.
- It has no accounts, no chat, no user content and no links out of the app.
- Nothing can be bought with real money. Gold is earned by playing.
- The Shrine and the item packs (gear, now on `main`) are paid for with that in-game gold only. Sigils, the other currency, come only from play and buy cosmetic looks. Their drop rates are shown in the game: on the shrine and on each pack's card.
- The save is a file on the device.

After the first Android build, open the bundle in Play Console (App bundle explorer > Permissions): `android.permission.INTERNET` is there on purpose (`MobileBuild` sets `forceInternetPermission`, because the online leaderboards need the network), and `VIBRATE` is the other permission expected.

Store questionnaires change wording often. The answers below follow from the facts above; read each question as it is worded on the day.

### App Store Connect

| Form | Answer |
| --- | --- |
| Name, subtitle, description, keywords | `docs/store/listing-en.md` and `listing-tr.md` |
| Primary / secondary category | Games: Action / Games: Role Playing |
| Price | Free, all countries you choose |
| Content rights | Does not contain, show or access third-party content |
| App Privacy ("nutrition label") | **Data collected**: *User Content > Gameplay Content* (scores) and *Identifiers > User ID* (the house name and the random game id). For each: used for **App Functionality** only; **linked to the user** (to the random game id, the conservative answer); **not used for tracking**. Same as the privacy manifest. Privacy policy URL: `https://egecan33.github.io/galios-den/privacy.html` |
| Tracking / IDFA | No. The app does not use the advertising identifier |
| Export compliance | No encryption beyond the operating system's own; the build already declares `ITSAppUsesNonExemptEncryption = NO` |
| Sign-in information for review | Not needed: no account |
| In-app purchases | None |
| Made for Kids | No |
| Game Center | Not used |

**Age rating questionnaire.** Expected result: **9+**.

| Question | Answer |
| --- | --- |
| Parental controls, age assurance | None |
| Unrestricted web access | No |
| User-generated content, messaging and chat, social media | No |
| Advertising | No |
| Cartoon or fantasy violence | **Frequent**. Fighting is the whole game: swords, arrows and spells against low-poly monsters, no blood |
| Realistic violence; prolonged graphic or sadistic violence | None |
| Guns or other weapons | None realistic. If the question as worded includes stylised swords and bows, answer Frequent |
| Horror or fear themes | Infrequent or mild: crypts, skeletons, the shades of dead heirs |
| Profanity or crude humour; mature or suggestive themes; sexual content or nudity | None |
| Alcohol, tobacco or drug use or references | None. Potions are health and rage potions |
| Medical or treatment information; health or wellness topics | None |
| Gambling; simulated gambling; contests | None |
| Loot boxes | **No**, see below |

*Loot boxes.* Apple defines them as randomised virtual items offered **for purchase**. The Shrine and the packs cannot be bought with money, directly or through a bought currency, so the answer is No. This is a judgement, and the cautious alternative is to answer Yes, which raises the rating to 13+ and changes nothing else. If the game ever sells gold, the answer becomes Yes and guideline 3.1.1 (odds shown before purchase) applies; the odds are already on screen.

### Google Play Console

| Form (under Policy > App content unless noted) | Answer |
| --- | --- |
| Store listing | `docs/store/listing-en.md` and `listing-tr.md`; graphics in `docs/store/` |
| App or game; free or paid | Game; Free |
| Privacy policy | `https://egecan33.github.io/galios-den/privacy.html` |
| App access | All functionality is available without special access |
| Ads | No, the app does not contain ads |
| Target audience and content | **13 and over** only. The game is not made for children, and choosing a younger group brings the Families policy with it |
| Data safety | Collects: **App activity > Other user-generated content** (the house name, shown on the leaderboards), **App activity > Other actions** (scores on the leaderboards), the saved game itself (**App activity > Other user-generated content**, under a random house key kept as a hash) and **Device or other IDs** (the random game id, kept as a hash). Purpose: **App functionality**. Not shared with third parties (Cloudflare is a service provider). Collection is **optional** (Settings > Online). Encrypted in transit (HTTPS). Deletion: on request through the issue page named in the privacy policy, and day boards delete themselves after about a week |
| Advertising ID | The app does not use an advertising ID |
| News app; health app; financial features; government app | No to each |
| In-app products | None |

**Content rating (IARC) questionnaire.** Category: Game. Expected result: around **PEGI 7 / ESRB Everyone 10+**.

| Question | Answer |
| --- | --- |
| Violence | Yes: fantasy violence against fantasy characters, not realistic, no blood or gore, not rewarded for cruelty |
| Fear or horror | Mild at most |
| Sexuality, nudity | No |
| Bad language | No |
| Controlled substances (drugs, alcohol, tobacco) | No |
| Gambling, including simulated gambling with real or virtual stakes | No |
| Can players buy digital goods with real money, including random items? | No |
| Can users interact or exchange content with each other? | Only through the leaderboards: other players see a house name (letters only, a filter for offensive words) and a score. No chat, no messages. Answer as the questionnaire words "shares user-chosen names" on the day |
| Does the app share the user's location? | No |
| Does the app allow unrestricted internet access? | No |

Google's own rule on random items (odds must be disclosed) is about items bought with real money, so it does not apply; the odds are shown anyway.

## Screenshots

No store-size screenshots are made. `docs/media` and `docs/gallery` hold frames from the web build, 540 pixels wide: they are for the README and are too small for the stores. Take the store ones from the real builds, or from the Unity editor's Game view set to the exact size. Do not add text that promises anything the game does not do. The interface is in English, so one set serves both languages.

| Store | Device | Size in pixels (portrait) | How many |
| --- | --- | --- | --- |
| App Store | iPhone 6.9" | 1320 x 2868 (1290 x 2796 is also accepted) | 1 to 10, required |
| App Store | iPad 13" | 2064 x 2752 (2048 x 2732 is also accepted) | 1 to 10, required because the build runs on iPad |
| Google Play | Phone | 1080 x 1920 or larger, 9:16, each side 320 to 3840 | 2 to 8; at least 4 to be eligible for promotion |
| Google Play | 7" and 10" tablet | 1200 x 1920 and 1600 x 2560 work | Optional, recommended |
| Google Play | Feature graphic | 1024 x 500 | 1, required: `docs/store/play-feature-graphic-1024x500.png` |
| Google Play | Icon | 512 x 512 | 1, required: `docs/store/play-icon-512.png` |

App Store screenshots must be JPEG or PNG with no transparency. Smaller iPhone and iPad sizes are scaled down from these by the store.

If you would rather not make iPad screenshots, change `iOSTargetDevice.iPhoneAndiPad` to `iPhoneOnly` in `MobileBuild.Configure`; the game still runs on an iPad, in a phone-sized window.

A good set of five: a parry about to land (the ring closing), a stagger with the finisher arrows, the "Who goes down?" picker with its card, the family tree, the Hall at dusk with the den's face.

## Risks

### 1. The name

The game's title is now Gabalio's Den. The Gatekeeper is still called Galio in the game, and so are the repository, the web address and the code. Galio is also the name of a champion in League of Legends, owned by Riot Games, and that champion is a winged stone colossus. The Gatekeeper here is an original design and no art, text or sound comes from Riot's game, but the boss's name is the same and the idea (a winged guardian of living stone) is close. Riot could file a trademark complaint with Apple or Google, and both stores usually act on such a complaint by removing the app first and discussing later. A free hobby game is a small target, but the cost if it happens is the store page, its ratings and its link.

The title change already moves the game away from the champion's name. This is not legal advice, and no store or trademark search (TMview, USPTO) was done for the new name. The cheap moment to decide about the boss's name is before the first upload.

What a further rename touches: the product name (`MobileBuild.cs`, `ProjectSetup.cs`), the boss's name in the catalog and texts, the repository and Pages address, the store listings and the privacy page. The bundle identifier matters most, because it can never change after the first upload; `com.egecanaktan.galiosden` is neutral, so it does not need to change.

### 2. The Unity version is too old for the stores

- **Google Play** requires new apps and updates to target Android 16 (API 36) since 31 August 2026, and to support 16 KB memory pages. Unity 2022.3.27f1 predates both. Community reports put 16 KB support at 2022.3.56f1 and later, and Unity's notes put API 36 support in patches from spring 2025.
- **Security.** Unity fixed a vulnerability in its Android, Windows and macOS players in October 2025 (CVE-2025-59489). The fixed public 2022.3 version is 2022.3.62f2. Builds from 2022.3.27f1 carry the flaw.
- **Apple** requires uploads built with Xcode 26 and the iOS 26 SDK since 28 April 2026. Whether the Xcode project exported by 2022.3.27f1 builds cleanly there is untested.

So a newer editor is part of the job, not an option; see step 2. The scripts and settings in this branch do not depend on the exact version.

### 3. The Unity splash screen

On a Personal licence, Unity 2022.3 always shows "Made with Unity" at launch on iOS and Android. Its background is already set to the game's colour so it does not flash. Unity 6 lets Personal users turn it off.

**Unity 6.** The project now opens in Unity 6000.3.30f1, with the splash off (`ProjectSetup` sets it). That editor builds for iOS 15.0 and Android 7.1 (API 25) at the lowest, so those are the minimums now (the table above lists them). Install that version with the iOS and Android modules in step 2; `tools/` reads the version from `ProjectVersion.txt`.

### 4. A run does not survive the app being closed

Backgrounding pauses the run and saves the family, and coming back resumes it. But the run itself lives in memory: if iOS or Android closes the app while it is in the background (low memory, or the player swipes it away), that heir's run is gone and the game opens in the Hall. Gold already banked and everything in the family is safe. Players may read this as lost progress; saving a run in progress would be new work in Core.

### 5. Twelve testers for fourteen days

Described in step 5. It is the longest wait on the Android side and nothing in the project can shorten it.

### 6. Loot-box rules

The Shrine and packs are random rewards. Because nothing is sold, the strict rules (Apple 3.1.1, Google's odds disclosure, Belgium and the Netherlands) do not apply today, and the odds are shown anyway. Selling gold or packs later would change every answer in the forms above and the age rating.

### 7. iPad windows

The app declares that it needs the full screen and is portrait only. Apple has said iPadOS will stop honouring the full-screen declaration in a future release, after which the game can be put in a resizable window. The layout already adapts to any shape, but it has not been looked at in a wide window.

### 8. Languages

The store pages have Turkish text, but the game is in English. The Turkish listing says so. A Turkish store page for an English game is allowed; some players will still be surprised.

## What is not verified

Verified on this machine: the project compiles; the Android and iOS code paths compile when their platform conditions are forced on in the editor; all tests pass; the WebGL build still succeeds; both build scripts stop with the right message when the module is missing, and behave correctly against a stand-in editor.

Not verified, because no iOS or Android module, Xcode or device was available:

| Not verified | What to look for the first time |
| --- | --- |
| That the iOS and Android builds finish at all | Errors from IL2CPP, Gradle or Xcode in `build/logs` |
| The native iOS haptics plugin (`GaliosDenHaptics.mm`) | It has never been compiled by Xcode. A Perfect should give a light tap, a hit a heavy one |
| Android vibration through JNI | Same two moments. Strength varies a lot between phones; the durations and amplitudes are constants at the top of `Haptics.cs` |
| Per-size icon slots | After the first build, check the app icon on the home screen, in Settings and in the app switcher; on Android check the adaptive icon on a round and a square launcher |
| The launch screen | iOS: plain `#1B1426` with no logo and no white flash, then the game (the Unity splash is off in Unity 6). Android 12 and later show the app icon on the system's own launch screen first; its background colour comes from the system theme and has not been looked at |
| Safe area on a real notch | HUD buttons clear of the Dynamic Island and the home indicator; the dark shades reach the edges; nothing important under an Android punch-hole |
| Touch feel and timing | Parry windows were tuned with a mouse and a web browser. Check they feel the same at 60 Hz and 120 Hz |
| Performance and heat | 60 fps on a mid-range Android phone through a boss fight; no stutter when a new enemy appears |
| Audio | Silent switch on iPhone mutes the game; a podcast keeps playing under it; sound stops when the app goes to the background and returns after |
| Backgrounding | Take a call or pull down the notification shade in the middle of a parry: the game should be on the pause screen when you return, with the save intact |
| Android back | Back in a run pauses; back again resumes; back in the Hall with nothing open leaves the app without losing anything |
| The merged privacy manifest | In the exported Xcode project, open the final `PrivacyInfo.xcprivacy` and check it holds the four reasons once each |
| Permissions in the AAB | `INTERNET` (the online leaderboards) and `VIBRATE`; nothing else |
| Build size | Play warns above 200 MB for the base module; the web build is far below that, but check |
| The store questionnaires | Their wording on the day, against the answers above |
