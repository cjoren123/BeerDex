import 'package:flutter/material.dart';
import '../models/beer.dart';

/// Foto van een bier. Heeft het bier een imageUrl, dan die foto; anders een sfeerfoto
/// die past bij de stijl (blond, donker, amber/rood of café).
class BeerPhoto extends StatelessWidget {
  const BeerPhoto({super.key, required this.beer, this.fit = BoxFit.cover});
  final Beer beer;
  final BoxFit fit;

  static String assetFor(Beer beer) {
    final style = beer.style.toLowerCase();
    if (style.contains('donker') ||
        style.contains('quadrupel') ||
        style.contains('dubbel')) {
      return 'assets/photos/donker.png';
    }
    if (style.contains('amber') ||
        style.contains('rood') ||
        style.contains('fruit') ||
        style.contains('kriek')) {
      return 'assets/photos/glazen.png';
    }
    if (style.contains('geuze') || style.contains('lambiek')) {
      return 'assets/photos/cafe.png';
    }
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
