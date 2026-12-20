import 'package:flutter/material.dart';
import 'album_style.dart';

/// Zwarte onderbalk met gele actieve knop (stijl B).
class BeerNavigation extends StatelessWidget {
  const BeerNavigation({
    super.key,
    required this.selectedIndex,
    required this.onSelected,
  });
  final int selectedIndex;
  final ValueChanged<int> onSelected;

  static const labels = ['Home', 'Album', 'Profiel'];

  @override
  Widget build(BuildContext context) => Container(
    color: AlbumColors.ink,
    padding: EdgeInsets.fromLTRB(16, 12, 16, 12 + MediaQuery.paddingOf(context).bottom),
    child: Row(
      children: [
        for (var i = 0; i < labels.length; i++) ...[
          if (i > 0) const SizedBox(width: 8),
          Expanded(
            child: Semantics(
              selected: i == selectedIndex,
              button: true,
              label: labels[i],
              excludeSemantics: true,
              child: GestureDetector(
                onTap: () => onSelected(i),
                child: Container(
                  padding: const EdgeInsets.symmetric(vertical: 10),
                  color: i == selectedIndex ? AlbumColors.yellow : Colors.transparent,
                  child: Text(
                    labels[i].toUpperCase(),
                    textAlign: TextAlign.center,
                    style: AlbumText.title(
                      14,
                      color: i == selectedIndex ? AlbumColors.ink : AlbumColors.white,
                    ),
                  ),
                ),
              ),
            ),
          ),
        ],
      ],
    ),
  );
}
