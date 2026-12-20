import 'package:flutter/material.dart';
import 'album_style.dart';

/// Geel nummerplaatje, bv. #017.
class NumBadge extends StatelessWidget {
  const NumBadge({super.key, required this.text, this.size = 18});
  final String text;
  final double size;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
    decoration: stickerBox(color: AlbumColors.yellow, shadow: 0),
    child: Text(text, style: AlbumText.number(size)),
  );
}

/// Albumnummer van het bier: de bieren staan alfabetisch, dus #001 is het eerste.
String albumNumber(int index) => '#${(index + 1).toString().padLeft(3, '0')}';
