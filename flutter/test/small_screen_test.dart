// Controleert dat geen enkele pagina "overflowed" op een kleine gsm met grote letters
// (Galaxy S10: 360 x 674, tekst 1,3 keer groter). Een overflow laat de test falen.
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
import 'package:beerdex/widgets/beer_photo.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';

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
}

/// Zoals Stream.value, maar meerdere keren te beluisteren (een lijst bouwt zijn rijen opnieuw bij scrollen).
Stream<T> repeat<T>(T value) => Stream.multi((c) => c.add(value));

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

  Future<void> check(WidgetTester tester, Widget page, {int tab = -1}) async {
    tester.view.physicalSize = const Size(1080, 2022);
    tester.view.devicePixelRatio = 3;
    tester.platformDispatcher.textScaleFactorTestValue = 1.3;
    addTearDown(tester.view.reset);
    addTearDown(tester.platformDispatcher.clearAllTestValues);
    await tester.pumpWidget(
      MaterialApp(
        theme: beerDexTheme(),
        home: tab < 0
            ? page
            : Scaffold(
                body: page,
                bottomNavigationBar: BeerNavigation(selectedIndex: tab, onSelected: (_) {}),
              ),
      ),
    );
    await tester.pumpAndSettle();
    // Naar beneden scrollen, zodat ook de rest van de pagina getekend wordt
    final list = find.byType(Scrollable);
    for (var i = 0; i < 4 && list.evaluate().isNotEmpty; i++) {
      await tester.drag(list.last, const Offset(0, -500), warnIfMissed: false);
      await tester.pumpAndSettle();
    }
  }

  test('elk bier heeft een bestaande foto', () {
    for (final beer in beers) {
      expect(File(BeerPhoto.assetFor(beer)).existsSync(), isTrue, reason: beer.id);
    }
  });

  testWidgets('login', (tester) => check(tester, const LoginPage()));

  testWidgets('registreren', (tester) async {
    await check(tester, const LoginPage());
    await tester.tap(find.text('Nog geen account? Registreer'));
    await tester.pumpAndSettle();
  });

  testWidgets('home', (tester) => check(
    tester,
    HomePage(
      beers: repeat(beers),
      statuses: repeat(statuses),
      scans: repeat(scans),
      user: repeat(user),
    ),
    tab: 0,
  ));

  testWidgets('album', (tester) => check(
    tester,
    CollectionPage(beers: repeat(beers), statuses: repeat(statuses)),
    tab: 1,
  ));

  testWidgets('bierdetail', (tester) {
    final duvel = beers.firstWhere((b) => b.id == 'duvel');
    return check(
      tester,
      BeerDetailPage(
        beer: duvel,
        number: '#005',
        statuses: repeat(statuses),
        brewery: repeat(breweries[duvel.breweryId]),
      ),
    );
  });

  testWidgets('profiel', (tester) => check(
    tester,
    ProfilePage(
      user: repeat(user),
      beers: repeat(beers),
      statuses: repeat(statuses),
      scanCount: repeat(12),
    ),
    tab: 2,
  ));
}
