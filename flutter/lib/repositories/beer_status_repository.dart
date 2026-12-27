import 'dart:async';

import 'package:cloud_firestore/cloud_firestore.dart';
import 'package:firebase_auth/firebase_auth.dart';
import '../models/beer_status.dart';
import 'ar_changes.dart';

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
    final uid = FirebaseAuth.instance.currentUser!.uid;
    final snapshots = statuses.snapshots();
    final arChanges = ArChanges.instance;

    // snapshots() + wat er net in AR bewaard is, zodat een vangst meteen in het album staat
    return Stream.multi((controller) {
      Map<String, Map<String, dynamic>>? docs;
      void send() {
        if (docs != null) controller.add(arChanges.merge(uid, docs!));
      }

      final subscription = snapshots.listen((snapshot) {
        docs = {for (final doc in snapshot.docs) doc.id: doc.data()};
        arChanges.confirm(uid, docs!);
        send();
      }, onError: controller.addError);
      arChanges.addListener(send);
      controller.onCancel = () {
        arChanges.removeListener(send);
        return subscription.cancel();
      };
    });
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
    ArChanges.instance.forget(
      FirebaseAuth.instance.currentUser!.uid,
      beerId,
      fields.keys,
    );
    return statuses.doc(beerId).set({
      ...fields,
      'updatedAt': FieldValue.serverTimestamp(),
    }, SetOptions(merge: true));
  }
}
