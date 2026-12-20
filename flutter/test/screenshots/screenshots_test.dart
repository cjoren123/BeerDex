// Maakt screenshots (PNG) van de echte pagina's met de bieren uit scripts/seed-beers/beers.json,
// zonder Firebase. Alleen als BEERDEX_SCREENSHOTS gezet is:
//   set BEERDEX_SCREENSHOTS=1 && flutter test --update-goldens test/screenshots
// De PNG's komen in test/screenshots/goldens/.
import 'dart:convert';
import 'dart:io';

import 'package:beerdex/main.dart';
import 'package:beerdex/models/app_user.dart';
import 'package:beerdex/models/beer.dart';
import 'package:beerdex/models/beer_status.dart';
import 'package:beerdex/models/brewery.dart';
import 'package:beerdex/models/scan.dart';
import 'package:beerdex/pages/beer_detail.dart';
import 'package:beerdex/pages/collection.dart';
import 'package:beerdex/pages/home.dart';
import 'package:beerdex/pages/login.dart';
import 'package:beerdex/pages/profile.dart';
import 'package:beerdex/widgets/beer_navigation.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';

final bool enabled = Platform.environment.containsKey('BEERDEX_SCREENSHOTS');

Future<void> loadFont(String family, List<String> paths) async {
  final loader = FontLoader(family);
  var added = false;
  for (final path in paths) {
    final file = File(path);
    if (!file.existsSync()) continue;
    final bytes = file.readAsBytesSync();
    loader.addFont(Future.value(ByteData.sublistView(bytes)));
    added = true;
  }
  if (added) await loader.load();
}

Future<void> loadFonts() async {
  // De app-lettertypes (stijl B) komen uit assets/fonts.
  await loadFont('Archivo', ['assets/fonts/Archivo.ttf']);
  await loadFont('ArchivoBlack', ['assets/fonts/ArchivoBlack-Regular.ttf']);
  await loadFont('BebasNeue', ['assets/fonts/BebasNeue-Regular.ttf']);
  // Reserve voor tekst zonder eigen lettertype (bv. de datumkiezer).
  const fonts = r'C:\Windows\Fonts';
  await loadFont('Roboto', ['$fonts\\segoeui.ttf', '$fonts\\segoeuib.ttf']);
  final flutterRoot = Platform.environment['FLUTTER_ROOT'] ?? r'C:\src\flutter';
  await loadFont('MaterialIcons', [
    '$flutterRoot/bin/cache/artifacts/material_fonts/MaterialIcons-Regular.otf',
  ]);
}

/// Foto's laden in tests asynchroon; eerst in de cache steken, anders blijven ze leeg.
Future<void> precachePhotos(WidgetTester tester) async {
  final context = tester.element(find.byType(Scaffold).first);
  await tester.runAsync(() async {
    for (final name in ['cafe', 'blond', 'donker', 'glazen']) {
      final file = File('assets/photos/$name.png');
      if (file.existsSync()) {
        await precacheImage(AssetImage('assets/photos/$name.png'), context);
      }
    }
  });
  await tester.pumpAndSettle();
}

void main() {
  late List<Beer> beers;
  late Map<String, Brewery> breweries;
  late Map<String, BeerStatus> statuses;
  late List<Scan> scans;
  final user = AppUser(
    id: 'demo',
    username: 'Quinte',
    email: 'quinte@example.com',
    birthDate: DateTime(2004, 3, 14),
  );

  setUpAll(() async {
    if (!enabled) return;
    debugDisableShadows = false; // echte schaduwen i.p.v. zwarte testranden
    await loadFonts();
    final data = jsonDecode(
      File('scripts/seed-beers/beers.json').readAsStringSync(),
    ) as Map<String, dynamic>;
    beers = [
      for (final b in data['beers'] as List)
        Beer.fromMap(b['id'] as String, Map<String, dynamic>.from(b as Map)),
    ]..sort((a, b) => a.name.compareTo(b.name));
    breweries = {
      for (final b in data['breweries'] as List)
        b['id'] as String:
            Brewery.fromMap(b['id'] as String, Map<String, dynamic>.from(b as Map)),
    };
    statuses = {
      'duvel': BeerStatus(beerId: 'duvel', caught: true, favorite: true, rating: 4, caughtAt: DateTime(2026, 12, 18)),
      'westmalle_tripel': BeerStatus(beerId: 'westmalle_tripel', caught: true, rating: 5, caughtAt: DateTime(2026, 12, 19)),
      'orval': BeerStatus(beerId: 'orval', caught: true, favorite: true, rating: 4, caughtAt: DateTime(2026, 12, 19)),
      'kwak': BeerStatus(beerId: 'kwak', caught: true, rating: 3, caughtAt: DateTime(2026, 12, 15)),
      'la_chouffe': BeerStatus(beerId: 'la_chouffe', caught: true, caughtAt: DateTime(2026, 12, 12)),
      'tripel_karmeliet': BeerStatus(beerId: 'tripel_karmeliet', caught: true, favorite: true, caughtAt: DateTime(2026, 12, 10)),
      'hoegaarden': BeerStatus(beerId: 'hoegaarden', caught: true, caughtAt: DateTime(2026, 12, 8)),
    };
    scans = [
      Scan(id: 's1', beerId: 'westmalle_tripel', scannedAt: DateTime(2026, 12, 20, 17, 8)),
      Scan(id: 's2', beerId: 'orval', scannedAt: DateTime(2026, 12, 19, 21, 42)),
      Scan(id: 's3', beerId: 'duvel', scannedAt: DateTime(2026, 12, 18, 20, 15)),
      Scan(id: 's4', beerId: 'kwak', scannedAt: DateTime(2026, 12, 15, 19, 3)),
    ];
  });

  Future<void> shoot(WidgetTester tester, Widget page, String name,
      {int tab = -1}) async {
    debugDisableShadows = false;
    tester.view.physicalSize = const Size(1170, 2532);
    tester.view.devicePixelRatio = 3;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(
      MaterialApp(
        debugShowCheckedModeBanner: false,
        theme: beerDexTheme(),
        home: tab < 0
            ? page
            : Scaffold(
                body: page,
                bottomNavigationBar: BeerNavigation(
                  selectedIndex: tab,
                  onSelected: (_) {},
                ),
              ),
      ),
    );
    await tester.pumpAndSettle();
    await precachePhotos(tester);
    await expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('goldens/$name.png'),
    );
    debugDisableShadows = true;
  }

  testWidgets('login', (tester) async {
    await shoot(tester, const LoginPage(), '1_login');
  }, skip: !enabled);

  testWidgets('registreren', (tester) async {
    debugDisableShadows = false;
    tester.view.physicalSize = const Size(1170, 2532);
    tester.view.devicePixelRatio = 3;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(MaterialApp(
      debugShowCheckedModeBanner: false,
      theme: beerDexTheme(),
      home: const LoginPage(),
    ));
    await tester.tap(find.text('Nog geen account? Registreer'));
    await tester.pumpAndSettle();
    await precachePhotos(tester);
    await expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('goldens/2_registreren.png'),
    );
    debugDisableShadows = true;
  }, skip: !enabled);

  testWidgets('home', (tester) async {
    await shoot(
      tester,
      HomePage(
        beers: Stream.value(beers),
        statuses: Stream.value(statuses),
        scans: Stream.value(scans),
        user: Stream.value(user),
      ),
      '3_home',
      tab: 0,
    );
  }, skip: !enabled);

  testWidgets('mijn beerdex', (tester) async {
    await shoot(
      tester,
      CollectionPage(
        beers: Stream.value(beers),
        statuses: Stream.value(statuses),
      ),
      '4_album',
      tab: 1,
    );
  }, skip: !enabled);

  testWidgets('bierdetail', (tester) async {
    final duvel = beers.firstWhere((b) => b.id == 'duvel');
    await shoot(
      tester,
      BeerDetailPage(
        beer: duvel,
        number: '#${(beers.indexOf(duvel) + 1).toString().padLeft(3, '0')}',

        statuses: Stream.value(statuses),
        brewery: Stream.value(breweries[duvel.breweryId]),
      ),
      '5_bierdetail',
    );
  }, skip: !enabled);

  testWidgets('profiel', (tester) async {
    await shoot(
      tester,
      ProfilePage(
        user: Stream.value(user),
        beers: Stream.value(beers),
        statuses: Stream.value(statuses),
        scanCount: Stream.value(12),
      ),
      '6_profiel',
      tab: 2,
    );
  }, skip: !enabled);
}
