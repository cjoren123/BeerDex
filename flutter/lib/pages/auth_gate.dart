import 'package:firebase_auth/firebase_auth.dart';
import 'package:flutter/material.dart';
import '../services/auth_service.dart';
import 'app_shell.dart';
import 'login.dart';

class AuthGate extends StatefulWidget {
  const AuthGate({super.key});
  @override
  State<AuthGate> createState() => _AuthGateState();
}

class _AuthGateState extends State<AuthGate> {
  late final Stream<User?> authStream = AuthService().authStateChanges;

  @override
  Widget build(BuildContext context) => StreamBuilder<User?>(
    stream: authStream,
    builder: (context, snapshot) {
      if (snapshot.hasError) {
        return const Scaffold(
          body: Center(child: Text('Aanmelden mislukt. Probeer opnieuw.')),
        );
      }
      if (snapshot.connectionState == ConnectionState.waiting) {
        return const Scaffold(
          body: Center(child: CircularProgressIndicator()),
        );
      }
      if (snapshot.hasData) {
        return AppShell(key: ValueKey(snapshot.data!.uid));
      }
      return const LoginPage();
    },
  );
}
