import 'package:flutter/material.dart';
import 'album_style.dart';

/// Dikke knop met zwarte rand en harde schaduw. Zonder onPressed wordt hij grijs.
class AlbumButton extends StatelessWidget {
  const AlbumButton({
    super.key,
    required this.label,
    required this.onPressed,
    this.color = AlbumColors.yellow,
    this.icon,
    this.fontSize = 16,
  });
  final String label;
  final VoidCallback? onPressed;
  final Color color;
  final IconData? icon;
  final double fontSize;

  @override
  Widget build(BuildContext context) {
    final enabled = onPressed != null;
    final fg = enabled ? AlbumColors.ink : const Color(0xFF9C9586);
    return Semantics(
      button: true,
      enabled: enabled,
      label: label,
      excludeSemantics: true,
      child: GestureDetector(
        onTap: onPressed,
        child: Container(
          padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 15),
          decoration: BoxDecoration(
            color: enabled ? color : const Color(0xFFD8D2C4),
            border: Border.all(color: enabled ? AlbumColors.ink : fg, width: 3),
            boxShadow: enabled ? hardShadow(4) : null,
          ),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              if (icon != null) ...[
                Icon(icon, color: fg, size: fontSize + 4),
                const SizedBox(width: 8),
              ],
              Flexible(
                child: Text(
                  label.toUpperCase(),
                  textAlign: TextAlign.center,
                  style: AlbumText.title(fontSize, color: fg),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
