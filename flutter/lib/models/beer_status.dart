import 'package:cloud_firestore/cloud_firestore.dart';

/// Wat één gebruiker over één bier bewaart: users/{uid}/beers/{beerId}.
class BeerStatus {
  const BeerStatus({
    required this.beerId,
    this.favorite = false,
    this.rating = 0,
    this.note = '',
    this.caught = false,
    this.caughtAt,
  });
  final String beerId;
  final bool favorite;
  final int rating; // 0 = nog geen score, anders 1 tot 5
  final String note;
  final bool caught;
  final DateTime? caughtAt;

  factory BeerStatus.fromMap(String beerId, Map<String, dynamic> data) =>
      BeerStatus(
        beerId: beerId,
        favorite: data['favorite'] == true,
        rating: (data['rating'] as num?)?.toInt() ?? 0,
        note: data['note'] as String? ?? '',
        caught: data['caught'] == true,
        caughtAt: (data['caughtAt'] as Timestamp?)?.toDate(),
      );

  /// Wat de AR-component nodig heeft om het juiste hartje, de sterren en "gevangen" te tonen.
  Map<String, dynamic> toUnityMap() => {
    'favorite': favorite,
    'rating': rating,
    'caught': caught,
  };
}
