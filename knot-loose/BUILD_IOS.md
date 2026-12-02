# Knot Loose on iPhone and iPad: build steps on the Mac

From this repository to Knot Loose running from Xcode, then on TestFlight. It follows Dockside's guide
([`../dockside-dispatch/BUILD_IOS.md`](../dockside-dispatch/BUILD_IOS.md)). The Apple account steps (developer
enrolment, agreements, EU trader status) and the Mac setup are the same for both games; that guide's Parts 1 and 2 cover them.

## Checked on Windows (2 December 2026)

- **iOS scripts compile:** the player scripts compile for iOS with no errors.
- **The Xcode project generates:** Unity wrote a complete project for 1.0.0 (8) with **0 errors**. The 2 warnings
  were expected:
  - `pod install` can't run on Windows, so it runs on the Mac (Part 2).
  - The other was LevelPlay's routine "finished" log line.
- **The generated project:**
  - Bundle ID `com.eqbbusiness.knotloose`, iOS 15.0 or later, iPhone and iPad, automatic signing (team not set yet).
  - Info.plist:
    - The tracking question text.
    - `ITSAppUsesNonExemptEncryption = NO`.
    - Orientations: iPhone portrait only, iPad all four.
    - 127 SKAdNetwork IDs.
  - The Game Center entitlement.
  - `KnotLooseNative.mm` (the tracking prompt, Reduce Motion, iPad check), with `AppTrackingTransparency.framework` linked.
  - Privacy manifests from Unity and GameAnalytics.
  - The 1024 px store icon has no transparency, as Apple requires.
- **The Podfile** has only ironSource 9.8.0, Unity Ads and InMobi. There is no AdMob pod on iOS: AdMob would crash at
  launch without an iOS AdMob app ID, and there isn't one yet.

Xcode itself only runs on the Mac, so linking, signing and running on a device are checked in Parts 2 to 4.

## What works on iOS today, and what doesn't yet

| Area | State on iOS |
|---|---|
| **Gameplay, levels, knots, Tie-it, music** | Same as Android. |
| **iPhone** | Portrait only, clear of the notch, Dynamic Island and home indicator. |
| **iPad** | Turns either way. Held sideways it uses the landscape layout from Android tablets. Its window can be resized (Split View, Stage Manager, iPadOS 26 windows). |
| **Purchases** | Unity IAP with the App Store. The shop has **Restore purchases**, which Apple requires. Needs the five products in App Store Connect (Part 1). |
| **Achievements** | Game Center, the same 11 as on Play: IDs `knotloose.<name>` (Part 1). Settings › Achievements opens them. |
| **Reminders** | Opt-in local notifications after an early win, the same as Android. |
| **Reduce Motion** | Read from iOS: tutorial demos hold still. |
| **Privacy** | Our own personalised-ads card in the EU, EEA, UK and Switzerland (Google's consent form is Android only), then Apple's tracking question. |
| **Ads** | **Off on iOS for now.** The iOS LevelPlay app key and ad units are empty in `ProjectSetup.cs`. Once the iOS app exists in LevelPlay, fill in `LevelPlayIosAppKey`, `IosRewardedAdUnitId` and `IosInterstitialAdUnitId`, then run **KnotLoose › Apply Ad Keys**. |
| **Analytics** | **Off on iOS for now.** `GameAnalyticsIosGameKey` and `GameAnalyticsIosSecretKey` are empty. Fill them in, then run **KnotLoose › Configure GameAnalytics**. |
| **Vibration** | Android only. The Vibration switch is hidden on iPhone. |
| **Version** | The iOS build number follows the Android version code: 1.0.0 (8). |

The game runs and can be tested with ads and analytics off. They need their keys before the App Store release.

## Part 1. App Store Connect (once)

1. **App ID:** register the explicit ID `com.eqbbusiness.knotloose` at developer.apple.com › Identifiers, with
   **Game Center** and **In-App Purchase** ticked.
2. **New app:**

   | Field | Value |
   |---|---|
   | Name | Knot Loose |
   | Primary language | English (U.S.) |
   | Bundle ID | `com.eqbbusiness.knotloose` |
   | SKU | `knot-loose-ios` |

3. **In-app purchases.** Use the same IDs as Play, and pick the price tiers nearest the Play prices:

   | Product ID | Type | Name | US price |
   |---|---|---|---|
   | `premium_unlock` | Non-Consumable | No ads | $3.99 |
   | `starter_bundle` | Non-Consumable | Starter bundle | $1.99 |
   | `coins_small` | Consumable | Pouch of coins | $0.99 |
   | `coins_medium` | Consumable | Bag of coins | $4.99 |
   | `coins_large` | Consumable | Chest of coins | $9.99 |

   The descriptions can be copied from Play Console. Each product needs a review screenshot of the shop, taken on the
   iPhone in Part 4.
4. **Game Center achievements:** create these 11. The IDs must match exactly; the images are in
   `branding/knot-loose/achievements/`:
   - `knotloose.first_pull`
   - `knotloose.seto_harbour`
   - `knotloose.lantern_bay`
   - `knotloose.kujira_point`
   - `knotloose.hoshi_reef`
   - `knotloose.long_haul`
   - `knotloose.first_knot`
   - `knotloose.knot_keeper`
   - `knotloose.master_rigger`
   - `knotloose.clean_sweep`
   - `knotloose.daily_tie`
5. **Sandbox tester** (Users and Access › Sandbox): a test Apple Account, for free test purchases.
6. **Pricing and Availability:**
   - Price: Free.
   - Untick Mac (Apple silicon) and Apple Vision Pro. They would run the iPad version, and it hasn't been tested there.

Purchases only work once the **Paid Applications** agreement is Active (Dockside's guide, Part 1).

## Part 2. Pull and build the Xcode project

1. **Get the latest code.** If the repository is already on the Mac, run this in it:
   ```
   git pull
   git lfs pull
   ```
   Otherwise clone it, as in Dockside's guide, Part 2. Git LFS must be installed, or the art, music and fonts are
   placeholder files.
2. **Open the project** `knot-loose/KnotLoose` in Unity Hub with **Unity 6000.3.28f1** and iOS Build Support.
   The first import takes 10 to 20 minutes.
3. **Build:** run **KnotLoose › Build iOS (Xcode project)**.
   - The first time, it switches the project to iOS (5 to 15 minutes) and asks you to run it again.
   - It then writes `Builds/iOS/KnotLoose-1.0.0-8/`.
4. **Pods:** if `Unity-iPhone.xcworkspace` isn't in that folder, run this in the folder:
   ```
   pod install --repo-update
   ```
5. **Open `Unity-iPhone.xcworkspace`**, never the `.xcodeproj`, or the ad SDKs won't link.
6. **Unity-iPhone target › Signing & Capabilities:**
   - Team: EQB Business Solutions Private Limited, with automatic signing on.
   - **Game Center** should be listed. Add **In-App Purchase** with **+ Capability** if it's missing.
   - To skip choosing the team in every new build, put the 10-character Team ID in `AppleTeamId` in
     `Assets/_Game/Scripts/Editor/ProjectSetup.cs`.
7. **General:** check iPhone and iPad, iOS 15.0, and Version 1.0.0, Build 8.
8. **Product › Build (⌘B).** It should finish with no errors.

## Part 3. Every screen size in the Simulator

Run **KnotLoose › Build iOS Simulator (Xcode project)**. It writes `Builds/iOS/KnotLoose-1.0.0-8-simulator/`, which is
for testing only.

Open its workspace and run the game on each of these:
- iPhone SE (3rd generation)
- iPhone 17
- iPhone 17 Pro Max
- iPad mini
- iPad Air 11"
- iPad Pro 13"

On each one, check:
- **Harbour home screen:** the boat and port art are in frame, and the Play, Daily, Knot Log, Shop and Settings buttons fit.
- **A level, through to the win card:** the ropes are not cut off, and the booster bar is clear of the home indicator.
- **A knot lesson and Tie-it:** the over and under buttons are reachable.
- **On iPads:** rotate mid-level. The layout redraws. Also resize a window on one iPad.

## Part 4. A real iPhone (and iPad)

Choose the device in the **device** workspace from Part 2 and press Run. Check:

- **First launch:**
  - In Europe: the personalised-ads card first.
  - Then Apple's tracking question, with our text.
- **Game Center:** the sign-in banner. Settings › Achievements opens the list. Clearing level 1 earns *First Pull*.
- **Purchases:**
  - First sign in to the sandbox account: Settings › Developer › Sandbox Apple Account.
  - The shop shows App Store prices. Buy a coin pack, and the coins arrive.
  - Buy No ads.
  - Delete the app, reinstall it, then tap **Restore purchases**. No ads and the starter bundle come back. Coin packs don't, as on Android.
- **Reminders:** accept the reminders card after an early win, and iOS asks for permission.
- **Music:** it plays. The silent switch mutes it, as iOS players expect.
- **Reduce Motion:** turn it on, and the tutorial demos hold still.

## Part 5. TestFlight

1. Destination **Any iOS Device (arm64)**, then **Product › Archive**.
2. Distribute App › App Store Connect.
3. Once processed, add the build to an internal TestFlight group.

The App Store listing isn't made yet for Knot Loose. Before submitting for review, it needs:
- the text, keywords, App Privacy answers and age rating;
- iPhone 6.9" and iPad 13" screenshots.

Dockside's `store/app-store/` is the model for all of these.

## Each new version

1. Raise `BuildNumber` in `ProjectSetup.cs` and the version, as for Play. The iOS build number follows them.
2. On the Mac:
   - `git pull` and `git lfs pull`;
   - Part 2 (build);
   - Part 4 (a quick check);
   - Part 5 (upload).

Dockside's guide, "If something goes wrong", covers the common Xcode, CocoaPods and signing errors.
