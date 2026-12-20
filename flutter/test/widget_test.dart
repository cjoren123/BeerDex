import 'package:beerdex/models/app_user.dart';
import 'package:beerdex/models/beer.dart';
import 'package:beerdex/models/beer_status.dart';
import 'package:beerdex/viewmodels/collection_viewmodel.dart';
import 'package:flutter_test/flutter_test.dart';

Beer testBeer(String id, String style, String brewery) => Beer.fromMap(id, {
  'name': id,
  'style': style,
  'breweryName': brewery,
  'abv': 6.0,
});

void main() {
  test('leeftijdscheck 16+', () {
    final today = DateTime(2026, 12, 20);
    expect(AppUser.ageOn(DateTime(2010, 12, 20), today), 16);
    expect(AppUser.ageOn(DateTime(2010, 12, 21), today), 15);
  });

  test('kleur van het bier', () {
    final beer = Beer.fromMap('duvel', {'color': '#E8B93A'});
    expect(beer.beerColor.toARGB32(), 0xFFE8B93A);
  });

  test('filters in Mijn BeerDex', () {
    final beers = [
      testBeer('duvel', 'Sterk blond', 'Duvel Moortgat'),
      testBeer('orval', 'Trappist', 'Orval'),
    ];
    final statuses = {'orval': const BeerStatus(beerId: 'orval', caught: true)};
    final viewModel = CollectionViewModel();

    expect(viewModel.filter(beers, statuses).length, 2);
    viewModel.setOnlyCaught(true);
    expect(viewModel.filter(beers, statuses).single.id, 'orval');
    viewModel.clearFilters();
    viewModel.setStyle('Sterk blond');
    expect(viewModel.filter(beers, statuses).single.id, 'duvel');
  });
}
