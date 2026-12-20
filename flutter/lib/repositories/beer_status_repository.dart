import 'package:cloud_firestore/cloud_firestore.dart';
import 'package:firebase_auth/firebase_auth.dart';
import '../models/beer_status.dart';

/// Favorieten, scores, notities en gevangen bieren: users/{uid}/beers/{beerId}.
class BeerStatusRepository {
  CollectionReference<Map<String, dynamic>> get statuses {
    final uid = FirebaseAuth.instance.currentUser!.uid;
    return FirebaseFirestore.instance
        .collection('users')
        .doc(uid)
        .collection('beers');
  }

  Stream<Map<String, BeerStatus>> watchStatuses() {
    return statuses.snapshots().map(
      (snapshot) => {
        for (final doc in snapshot.docs)
          doc.id: BeerStatus.fromMap(doc.id, doc.data()),
      },
    );
  }

  Future<void> setFavorite(String beerId, {required bool favorite}) {
    return _save(beerId, {'favorite': favorite});
  }

  Future<void> setRating(String beerId, int rating) {
    return _save(beerId, {'rating': rating});
  }

  Future<void> setNote(String beerId, String note) {
    return _save(beerId, {'note': note});
  }

  Future<void> _save(String beerId, Map<String, dynamic> fields) {
    return statuses.doc(beerId).set({
      ...fields,
      'updatedAt': FieldValue.serverTimestamp(),
    }, SetOptions(merge: true));
  }
}
