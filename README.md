# BeerDex – AR-bierscanner

Scan een bierflesje met je gsm: Vuforia herkent het etiket en rond het flesje verschijnt in AR
een infokaartje (brouwerij, stijl, % alcohol, smaakprofiel, glas). Tik op het hartje of de sterren
om het bier als favoriet te bewaren of een score te geven. Extra: vang het bier zoals in Pokémon GO.

Team: Quinte Belmans (`usernameQuinteBel`) en Joren Cools (`cjoren123`).

## Structuur

```text
MobDev262704/
├── flutter/    Flutter-app (alle pagina's, Firebase Auth + Firestore)
│   ├── lib/models, pages, repositories, services, viewmodels, widgets
│   ├── firestore.rules
│   └── scripts/seed-beers   vult Firestore met de bieren
└── vuforia/    Unity 6.3 + Vuforia 11.4.4 (AR-scène, wordt geëxporteerd naar flutter/android/unityLibrary)
```

Opbouw zoals in de cursus (Architecture and state management + workshop 3):

| Onderdeel | Wat |
|---|---|
| Flutter | Login/registratie (16+), Home, Mijn BeerDex, Bierdetail, Profiel, AR-scanner (`EmbedUnity`) |
| Firestore | `beers`, `breweries`, `users/{uid}`, `users/{uid}/beers/{beerId}`, `users/{uid}/scans/{scanId}` |
| Unity | Image Targets per etiket, AR-kaartje, vangspel, schrijft via de REST-API (`:commit`) |

## Versies (cursus)

Flutter 3.44.0 · Unity 6.3 LTS (6000.3.x) · Vuforia Engine 11.4.4 · `flutter_embed_unity` 2.0.0 ·
Android minSdk 29, compileSdk/targetSdk 36, NDK 28.2.13676358.

## 1. Firebase

1. Maak een Firebase-project, zet **Authentication > E-mail/wachtwoord** aan en maak een **Firestore**-database.
2. Plak `flutter/firestore.rules` in **Firestore > Regels** en publiceer.
3. Vul de bieren in Firestore (Node 22+, serviceaccount zoals bij seed-profiles in de Match Maker-workshop):

   ```powershell
   cd flutter
   npm --prefix scripts/seed-beers install
   $env:GOOGLE_APPLICATION_CREDENTIALS = "C:\Users\jouw-naam\Downloads\service-account.json"
   node scripts/seed-beers/seed.mjs jouw-firebase-project-id
   ```

   Het serviceaccountbestand bevat een private sleutel: nooit in Git zetten.

## 2. Flutter

In deze repo staan alleen de bestanden die we zelf schreven of aanpasten. De rest maak je één keer aan
(bestaande bestanden worden niet overschreven):

```powershell
cd flutter
flutter create --project-name beerdex --org be.thomasmore --platforms android .
flutterfire configure --platforms=android
flutter pub get
```

`flutterfire configure` maakt `lib/firebase_options.dart` en `android/app/google-services.json`.

Al aangepast volgens het hoofdstuk Flutter integration:

- `android/app/build.gradle.kts`: minSdk 29, compileSdk/targetSdk 36, NDK, `implementation(project(":unityLibrary"))`
- `android/settings.gradle.kts`: `include(":unityLibrary")` en `include(":unityLibrary:xrmanifest.androidlib")`
- `android/build.gradle.kts`: flatDir voor `unityLibrary/libs`
- `android/gradle.properties`: `unityStreamingAssets=`
- `AndroidManifest.xml`: camera, internet en Impeller uit
- `MainActivity.kt`: erft van `FakeUnityPlayerActivity`

## 3. Unity / Vuforia

1. Open `vuforia/` met Unity 6.3. Vuforia (git-URL), AR Foundation, Newtonsoft JSON en de
   FlutterEmbed-scripts zitten er al in (`ProjectExportChecker.cs` is al aangepast).
2. Menu **BeerDex > 1. Maak scene**: maakt `Assets/BeerDex/Scenes/BeerDex.unity` met ARCamera, licht en
   het GameObject **FlutterBridge** (`BeerDexBridge`, `BeerDatabase`, `ScanManager`, `CatchGame`, geluiden).
3. Targets (hoofdstuk Single image tracking):
   - Vuforia developer portal > nieuwe database **BeerDex**, type **Device**.
   - Per bier: **Add Target > Image**, foto van het etiket, breedte = echte breedte van het etiket in meter.
     **Naam van het target = id van het bier** (bv. `duvel`, `westmalle_tripel`, zie `scripts/seed-beers/beers.json`).
   - Controleer de rating en *Show Features*. Download de database voor de Unity Editor en importeer het pakket.
   - GameObject > Vuforia Engine > **Image Target** per bier, Type *From Database*.
4. Menu **BeerDex > 2. Koppel bier-targets**: zet `BeerTarget` op elk target en koppelt
   `BeerFound`/`BeerLost` aan On Target Found/Lost.
5. Build Profiles > Android > *Switch Platform*, vink **Export Project** aan.
   De Player Settings staan al goed (IL2CPP, ARM64, API 29, Activity, alleen OpenGLES3).
6. **Flutter Embed > Export project to flutter app (Android)** > kies `flutter/android/unityLibrary`.
7. Zet in `flutter/android/unityLibrary/proguard-unity.txt` de regel `-ignorewarnings` in commentaar.

`flutter/android/unityLibrary/` staat in `.gitignore` (geen buildoutput committen): wie de repo cloont,
exporteert zelf uit Unity.

### Testen in de Unity-editor

Druk op Play. Na 1 seconde laadt `BeerDexBridge` de testdata uit `Resources/beers.json`
(opslaan gebeurt dan alleen in de Console). Toets **1–9** = scan het zoveelste bier, **C** = vangspel,
vegen met de muis = dop gooien.

## 4. Starten

```powershell
cd flutter
flutter run
```

Op een fysiek Android-toestel. Hot reload past manifestwijzigingen niet toe: na een wijziging opnieuw `flutter run`.

## Berichten tussen Flutter en Unity

Flutter stuurt naar het GameObject `FlutterBridge` met `sendToUnity`; Unity antwoordt met JSON via
`SendToFlutter.Send` (`onMessageFromUnity`). Elk bericht bevat een `sessionId`, oude berichten worden genegeerd.

| Flutter → Unity | Betekenis |
|---|---|
| `RequestReady` | elke seconde tot Unity klaar is |
| `LoadBeers` | sessie (projectId, uid), alle bieren en de status van de gebruiker per bier |
| `StartCatch` | knop "Vang dit bier!" |
| `CommitSave` / `CancelSave` | vers ID-token voor één schrijfactie (of annuleren) |
| `ClearSession` | AR-pagina gesloten |

| Unity → Flutter | Betekenis |
|---|---|
| `ready` | scène geladen |
| `tracking` | etiket gevonden (`beerId`) of verloren |
| `save` | Unity wil iets opslaan en vraagt een token (`writeId`, `field`) |
| `saved` | opgeslagen in Firestore: `scan`, `favorite`, `rating` of `caught` |
| `catch` | vangspel gestart, gevangen of ontsnapt |
| `status` / `error` | tekst onder de camera |

## Teamafspraken (GitHub teamwork tips)

- Eerst `git pull`, dan pas werken. Branches zoals `feature/ar-infokaartje` of `fix/android-build`.
- Commits gericht op één wijziging. Commit `vuforia/Packages/manifest.json` en `packages-lock.json` mee als pakketten veranderen.
- Geen `Library`, `Temp`, `Build`, `unityLibrary` of `com.ptc.vuforia.engine-11.4.4.tgz` committen.
