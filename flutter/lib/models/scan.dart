import 'package:cloud_firestore/cloud_firestore.dart';

/// Eén scan van een flesje: users/{uid}/scans/{scanId}. Wordt geschreven door de AR-component.
class Scan {
  const Scan({required this.id, required this.beerId, this.scannedAt});
  final String id;
  final String beerId;
  final DateTime? scannedAt;

  factory Scan.fromMap(String id, Map<String, dynamic> data) => Scan(
    id: id,
    beerId: data['beerId'] as String? ?? '',
    scannedAt: (data['scannedAt'] as Timestamp?)?.toDate(),
  );
}
