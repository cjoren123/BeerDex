import 'package:beerdex/repositories/ar_changes.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('een vangst is meteen zichtbaar, ook als Firestore nog achterloopt', () {
    final changes = ArChanges();
    var updates = 0;
    changes.addListener(() => updates++);
    changes.saved('u1', 'cara_pils', 'caught', 'true');

    expect(updates, 1);
    final status = changes.merge('u1', {})['cara_pils']!;
    expect(status.caught, isTrue);
    expect(status.caughtAt, isNotNull);
    expect(changes.merge('u2', {}), isEmpty); // niet bij een andere gebruiker
  });

  test('andere velden uit Firestore blijven behouden', () {
    final changes = ArChanges()..saved('u1', 'duvel', 'rating', '4');
    final status = changes.merge('u1', {'duvel': {'caught': true, 'rating': 2}})['duvel']!;
    expect(status.caught, isTrue);
    expect(status.rating, 4);
  });

  test('na bevestiging telt Firestore weer', () {
    final changes = ArChanges()
      ..saved('u1', 'duvel', 'caught', 'true')
      ..saved('u1', 'duvel', 'favorite', 'true');
    changes.confirm('u1', {'duvel': {'caught': true, 'favorite': true}});
    final status = changes.merge('u1', {'duvel': {'caught': true, 'favorite': false}})['duvel']!;
    expect(status.favorite, isFalse);
    expect(status.caughtAt, isNull);
  });

  test('een scan of een aanpassing in Flutter wordt niet overschreven', () {
    final changes = ArChanges()
      ..saved('u1', 'duvel', 'scan', '')
      ..saved('u1', 'duvel', 'rating', '4')
      ..forget('u1', 'duvel', ['rating', 'updatedAt']);
    expect(changes.merge('u1', {'duvel': {'rating': 1}})['duvel']!.rating, 1);
  });
}
