import 'package:cloud_firestore/cloud_firestore.dart';
import 'package:firebase_auth/firebase_auth.dart';
import '../models/scan.dart';

/// Scangeschiedenis: users/{uid}/scans. De AR-component schrijft hier, Flutter leest.
class ScanRepository {
  CollectionReference<Map<String, dynamic>> get scans {
    final uid = FirebaseAuth.instance.currentUser!.uid;
    return FirebaseFirestore.instance
        .collection('users')
        .doc(uid)
        .collection('scans');
  }

  Stream<List<Scan>> watchRecentScans({int limit = 20}) {
    return scans
        .orderBy('scannedAt', descending: true)
        .limit(limit)
        .snapshots()
        .map(
          (snapshot) => snapshot.docs
              .map((doc) => Scan.fromMap(doc.id, doc.data()))
              .toList(),
        );
  }

  Stream<int> watchScanCount() {
    return scans.snapshots().map((snapshot) => snapshot.size);
  }
}
