# BeerDex – AR-bierscanner (Unity + Vuforia)

Scan een bierflesje met je gsm: boven het flesje verschijnt in AR een infokaartje met brouwerij, stijl,
alcoholpercentage, smaakprofiel, glas en serveertemperatuur. Tik op het hartje of de sterren om het bier
als favoriet te bewaren of een score te geven. Extra: vang het bier! Er huppelt een 3D-flesje naast het
echte flesje, en met een veegbeweging gooi je er een bierdop naar. Raak = het bier zit in je BeerDex.

## Werkwijze zoals in de les
| Les | Gebruikt in BeerDex |
|---|---|
| Vuforia-pakket via git-URL (`mcloots/vuforia_package_11.4.4`) + License Key | zelfde pakket en sleutel (`Packages/manifest.json`, `Resources/VuforiaConfiguration`) |
| Workshop 3: **Cylinder Target** (Sea World) | elk bierflesje is een Cylinder Target uit de Vuforia Target Manager |
| Workshop 1: `DinoFound()` / `DinoLost()` aan *On Target Found/Lost* | `BeerTarget.BeerFound()` / `BeerLost()` op de DefaultObserverEventHandler |
| Workshop 2: Dictionary met targets (`TargetLocation`), Canvas + Text | `BeerDatabase` (Dictionary), alle schermen met UnityEngine.UI |
| Workshop 3: `FishBobbing` (sinus), `LookAtCamera` | infokaartje zweeft (`Bobbing`) en draait naar de camera (`LookAtCamera`) |
| Workshop 3: raycasting met `Pointer.current` (ToggleLight, MoveTurtle) | tikken op hartje/sterren in AR, vegen om de dop te gooien |
| Workshop 1: `Vector3.Distance` (CheckDistanceDinos) | raakt de dop het flesje? |
| Workshop 3: Particle System, Audio Source | confetti bij vangen, geluidseffecten |
| Deploy: API 29, IL2CPP, ARM64 | zelfde Player Settings |

**Wat anders is dan in het projectvoorstel (en waarom):**
- *Database*: geen Firebase/Supabase maar JSON-bestanden (`JsonUtility`). De bierlijst staat in
  `Resources/beers.json`, de gebruikersdata (account, verzameling, scans, favorieten, scores, notities) in
  `Application.persistentDataPath` op de gsm. Een online database zat niet in de lessen en is niet nodig
  om alles te laten werken.
- *Vangspel*: geen plane detection, het 3D-flesje huppelt naast het getrackte flesje (Cylinder Target).
  Zo blijft alles bij Vuforia zoals in de les.
- *Login*: lokaal op de gsm. Wachtwoorden worden niet zelf bewaard, alleen een SHA-256-hash.

## Scripts (`Assets/BeerDex/Scripts`)
| Script | Wat doet het |
|---|---|
| `BeerDatabase` | Leest `beers.json` (24 Belgische bieren + 19 brouwerijen) in een Dictionary. Bier van de dag. |
| `UserDataManager` | Registreren (16+-check op geboortedatum), inloggen, automatisch inloggen (PlayerPrefs), verzameling, scangeschiedenis, favorieten, scores, notities. |
| `BeerTarget` | Op elke Cylinder Target. `BeerFound`/`BeerLost`, kent de grootte van het flesje (SideLength, diameter). |
| `ScanManager` | Bij herkenning: kaartje tonen, scan opslaan, tikken op het kaartje (raycast). |
| `ARInfoCard` | World space Canvas boven het flesje: naam, brouwerij, stijl, %, smaakbalkjes, glas, hartje + 5 sterren (BoxColliders). |
| `CatchGame` | Vangspel: flesje huppelt (sin/cos), vegen = dop gooien (parabool), raak via `Vector3.Distance`, confetti, 3 doppen. |
| `BottleBuilder` | 3D-flesje en bierdop uit Unity-primitieven. |
| `AppUI` + `UIKit` | Alle schermen: Login/registratie, Home, AR-scanner, Bierdetail, Mijn BeerDex (raster met silhouetten + filters), Profiel. |
| `Bobbing`, `LookAtCamera` | Aangepaste versies van de scripts uit Sea World. |
| `SoundEffects` | Geluiden via een Audio Source (`Assets/BeerDex/Sounds`, zelf gegenereerd). |
| `Editor/BeerDexSetup` | Menu **BeerDex > 1. Maak scene** en **2. Koppel bier-targets**. Zit niet in de app. |

## Targets toevoegen (Vuforia Target Manager)
1. Ga naar developer.vuforia.com > Target Manager > *Generate Database* (type **Device**), naam bv. `BeerDex`.
2. *Add Target* > **Cylinder**. **Naam = id van het bier** uit `beers.json` (bv. `duvel`, `westmalle_tripel`).
   Vul de onderste en bovenste diameter en de hoogte van het etiket in (cm), en upload een foto van het
   etiket (zo plat mogelijk, recht van voren).
3. *Download Database* > Unity Editor > dubbelklik het `.unitypackage` om het te importeren.
4. In Unity: GameObject > Vuforia Engine > **Cylinder Target**, kies database en target (één per bier).
5. Menu **BeerDex > 2. Koppel bier-targets**: zet `BeerTarget` op elk target en koppelt
   BeerFound/BeerLost aan On Target Found/Lost.

Lukt een cylinder target niet goed? Een **Image Target** (workshop 1) van de voorkant van het etiket werkt ook:
BeerTarget en het koppelmenu ondersteunen beide.

## Testen in de editor
In de scanner staat (alleen in de editor) een paarse knop **Editor-test: scan ...** die een flesje nabootst,
zodat je het kaartje, de detailpagina en het vangspel (vegen met de muis) zonder gsm kan testen.

## Spiekbriefje voor de uitlegvideo
1. Concept: scan een flesje, info in AR, vang het bier (Pokémon GO-stijl).
2. Login/registratie met leeftijdscheck 16+, Home met bier van de dag en recent gescand.
3. AR: Cylinder Target per etiket, kaartje zweeft (sinus) en draait naar je toe, tikken via raycast.
4. Data: JSON met 24 bieren, gebruikersdata per account op de gsm; wat je in AR doet, zie je in Profiel en BeerDex.
5. Vangspel: sinus/cosinus-beweging, parabool van de dop, afstand = raak, confetti en geluid.
6. Mijn BeerDex: silhouetten van nog niet gevangen bieren, filters op stijl en brouwerij.
