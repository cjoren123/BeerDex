import 'package:flutter/material.dart';

class Beer {
  const Beer({
    required this.id,
    required this.name,
    required this.breweryId,
    required this.breweryName,
    required this.style,
    required this.abv,
    required this.color,
    required this.bitter,
    required this.sweet,
    required this.fruity,
    required this.malty,
    required this.servingTemp,
    required this.glass,
    required this.description,
    required this.imageUrl,
  });
  final String id;
  final String name;
  final String breweryId;
  final String breweryName;
  final String style;
  final double abv;
  final String color;
  final int bitter;
  final int sweet;
  final int fruity;
  final int malty;
  final String servingTemp;
  final String glass;
  final String description;
  final String imageUrl;

  factory Beer.fromMap(String id, Map<String, dynamic> data) => Beer(
    id: id,
    name: data['name'] as String? ?? '',
    breweryId: data['breweryId'] as String? ?? '',
    breweryName: data['breweryName'] as String? ?? '',
    style: data['style'] as String? ?? '',
    abv: (data['abv'] as num?)?.toDouble() ?? 0,
    color: data['color'] as String? ?? '#E8B93A',
    bitter: (data['bitter'] as num?)?.toInt() ?? 0,
    sweet: (data['sweet'] as num?)?.toInt() ?? 0,
    fruity: (data['fruity'] as num?)?.toInt() ?? 0,
    malty: (data['malty'] as num?)?.toInt() ?? 0,
    servingTemp: data['servingTemp'] as String? ?? '',
    glass: data['glass'] as String? ?? '',
    description: data['description'] as String? ?? '',
    imageUrl: data['imageUrl'] as String? ?? '',
  );

  /// Wat de AR-component nodig heeft (bericht LoadBeers naar Unity).
  Map<String, dynamic> toUnityMap() => {
    'id': id,
    'name': name,
    'breweryId': breweryId,
    'breweryName': breweryName,
    'style': style,
    'abv': abv,
    'color': color,
    'bitter': bitter,
    'sweet': sweet,
    'fruity': fruity,
    'malty': malty,
    'servingTemp': servingTemp,
    'glass': glass,
  };

  /// De kleur van het bier, bv. "#E8B93A".
  Color get beerColor {
    final hex = color.replaceFirst('#', '');
    final value = int.tryParse(hex, radix: 16);
    if (hex.length != 6 || value == null) return const Color(0xFFE8B93A);
    return Color(0xFF000000 | value);
  }
}
