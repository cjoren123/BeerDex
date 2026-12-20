import 'package:flutter/foundation.dart';
import '../models/beer.dart';
import '../models/beer_status.dart';

/// Schermlogica van Mijn BeerDex: filteren op stijl, brouwerij en "alleen gevangen".
/// Praat niet met Firestore; dat blijft bij de repositories (cursus: Architecture and state management).
class CollectionViewModel extends ChangeNotifier {
  String? style;
  String? brewery;
  bool onlyCaught = false;

  void setStyle(String? value) {
    style = value;
    notifyListeners();
  }

  void setBrewery(String? value) {
    brewery = value;
    notifyListeners();
  }

  void setOnlyCaught(bool value) {
    onlyCaught = value;
    notifyListeners();
  }

  void clearFilters() {
    style = null;
    brewery = null;
    onlyCaught = false;
    notifyListeners();
  }

  bool get hasFilters => style != null || brewery != null || onlyCaught;

  List<String> styles(List<Beer> beers) =>
      (beers.map((beer) => beer.style).toSet().toList()..sort());

  List<String> breweries(List<Beer> beers) =>
      (beers.map((beer) => beer.breweryName).toSet().toList()..sort());

  List<Beer> filter(List<Beer> beers, Map<String, BeerStatus> statuses) {
    return beers.where((beer) {
      if (style != null && beer.style != style) return false;
      if (brewery != null && beer.breweryName != brewery) return false;
      if (onlyCaught && statuses[beer.id]?.caught != true) return false;
      return true;
    }).toList();
  }
}
