import 'package:cloud_firestore/cloud_firestore.dart';
import 'package:firebase_auth/firebase_auth.dart';
import '../models/app_user.dart';

/// Het profiel van de gebruiker: users/{uid}.
class UserRepository {
  final users = FirebaseFirestore.instance.collection('users');
  String get uid => FirebaseAuth.instance.currentUser!.uid;

  Future<void> createProfile(AppUser user) {
    return users.doc(user.id).set(user.toMap());
  }

  Stream<AppUser?> watchMyProfile() {
    return users.doc(uid).snapshots().map((doc) {
      final data = doc.data();
      if (!doc.exists || data == null) return null;
      return AppUser.fromMap(doc.id, data);
    });
  }
}
