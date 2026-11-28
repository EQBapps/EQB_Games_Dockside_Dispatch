# Parked ad networks: add back once their accounts are approved

These LevelPlay adapters were taken out of the build in Dockside Dispatch 0.7.8 and Knot Loose 0.3.4 (28 November 2026).
Their ad accounts weren't set up yet, so they could never serve an ad.

| File | Network | Android SDK it brings in |
|---|---|---|
| `ISMintegralAdapterDependencies.xml` | Mintegral | mintegral-adapter 5.25.0, `mbridge_android_sdk` 17.2.21 (its own Maven repository) |
| `ISVungleAdapterDependencies.xml` | Liftoff (Vungle) | vungle-adapter 5.18.0, `vungle-ads` 7.8.0 |
| `ISFacebookAdapterDependencies.xml` | Meta Audience Network | facebook-adapter 5.8.0 |

Why they were removed:
- **Play's warnings:**
  - Liftoff's SDK is the only code in the app that calls the status-bar and navigation-bar colour APIs, which Android 15 deprecates.
  - Mintegral's own R8 rules kept about 3,500 classes, of the app's ~19,000, from being optimised. That is a large part of Play's "low R8 optimisation" score.
- **No updates available:** all three were already at their latest versions, so updating couldn't help.

The same three files are parked in both games (`dockside-dispatch/LevelPlayParked/` and `knot-loose/LevelPlayParked/`).

## Adding a network back

1. **Accounts:** in the LevelPlay dashboard, set up the network for the app (its account, app ID and ad units), and check it shows as active.
2. **Adapter file:** move its XML file from this folder back to `<Project>/Assets/LevelPlay/Editor/`. Unity creates the `.meta` file. For a newer adapter, use LevelPlay's Network Manager instead.
3. **Dependencies:** in Unity, run **Assets > External Dependency Manager > Android Resolver > Resolve**.
   - This adds the adapter to `Assets/Plugins/Android/mainTemplate.gradle` and `ProjectSettings/AndroidResolverDependencies.xml`.
   - For Mintegral, it also adds Mintegral's Maven repository to `settingsTemplate.gradle`.
4. **app-ads.txt:** add the network's DIRECT line to `dockside-dispatch/store/app-ads.txt`, then upload it to https://eqbsolutions.com/app-ads.txt.
5. **Privacy policies:** check the network is still listed in both games' policies. All three were still listed when they were parked.
6. **Build and test:**
   - Build a test APK and open the LevelPlay Test Suite; the network should load and show test ads.
   - Then build the store bundle.
   - No R8 rules are needed: each SDK ships its own.
7. **Play Console:** expect its warnings to come back for that network's SDK until the network fixes them:
   - the deprecated edge-to-edge APIs (Liftoff);
   - the R8 optimisation rate (Mintegral).
