class Brewery {
  const Brewery({
    required this.id,
    required this.name,
    required this.city,
    required this.founded,
    required this.website,
  });
  final String id;
  final String name;
  final String city;
  final int founded;
  final String website;

  factory Brewery.fromMap(String id, Map<String, dynamic> data) => Brewery(
    id: id,
    name: data['name'] as String? ?? '',
    city: data['city'] as String? ?? '',
    founded: (data['founded'] as num?)?.toInt() ?? 0,
    website: data['website'] as String? ?? '',
  );
}
