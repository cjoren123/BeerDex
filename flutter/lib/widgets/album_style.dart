import 'package:flutter/material.dart';

/// Huisstijl "Verzamelalbum" (stijl B uit Figma): papier, inkt, rood, blauw en geel,
/// dikke zwarte randen en harde schaduwen zonder vervaging.
class AlbumColors {
  static const paper = Color(0xFFEFEBE1);
  static const paperDark = Color(0xFFE5E0D3);
  static const ink = Color(0xFF161514);
  static const red = Color(0xFFD23A2A);
  static const blue = Color(0xFF2546A8);
  static const yellow = Color(0xFFF2C230);
  static const white = Color(0xFFFFFFFF);
  static const muted = Color(0xFF6B655C);
  static const slot = Color(0xFFA9A296);
}

class AlbumText {
  /// Titels en labels: Archivo Black, altijd in hoofdletters.
  static TextStyle title(double size, {Color color = AlbumColors.ink}) =>
      TextStyle(fontFamily: 'ArchivoBlack', fontSize: size, color: color, height: 1.1);

  /// Nummers zoals #017 en 07/27: Bebas Neue.
  static TextStyle number(double size, {Color color = AlbumColors.ink}) =>
      TextStyle(fontFamily: 'BebasNeue', fontSize: size, color: color, height: 1);

  /// Lopende tekst: Archivo (variabel lettertype, gewicht via FontVariation).
  static TextStyle body(
    double size, {
    Color color = AlbumColors.ink,
    double weight = 400,
    double? height,
  }) => TextStyle(
    fontFamily: 'Archivo',
    fontSize: size,
    color: color,
    height: height,
    fontVariations: [FontVariation('wght', weight)],
  );

  /// Klein grijs kopje boven een sectie.
  static TextStyle kicker() =>
      body(12, color: AlbumColors.muted, weight: 700).copyWith(letterSpacing: 1);
}

/// Harde schaduw zoals een sticker die net loskomt.
List<BoxShadow> hardShadow([double offset = 4]) => [
  BoxShadow(color: AlbumColors.ink, offset: Offset(offset, offset)),
];

BoxDecoration stickerBox({
  Color color = AlbumColors.white,
  double border = 2,
  double shadow = 3,
}) => BoxDecoration(
  color: color,
  border: Border.all(color: AlbumColors.ink, width: border),
  boxShadow: shadow == 0 ? null : hardShadow(shadow),
);

ThemeData albumTheme() {
  final base = ThemeData(
    useMaterial3: true,
    colorScheme: ColorScheme.fromSeed(
      seedColor: AlbumColors.red,
      primary: AlbumColors.red,
      secondary: AlbumColors.yellow,
      surface: AlbumColors.paper,
    ),
    scaffoldBackgroundColor: AlbumColors.paper,
    fontFamily: 'Archivo',
  );
  return base.copyWith(
    textTheme: base.textTheme.apply(
      bodyColor: AlbumColors.ink,
      displayColor: AlbumColors.ink,
    ),
    inputDecorationTheme: const InputDecorationTheme(
      filled: true,
      fillColor: AlbumColors.white,
      border: OutlineInputBorder(
        borderRadius: BorderRadius.zero,
        borderSide: BorderSide(color: AlbumColors.ink, width: 2),
      ),
      enabledBorder: OutlineInputBorder(
        borderRadius: BorderRadius.zero,
        borderSide: BorderSide(color: AlbumColors.ink, width: 2),
      ),
      focusedBorder: OutlineInputBorder(
        borderRadius: BorderRadius.zero,
        borderSide: BorderSide(color: AlbumColors.blue, width: 3),
      ),
    ),
    snackBarTheme: SnackBarThemeData(
      backgroundColor: AlbumColors.ink,
      contentTextStyle: AlbumText.body(14, color: AlbumColors.white, weight: 600),
      behavior: SnackBarBehavior.floating,
      shape: const RoundedRectangleBorder(),
    ),
  );
}
