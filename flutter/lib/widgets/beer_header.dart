import 'package:flutter/material.dart';
import 'album_style.dart';

/// Gekleurde kopbalk bovenaan een tab (rood op Home, blauw in het album, zwart bij Profiel).
class BeerHeader extends StatelessWidget {
  const BeerHeader({
    super.key,
    required this.title,
    this.color = AlbumColors.red,
    this.kicker,
    this.trailing,
  });
  final String title;
  final Color color;
  final String? kicker;
  final Widget? trailing;

  @override
  Widget build(BuildContext context) => Container(
    color: color,
    padding: EdgeInsets.fromLTRB(20, 14 + MediaQuery.paddingOf(context).top, 20, 14),
    child: Row(
      crossAxisAlignment: CrossAxisAlignment.end,
      children: [
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            mainAxisSize: MainAxisSize.min,
            children: [
              if (kicker != null)
                Text(
                  kicker!.toUpperCase(),
                  style: AlbumText.body(12, color: const Color(0xFFE9E4FA), weight: 700)
                      .copyWith(letterSpacing: 1),
                ),
              Text(
                title.toUpperCase(),
                style: AlbumText.title(28, color: AlbumColors.white),
              ),
            ],
          ),
        ),
        ?trailing,
      ],
    ),
  );
}

/// Schuin geplakt label, bv. ALBUM 2026.
class TiltedTag extends StatelessWidget {
  const TiltedTag({super.key, required this.text, this.angle = 4, this.color = AlbumColors.yellow});
  final String text;
  final double angle;
  final Color color;

  @override
  Widget build(BuildContext context) => Transform.rotate(
    angle: angle * 3.1415926535 / 180,
    child: Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
      decoration: stickerBox(color: color, shadow: 0),
      child: Text(text.toUpperCase(), style: AlbumText.title(11)),
    ),
  );
}
