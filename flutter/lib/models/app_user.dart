import 'package:cloud_firestore/cloud_firestore.dart';

/// Het profiel van de gebruiker: users/{uid}.
class AppUser {
  const AppUser({
    required this.id,
    required this.username,
    required this.email,
    required this.birthDate,
  });
  final String id;
  final String username;
  final String email;
  final DateTime birthDate;

  factory AppUser.fromMap(String id, Map<String, dynamic> data) => AppUser(
    id: id,
    username: data['username'] as String? ?? '',
    email: data['email'] as String? ?? '',
    birthDate:
        (data['birthDate'] as Timestamp?)?.toDate() ?? DateTime(2000, 1, 1),
  );

  Map<String, dynamic> toMap() => {
    'username': username,
    'email': email,
    'birthDate': Timestamp.fromDate(birthDate),
    'createdAt': FieldValue.serverTimestamp(),
  };

  /// BeerDex is voor 16+ (leeftijd om bier te kopen in België).
  static const minimumAge = 16;

  static int ageOn(DateTime birthDate, DateTime today) {
    var age = today.year - birthDate.year;
    final hadBirthday =
        today.month > birthDate.month ||
        (today.month == birthDate.month && today.day >= birthDate.day);
    if (!hadBirthday) age--;
    return age;
  }
}
