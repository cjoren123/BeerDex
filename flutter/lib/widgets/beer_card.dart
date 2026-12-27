import 'package:flutter/material.dart';
import '../models/beer.dart';
import 'album_style.dart';
import 'beer_photo.dart';

/// Een sticker in het album: foto, naam en nummer, schuin geplakt.
class BeerCard extends StatelessWidget {
  const BeerCard({
    super.key,
    required this.beer,
    required this.number,
    this.favorite = false,
    this.rotation = 0,
    this.photoHeight = 112,
    this.nameSize = 10,
    this.onTap,
  });
  final Beer beer;
  final String number;
  final bool favorite;
  final double rotation; // in graden
  final double photoHeight;
  final double nameSize;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) => Semantics(
    button: onTap != null,
    label: '${beer.name}, sticker $number${favorite ? ', favoriet' : ''}',
    excludeSemantics: true,
    child: Transform.rotate(
      angle: rotation * 3.1415926535 / 180,
      child: GestureDetector(
        onTap: onTap,
        child: Container(
          padding: const EdgeInsets.fromLTRB(6, 6, 6, 8),
          decoration: stickerBox(),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            mainAxisSize: MainAxisSize.min,
            children: [
              Stack(
                children: [
                  SizedBox(
                    height: photoHeight,
                    width: double.infinity,
                    child: BeerPhoto(beer: beer),
                  ),
                  if (favorite)
                    const Positioned(
                      right: 4,
                      top: 4,
                      child: Icon(Icons.favorite, color: AlbumColors.red, size: 18),
                    ),
                ],
              ),
              const SizedBox(height: 6),
              Row(
                crossAxisAlignment: CrossAxisAlignment.end,
                children: [
                  Expanded(
                    child: Text(
                      beer.name.toUpperCase(),
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: AlbumText.title(nameSize),
                    ),
                  ),
                  const SizedBox(width: 4),
                  Text(
                    number,
                    style: AlbumText.number(nameSize + 5, color: AlbumColors.red),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    ),
  );
}

/// Leeg vakje voor een bier dat je nog niet gevangen hebt.
class EmptySlot extends StatelessWidget {
  const EmptySlot({
    super.key,
    required this.number,
    required this.style,
    this.height = 150,
    this.onTap,
  });
  final String number;
  final String style;
  final double height;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) => Semantics(
    button: onTap != null,
    label: 'Leeg vakje $number, $style, nog niet gevangen',
    excludeSemantics: true,
    child: GestureDetector(
      onTap: onTap,
      child: CustomPaint(
        painter: _DashedBorder(),
        child: Container(
          height: height,
          color: AlbumColors.paperDark,
          alignment: Alignment.center,
          padding: const EdgeInsets.all(6),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Text(number, style: AlbumText.number(30, color: AlbumColors.slot)),
              const SizedBox(height: 2),
              // Elk woord op een regel en kleiner als het niet past, zodat een woord nooit breekt
              FittedBox(
                fit: BoxFit.scaleDown,
                child: Text(
                  style.toUpperCase().replaceFirst(' ', '\n'),
                  textAlign: TextAlign.center,
                  style: AlbumText.body(10, color: const Color(0xFF8E877B), weight: 600),
                ),
              ),
            ],
          ),
        ),
      ),
    ),
  );
}

class _DashedBorder extends CustomPainter {
  @override
  void paint(Canvas canvas, Size size) {
    final paint = Paint()
      ..color = AlbumColors.slot
      ..strokeWidth = 2
      ..style = PaintingStyle.stroke;
    const dash = 6.0, gap = 5.0;
    void line(Offset a, Offset b) {
      final total = (b - a).distance;
      final dir = (b - a) / total;
      for (double d = 0; d < total; d += dash + gap) {
        canvas.drawLine(a + dir * d, a + dir * (d + dash).clamp(0, total), paint);
      }
    }
    final r = Offset.zero & size;
    line(r.topLeft, r.topRight);
    line(r.topRight, r.bottomRight);
    line(r.bottomRight, r.bottomLeft);
    line(r.bottomLeft, r.topLeft);
  }

  @override
  bool shouldRepaint(covariant CustomPainter oldDelegate) => false;
}
