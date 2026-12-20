import 'package:flutter/material.dart';

/// Vijf sterren. Nog eens op dezelfde ster tikken = score weghalen (zoals in AR).
class RatingStars extends StatelessWidget {
  const RatingStars({super.key, required this.rating, this.onChanged, this.size = 28});
  final int rating;
  final ValueChanged<int>? onChanged;
  final double size;

  @override
  Widget build(BuildContext context) => Row(
    mainAxisSize: MainAxisSize.min,
    children: [
      for (var i = 1; i <= 5; i++)
        onChanged == null
            ? Icon(
                i <= rating ? Icons.star_rounded : Icons.star_outline_rounded,
                color: const Color(0xFFC99A14),
                size: size * 0.7,
              )
            : IconButton(
                tooltip: '$i ster${i == 1 ? '' : 'ren'}',
                onPressed: () => onChanged!(rating == i ? 0 : i),
                icon: Icon(
                  i <= rating ? Icons.star_rounded : Icons.star_outline_rounded,
                  color: const Color(0xFFC99A14),
                  size: size,
                ),
              ),
    ],
  );
}
