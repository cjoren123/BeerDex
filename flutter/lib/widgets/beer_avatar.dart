import 'package:flutter/material.dart';
import '../models/beer.dart';

/// Rond icoontje in de kleur van het bier. Nog niet gevangen = grijs silhouet.
class BeerAvatar extends StatelessWidget {
  const BeerAvatar({
    super.key,
    required this.beer,
    this.caught = true,
    this.size = 48,
  });
  final Beer beer;
  final bool caught;
  final double size;

  @override
  Widget build(BuildContext context) {
    final color = caught ? beer.beerColor : Colors.grey.shade400;
    return Semantics(
      label: caught ? beer.name : 'Nog niet gevangen bier',
      child: Container(
        width: size,
        height: size,
        decoration: BoxDecoration(
          color: color.withValues(alpha: caught ? 1 : 0.35),
          shape: BoxShape.circle,
        ),
        child: Icon(
          caught ? Icons.sports_bar : Icons.help_outline,
          color: caught ? Colors.white : Colors.grey.shade700,
          size: size * 0.55,
        ),
      ),
    );
  }
}
