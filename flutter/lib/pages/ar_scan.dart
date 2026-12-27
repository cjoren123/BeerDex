import 'dart:async';
import 'dart:convert';

import 'package:firebase_auth/firebase_auth.dart';
import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_embed_unity/flutter_embed_unity.dart';
import 'package:permission_handler/permission_handler.dart';

import '../models/beer.dart';
import '../models/beer_status.dart';
import '../repositories/ar_changes.dart';
import '../services/auth_service.dart';
import 'beer_detail.dart';
import '../widgets/album_button.dart';
import '../widgets/album_style.dart';
import '../widgets/num_badge.dart';

/// Opent de AR-scanner. Werkt alleen op Android (Unity/Vuforia-export).
Future<void> openArScan(
  BuildContext context, {
  required List<Beer> beers,
  required Map<String, BeerStatus> statuses,
}) async {
  if (kIsWeb || defaultTargetPlatform != TargetPlatform.android) {
    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(content: Text('De AR-scanner werkt alleen op Android.')),
    );
    return;
  }
  if (beers.isEmpty) {
    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(content: Text('Nog geen bieren geladen. Probeer zo opnieuw.')),
    );
    return;
  }
  // Eerst de camera vragen: Unity krijgt in Flutter het antwoord op zijn eigen vraag niet,
  // waardoor Vuforia niet start en het beeld zwart blijft.
  final camera = await Permission.camera.request();
  if (!context.mounted) return;
  if (!camera.isGranted) {
    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(
        content: Text('Zonder camera kan je niet scannen.'),
        action: SnackBarAction(label: 'Instellingen', onPressed: openAppSettings),
      ),
    );
    return;
  }
  Navigator.of(context).push(
    MaterialPageRoute(
      builder: (_) => ArScanPage(
        beers: List.unmodifiable(beers),
        statuses: Map.unmodifiable(statuses),
      ),
    ),
  );
}

/// AR-scanner: toont de Unity/Vuforia-scène met EmbedUnity (workshop 3).
/// Flutter stuurt de bieren + status naar Unity; Unity schrijft zelf naar Firestore
/// met een ID-token dat Flutter per schrijfactie meegeeft.
class ArScanPage extends StatefulWidget {
  const ArScanPage({super.key, required this.beers, required this.statuses});
  final List<Beer> beers;
  final Map<String, BeerStatus> statuses;

  @override
  State<ArScanPage> createState() => _ArScanPageState();
}

class _ArScanPageState extends State<ArScanPage> {
  static const bridge = 'FlutterBridge';

  // Elke AR-sessie krijgt een eigen id, zodat oude berichten genegeerd worden.
  final String sessionId = DateTime.now().microsecondsSinceEpoch.toString();
  final authService = AuthService();
  Timer? readyTimer;
  StreamSubscription<User?>? authSubscription;
  String? sessionUid;
  bool unityReady = false;
  bool catching = false;
  Beer? trackedBeer;
  String trackingText = 'AR wordt geladen...';
  String statusText = '';

  @override
  void initState() {
    super.initState();
    // Unity is pas klaar als de scène geladen is: elke seconde opnieuw vragen.
    readyTimer = Timer.periodic(
      const Duration(seconds: 1),
      (_) => sendToUnity(bridge, 'RequestReady', sessionId),
    );
    authSubscription = authService.authStateChanges.listen((user) {
      if (user == null && mounted) Navigator.of(context).pop();
    });
  }

  @override
  void dispose() {
    readyTimer?.cancel();
    authSubscription?.cancel();
    sendToUnity(bridge, 'ClearSession', sessionId);
    super.dispose();
  }

  Beer? _beerById(String id) {
    for (final beer in widget.beers) {
      if (beer.id == id) return beer;
    }
    return null;
  }

  void _onMessageFromUnity(String message) {
    final Object? decoded;
    try {
      decoded = jsonDecode(message);
    } catch (_) {
      return;
    }
    if (decoded is! Map<String, dynamic>) return;
    if (decoded['sessionId'] != sessionId) return;
    final type = decoded['type'] as String? ?? '';
    final text = decoded['message'] as String? ?? '';
    final beerId = decoded['beerId'] as String? ?? '';
    final value = decoded['value'] as String? ?? '';

    switch (type) {
      case 'ready':
        if (unityReady) return;
        readyTimer?.cancel();
        setState(() {
          unityReady = true;
          trackingText = 'Richt je camera op het etiket';
        });
        _sendBeers();
      case 'tracking':
        setState(() {
          trackedBeer = _beerById(beerId);
          trackingText = trackedBeer == null
              ? 'Richt je camera op het etiket'
              : '${trackedBeer!.name} herkend';
          if (trackedBeer != null) statusText = ''; // "Richt je camera..." is dan niet meer nodig
        });
      case 'save':
        _authoriseSave(decoded['writeId'] as String? ?? '');
      case 'saved':
        final field = decoded['field'] as String? ?? '';
        ArChanges.instance.saved(sessionUid ?? '', beerId, field, value);
        _showSaved(field, beerId, value);
      case 'catch':
        setState(() {
          catching = value == 'started';
          statusText = text;
        });
      case 'status':
      case 'error':
        setState(() => statusText = text);
    }
  }

  void _sendBeers() {
    final user = authService.currentUser;
    if (user == null) return;
    sessionUid = user.uid;
    final payload = {
      'sessionId': sessionId,
      'projectId': Firebase.app().options.projectId,
      'uid': user.uid,
      'beers': [for (final beer in widget.beers) beer.toUnityMap()],
      'statuses': {
        for (final entry in widget.statuses.entries)
          entry.key: entry.value.toUnityMap(),
      },
    };
    sendToUnity(bridge, 'LoadBeers', jsonEncode(payload));
  }

  /// Unity vraagt een token om één schrijfactie te doen (zoals _authoriseSwipe in workshop 3).
  Future<void> _authoriseSave(String writeId) async {
    final cancel = jsonEncode({'sessionId': sessionId, 'writeId': writeId});
    try {
      final user = authService.currentUser;
      if (user == null || user.uid != sessionUid) {
        sendToUnity(bridge, 'CancelSave', cancel);
        return;
      }
      final token = await authService.validIdToken();
      if (!mounted) return;
      if (token == null) {
        sendToUnity(bridge, 'CancelSave', cancel);
        return;
      }
      sendToUnity(
        bridge,
        'CommitSave',
        jsonEncode({'sessionId': sessionId, 'writeId': writeId, 'idToken': token}),
      );
    } catch (_) {
      if (mounted) sendToUnity(bridge, 'CancelSave', cancel);
    }
  }

  void _showSaved(String field, String beerId, String value) {
    final name = _beerById(beerId)?.name ?? 'Bier';
    final String? text = switch (field) {
      'favorite' => value == 'true'
          ? '$name bewaard als favoriet'
          : '$name verwijderd uit je favorieten',
      'rating' => value == '0'
          ? 'Score voor $name verwijderd'
          : '$name: $value ster${value == '1' ? '' : 'ren'}',
      'caught' => '$name zit nu in je BeerDex!',
      _ => null, // een scan bewaren we stil
    };
    if (text == null) return;
    ScaffoldMessenger.of(context)
      ..hideCurrentSnackBar()
      ..showSnackBar(SnackBar(content: Text(text)));
  }

  void _openDetail(Beer beer) {
    final index = widget.beers.indexWhere((b) => b.id == beer.id);
    Navigator.of(context).pushReplacement(
      MaterialPageRoute(
        builder: (_) => BeerDetailPage(
          beer: beer,
          number: index < 0 ? null : albumNumber(index),
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final beer = trackedBeer;
    return Scaffold(
      backgroundColor: AlbumColors.ink,
      body: Column(
        children: [
          Expanded(
            child: Stack(
              children: [
                Positioned.fill(child: EmbedUnity(onMessageFromUnity: _onMessageFromUnity)),
                // Tot de Unity-scène geladen is: eigen laadscherm over het Unity-logo
                if (!unityReady)
                  Positioned.fill(
                    child: ColoredBox(
                      color: AlbumColors.ink,
                      child: Column(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          const CircularProgressIndicator(color: AlbumColors.yellow),
                          const SizedBox(height: 20),
                          Text(
                            'CAMERA STARTEN...',
                            style: AlbumText.title(18, color: AlbumColors.white),
                          ),
                        ],
                      ),
                    ),
                  ),
                Positioned(
                  left: 16,
                  top: MediaQuery.paddingOf(context).top + 12,
                  child: Semantics(
                    button: true,
                    label: 'Sluit de scanner',
                    excludeSemantics: true,
                    child: GestureDetector(
                      onTap: () => Navigator.of(context).maybePop(),
                      child: Container(
                        width: 48,
                        height: 48,
                        decoration: stickerBox(shadow: 3),
                        child: const Icon(Icons.close, color: AlbumColors.ink),
                      ),
                    ),
                  ),
                ),
              ],
            ),
          ),
          Container(
            decoration: const BoxDecoration(
              color: AlbumColors.paper,
              border: Border(top: BorderSide(color: AlbumColors.ink, width: 3)),
            ),
            child: SafeArea(
              top: false,
              child: Padding(
                padding: const EdgeInsets.fromLTRB(20, 16, 24, 16),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Semantics(
                      liveRegion: true,
                      child: Text(trackingText.toUpperCase(), style: AlbumText.title(18)),
                    ),
                    if (statusText.isNotEmpty) ...[
                      const SizedBox(height: 4),
                      Text(
                        statusText,
                        style: AlbumText.body(14, color: AlbumColors.muted, weight: 600),
                      ),
                    ],
                    const SizedBox(height: 14),
                    // Vangen gebeurt met de knop op het AR-kaartje
                    AlbumButton(
                      label: 'Details',
                      color: AlbumColors.white,
                      onPressed: beer != null && !catching
                          ? () => _openDetail(beer)
                          : null,
                    ),
                  ],
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}
