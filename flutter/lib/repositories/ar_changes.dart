import 'package:cloud_firestore/cloud_firestore.dart';
import 'package:flutter/foundation.dart';
import '../models/beer_status.dart';

/// Wat Unity net in Firestore bewaard heeft, maar wat nog niet via snapshots() binnen is.
/// Zo staat een gevangen bier meteen in het album. Zodra Firestore hetzelfde doorstuurt,
/// is de lokale versie niet meer nodig.
class ArChanges extends ChangeNotifier {
  static final instance = ArChanges();

  final Map<String, Map<String, Object>> _changes = {}; // 'uid/beerId' -> velden

  /// [value] is de tekst uit het bericht "saved" van Unity.
  void saved(String uid, String beerId, String field, String value) {
    final Object? parsed = switch (field) {
      'caught' || 'favorite' => value == 'true',
      'rating' => int.tryParse(value),
      _ => null, // een scan hoort niet bij de status
    };
    if (parsed == null) return;
    final fields = _changes.putIfAbsent('$uid/$beerId', () => {});
    fields[field] = parsed;
    if (field == 'caught') fields['caughtAt'] = Timestamp.now();
    notifyListeners();
  }

  /// De gebruiker past dit veld nu in Flutter aan: dan telt die nieuwe waarde.
  void forget(String uid, String beerId, Iterable<String> fields) {
    _changes['$uid/$beerId']?.removeWhere((field, _) => fields.contains(field));
  }

  /// Nieuwe gegevens uit Firestore: wat daar al in staat, hoeven we niet meer te onthouden.
  void confirm(String uid, Map<String, Map<String, dynamic>> docs) {
    for (final MapEntry(key: beerId, value: data) in docs.entries) {
      final fields = _changes['$uid/$beerId'];
      if (fields == null) continue;
      if (fields['caught'] == data['caught']) fields.remove('caughtAt');
      fields.removeWhere((field, value) => field != 'caughtAt' && data[field] == value);
      if (fields.isEmpty) _changes.remove('$uid/$beerId');
    }
  }

  Map<String, BeerStatus> merge(String uid, Map<String, Map<String, dynamic>> docs) {
    final merged = {...docs};
    for (final MapEntry(:key, value: fields) in _changes.entries) {
      if (!key.startsWith('$uid/')) continue;
      final beerId = key.substring(uid.length + 1);
      merged[beerId] = {...?docs[beerId], ...fields};
    }
    return {
      for (final entry in merged.entries)
        entry.key: BeerStatus.fromMap(entry.key, entry.value),
    };
  }
}
