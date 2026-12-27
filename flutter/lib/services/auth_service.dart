import 'package:firebase_auth/firebase_auth.dart';

class AuthService {
  final FirebaseAuth _auth = FirebaseAuth.instance;

  Stream<User?> get authStateChanges => _auth.authStateChanges();
  User? get currentUser => _auth.currentUser;

  Future<void> signIn({required String email, required String password}) async {
    await _auth.signInWithEmailAndPassword(email: email, password: password);
  }

  Future<User> register({
    required String email,
    required String password,
  }) async {
    final credential = await _auth.createUserWithEmailAndPassword(
      email: email,
      password: password,
    );
    return credential.user!;
  }

  /// Geldig ID-token voor de AR-component (Unity schrijft via de Firestore REST-API).
  /// Zonder `true` (anders dan in workshop 3): Firebase vernieuwt het token zelf als het bijna
  /// verlopen is. Bij elke keer forceren herstart Firestore zijn snapshots() en loopt het album achter.
  Future<String?> validIdToken() async => _auth.currentUser?.getIdToken();

  Future<void> signOut() {
    return _auth.signOut();
  }
}
