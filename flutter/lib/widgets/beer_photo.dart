import 'package:flutter/material.dart';
import '../models/beer.dart';

/// Foto van een bier: de imageUrl uit Firestore, anders onze eigen foto van het flesje,
/// anders een glas dat past bij de stijl (wit, blond, goud, amber, rood, donker, geuze).
class BeerPhoto extends StatelessWidget {
  const BeerPhoto({super.key, required this.beer, this.fit = BoxFit.cover});
  final Beer beer;
  final BoxFit fit;

  /// Bieren met een eigen foto van het flesje: assets/photos/bieren/{id}.jpg
  static const _ownPhoto = {
    'cara_pils',
    'goudblond_ei',
    'ijwit',
    'stella_artois',
    'zatte',
  };

  static String assetFor(Beer beer) {
    if (_ownPhoto.contains(beer.id)) return 'assets/photos/bieren/${beer.id}.jpg';
    final style = beer.style.toLowerCase();
    bool has(List<String> words) => words.any(style.contains);
    if (has(['quadrupel', 'donker'])) return 'assets/photos/glazen/donker.jpg';
    if (has(['dubbel'])) return 'assets/photos/donker.png';
    if (has(['amber'])) return 'assets/photos/glazen/amber.jpg';
    if (has(['rood', 'fruit', 'kriek'])) return 'assets/photos/glazen/rood.jpg';
    if (has(['geuze', 'lambiek'])) return 'assets/photos/glazen/troebel.jpg';
    if (has(['wit'])) return 'assets/photos/glazen/wit.jpg';
    if (has(['tripel', 'sterk'])) return 'assets/photos/glazen/goud.jpg';
    return 'assets/photos/blond.png';
  }

  @override
  Widget build(BuildContext context) {
    final fallback = Image.asset(
      assetFor(beer),
      fit: fit,
      errorBuilder: (_, _, _) => ColoredBox(color: beer.beerColor),
    );
    if (beer.imageUrl.isEmpty) return fallback;
    return Image.network(
      beer.imageUrl,
      fit: fit,
      errorBuilder: (_, _, _) => fallback,
    );
  }
}
