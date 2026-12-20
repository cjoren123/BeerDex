import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/material.dart';
import 'firebase_options.dart';
import 'pages/auth_gate.dart';
import 'widgets/album_style.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  await Firebase.initializeApp(
    options: DefaultFirebaseOptions.currentPlatform,
  );
  runApp(const BeerDexApp());
}

class BeerDexApp extends StatelessWidget {
  const BeerDexApp({super.key});

  @override
  Widget build(BuildContext context) => MaterialApp(
    title: 'BeerDex',
    debugShowCheckedModeBanner: false,
    theme: beerDexTheme(),
    home: const AuthGate(),
  );
}

/// Thema in stijl B (Verzamelalbum), zie widgets/album_style.dart.
ThemeData beerDexTheme() => albumTheme();
