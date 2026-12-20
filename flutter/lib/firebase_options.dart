// Firebase-configuratie voor project beerdex-67df0 (Android-app be.thomasmore.beerdex).
// Zelfde inhoud als `flutterfire configure --platforms=android` maakt.
import 'package:firebase_core/firebase_core.dart' show FirebaseOptions;
import 'package:flutter/foundation.dart'
    show defaultTargetPlatform, kIsWeb, TargetPlatform;

class DefaultFirebaseOptions {
  static FirebaseOptions get currentPlatform {
    if (kIsWeb) {
      throw UnsupportedError('BeerDex is alleen geconfigureerd voor Android.');
    }
    switch (defaultTargetPlatform) {
      case TargetPlatform.android:
        return android;
      default:
        throw UnsupportedError('BeerDex is alleen geconfigureerd voor Android.');
    }
  }

  static const FirebaseOptions android = FirebaseOptions(
    apiKey: 'AIzaSyCdpYiOiYLMzaP-lv4u-f71e8OoqS00kGA',
    appId: '1:811579448753:android:452088ddc847dd640b7190',
    messagingSenderId: '811579448753',
    projectId: 'beerdex-67df0',
    storageBucket: 'beerdex-67df0.firebasestorage.app',
  );
}
