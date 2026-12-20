/// Datum als 20/12/2026 (zonder extra package).
String formatDate(DateTime date) {
  String two(int value) => value.toString().padLeft(2, '0');
  return '${two(date.day)}/${two(date.month)}/${date.year}';
}

/// Datum + uur als 20/12/2026 17:08.
String formatDateTime(DateTime date) {
  String two(int value) => value.toString().padLeft(2, '0');
  return '${formatDate(date)} ${two(date.hour)}:${two(date.minute)}';
}

/// Korte datum voor de stempel, bv. 18 DEC.
String shortDate(DateTime date) {
  const months = ['JAN', 'FEB', 'MRT', 'APR', 'MEI', 'JUN', 'JUL', 'AUG', 'SEP', 'OKT', 'NOV', 'DEC'];
  return '${date.day} ${months[date.month - 1]}';
}
