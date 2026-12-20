import 'package:flutter/material.dart';
import 'album_style.dart';

/// Smaakbalkje in vijf blokjes, bv. BITTER ■■■□□ 3/5.
class TasteBar extends StatelessWidget {
  const TasteBar({super.key, required this.label, required this.value, this.max = 5, this.valueText});
  final String label;
  final int value;
  final int max;
  final String? valueText;

  @override
  Widget build(BuildContext context) => Semantics(
    label: '$label: ${valueText ?? '$value op $max'}',
    excludeSemantics: true,
    child: Padding(
      padding: const EdgeInsets.symmetric(vertical: 4),
      child: Row(
        children: [
          SizedBox(width: 74, child: Text(label.toUpperCase(), style: AlbumText.title(11))),
          Expanded(
            child: Row(
              children: [
                for (var i = 0; i < max; i++)
                  Expanded(
                    child: Container(
                      height: 12,
                      margin: const EdgeInsets.only(right: 3),
                      color: i < value ? AlbumColors.red : AlbumColors.paperDark,
                    ),
                  ),
              ],
            ),
          ),
          const SizedBox(width: 8),
          SizedBox(
            width: 40,
            child: Text(
              valueText ?? '$value/$max',
              textAlign: TextAlign.right,
              style: AlbumText.number(18),
            ),
          ),
        ],
      ),
    ),
  );
}
