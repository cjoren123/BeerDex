import 'package:cloud_firestore/cloud_firestore.dart';
import '../models/beer.dart';
import '../models/brewery.dart';

/// De vaste bierlijst (beers) en brouwerijen (breweries). Alleen lezen.
class BeerRepository {
  final beers = FirebaseFirestore.instance.collection('beers');
  final breweries = FirebaseFirestore.instance.collection('breweries');

  Stream<List<Beer>> watchBeers() {
    return beers.orderBy('name').snapshots().map(
      (snapshot) => snapshot.docs
          .map((doc) => Beer.fromMap(doc.id, doc.data()))
          .toList(),
    );
  }

  Stream<Brewery?> watchBrewery(String breweryId) {
    if (breweryId.isEmpty) return Stream.value(null);
    return breweries.doc(breweryId).snapshots().map((doc) {
      final data = doc.data();
      if (!doc.exists || data == null) return null;
      return Brewery.fromMap(doc.id, data);
    });
  }
}
