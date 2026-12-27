package be.thomasmore.beerdex

import io.flutter.embedding.android.FlutterFragmentActivity

// FlutterFragmentActivity in plaats van FakeUnityPlayerActivity: anders blijft de camera zwart
// op toestellen met een oudere versie dan Android 13 (cursus: Flutter integration).
class MainActivity : FlutterFragmentActivity()
