import 'package:flutter/material.dart';
import '../models/beer.dart';
import '../models/beer_status.dart';
import '../models/brewery.dart';
import '../repositories/beer_repository.dart';
import '../repositories/beer_status_repository.dart';
import '../widgets/album_button.dart';
import '../widgets/album_style.dart';
import '../widgets/beer_card.dart';
import '../widgets/num_badge.dart';
import '../widgets/date_label.dart';
import '../widgets/rating_stars.dart';
import '../widgets/taste_bar.dart';

/// Alle info over één bier (niet-AR), met favoriet, score en een persoonlijke notitie.
class BeerDetailPage extends StatefulWidget {
  const BeerDetailPage({
    super.key,
    required this.beer,
    this.number,
    this.statuses,
    this.brewery,
  });
  final Beer beer;

  /// Albumnummer, bv. #017 (komt van het album of de home).
  final String? number;

  // Optioneel: data meegeven (screenshot-tests). Anders komt alles uit de repositories.
  final Stream<Map<String, BeerStatus>>? statuses;
  final Stream<Brewery?>? brewery;

  @override
  State<BeerDetailPage> createState() => _BeerDetailPageState();
}

class _BeerDetailPageState extends State<BeerDetailPage> {
  final repository = BeerStatusRepository();
  final formKey = GlobalKey<FormState>();
  final noteController = TextEditingController();
  late final Stream<Map<String, BeerStatus>> statusesStream =
      widget.statuses ?? repository.watchStatuses();
  late final Stream<Brewery?> breweryStream =
      widget.brewery ?? BeerRepository().watchBrewery(widget.beer.breweryId);
  bool isSaving = false;
  bool noteLoaded = false;

  @override
  void dispose() {
    noteController.dispose();
    super.dispose();
  }

  void _showMessage(String message) {
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text(message)),
    );
  }

  Future<void> _run(Future<void> Function() action, String success) async {
    if (isSaving) return;
    setState(() => isSaving = true);
    try {
      await action();
      if (mounted) _showMessage(success);
    } catch (_) {
      if (mounted) _showMessage('Opslaan mislukt. Probeer opnieuw.');
    } finally {
      if (mounted) setState(() => isSaving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final beer = widget.beer;
    return Scaffold(
      body: StreamBuilder<Map<String, BeerStatus>>(
        stream: statusesStream,
        builder: (context, snapshot) {
          if (snapshot.hasError) {
            return const Center(child: Text('Gegevens laden mislukt.'));
          }
          if (!snapshot.hasData) {
            return const Center(child: CircularProgressIndicator(color: AlbumColors.red));
          }
          final status = snapshot.data![beer.id] ?? BeerStatus(beerId: beer.id);
          if (!noteLoaded) {
            noteController.text = status.note;
            noteLoaded = true;
          }
          return SafeArea(
            bottom: false,
            child: ListView(
              padding: const EdgeInsets.fromLTRB(20, 8, 20, 32),
              children: [
                Row(
                  children: [
                    _SquareButton(
                      icon: Icons.arrow_back,
                      tooltip: 'Terug',
                      onPressed: () => Navigator.of(context).maybePop(),
                    ),
                    const Spacer(),
                    _SquareButton(
                      icon: status.favorite ? Icons.favorite : Icons.favorite_border,
                      color: status.favorite ? AlbumColors.red : AlbumColors.white,
                      iconColor: status.favorite ? AlbumColors.white : AlbumColors.ink,
                      tooltip: status.favorite
                          ? 'Verwijder uit favorieten'
                          : 'Bewaar als favoriet',
                      onPressed: isSaving
                          ? null
                          : () => _run(
                              () => repository.setFavorite(
                                beer.id,
                                favorite: !status.favorite,
                              ),
                              status.favorite
                                  ? 'Verwijderd uit je favorieten.'
                                  : 'Bewaard als favoriet.',
                            ),
                    ),
                  ],
                ),
                const SizedBox(height: 16),
                SizedBox(
                  height: 300,
                  child: Stack(
                    clipBehavior: Clip.none,
                    children: [
                      Center(
                        child: SizedBox(
                          width: 210,
                          child: status.caught
                              ? BeerCard(
                                  beer: beer,
                                  number: widget.number ?? '',
                                  rotation: -3,
                                  photoHeight: 230,
                                  nameSize: 13,
                                )
                              : EmptySlot(
                                  number: widget.number ?? '?',
                                  style: beer.style,
                                  height: 280,
                                ),
                        ),
                      ),
                      if (status.caught)
                        Positioned(
                          right: 4,
                          top: 0,
                          child: _Stamp(
                            date: status.caughtAt == null
                                ? null
                                : shortDate(status.caughtAt!),
                          ),
                        ),
                    ],
                  ),
                ),
                const SizedBox(height: 20),
                Text(beer.name.toUpperCase(), style: AlbumText.title(30)),
                const SizedBox(height: 4),
                Text(
                  beer.breweryName,
                  style: AlbumText.body(16, color: AlbumColors.muted, weight: 600),
                ),
                const SizedBox(height: 12),
                Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  children: [
                    if (widget.number != null) NumBadge(text: widget.number!),
                    NumBadge(text: beer.style.toUpperCase()),
                    NumBadge(text: '${beer.abv.toStringAsFixed(1)}% ALC.'),
                  ],
                ),
                if (!status.caught) ...[
                  const SizedBox(height: 16),
                  Container(
                    padding: const EdgeInsets.all(12),
                    decoration: stickerBox(color: AlbumColors.yellow, shadow: 0),
                    child: Text(
                      'Nog niet gevangen. Scan het etiket en vang dit bier in AR.',
                      style: AlbumText.body(14, weight: 600),
                    ),
                  ),
                ],
                const SizedBox(height: 16),
                Text(beer.description, style: AlbumText.body(15, height: 1.45)),
                _Section('Smaak'),
                TasteBar(label: 'Bitter', value: beer.bitter),
                TasteBar(label: 'Zoet', value: beer.sweet),
                TasteBar(label: 'Fruitig', value: beer.fruity),
                TasteBar(label: 'Moutig', value: beer.malty),
                _Section('Schenken'),
                _Fact(label: 'Glas', value: beer.glass),
                _Fact(label: 'Temperatuur', value: beer.servingTemp),
                StreamBuilder<Brewery?>(
                  stream: breweryStream,
                  builder: (context, brewerySnapshot) {
                    final brewery = brewerySnapshot.data;
                    if (brewery == null) return const SizedBox.shrink();
                    return Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        _Section('Brouwerij'),
                        _Fact(label: 'Naam', value: brewery.name),
                        _Fact(label: 'Plaats', value: brewery.city),
                        _Fact(label: 'Sinds', value: '${brewery.founded}'),
                        _Fact(label: 'Website', value: brewery.website),
                      ],
                    );
                  },
                ),
                _Section('Jouw score'),
                Align(
                  alignment: Alignment.centerLeft,
                  child: RatingStars(
                    rating: status.rating,
                    onChanged: isSaving
                        ? null
                        : (rating) => _run(
                            () => repository.setRating(beer.id, rating),
                            rating == 0 ? 'Score verwijderd.' : 'Score bewaard.',
                          ),
                  ),
                ),
                _Section('Notitie'),
                Form(
                  key: formKey,
                  child: TextFormField(
                    controller: noteController,
                    enabled: !isSaving,
                    maxLines: 3,
                    maxLength: 200,
                    style: AlbumText.body(15),
                    decoration: const InputDecoration(
                      hintText: 'Waar en met wie dronk je het?',
                    ),
                    validator: (value) => (value ?? '').trim().length > 200
                        ? 'Maximaal 200 tekens.'
                        : null,
                  ),
                ),
                const SizedBox(height: 8),
                AlbumButton(
                  label: isSaving ? 'Even wachten...' : 'Notitie bewaren',
                  color: AlbumColors.white,
                  onPressed: isSaving
                      ? null
                      : () {
                          if (!formKey.currentState!.validate()) return;
                          _run(
                            () => repository.setNote(
                              beer.id,
                              noteController.text.trim(),
                            ),
                            'Notitie bewaard.',
                          );
                        },
                ),
              ],
            ),
          );
        },
      ),
    );
  }
}

class _Section extends StatelessWidget {
  const _Section(this.title);
  final String title;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.only(top: 24, bottom: 8),
    child: Container(
      padding: const EdgeInsets.only(bottom: 6),
      decoration: const BoxDecoration(
        border: Border(bottom: BorderSide(color: AlbumColors.ink, width: 2)),
      ),
      child: Text(title.toUpperCase(), style: AlbumText.title(16)),
    ),
  );
}

class _Fact extends StatelessWidget {
  const _Fact({required this.label, required this.value});
  final String label;
  final String value;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 4),
    child: Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        SizedBox(
          width: 110,
          child: Text(label.toUpperCase(), style: AlbumText.title(11, color: AlbumColors.muted)),
        ),
        Expanded(child: Text(value, style: AlbumText.body(15, weight: 500))),
      ],
    ),
  );
}

/// Rode stempel "GEVANGEN 18 DEC" over de sticker.
class _Stamp extends StatelessWidget {
  const _Stamp({this.date});
  final String? date;

  @override
  Widget build(BuildContext context) => Transform.rotate(
    angle: 0.2,
    child: Container(
      width: 92,
      height: 92,
      alignment: Alignment.center,
      decoration: BoxDecoration(
        shape: BoxShape.circle,
        color: AlbumColors.red,
        border: Border.all(color: AlbumColors.ink, width: 2),
        boxShadow: hardShadow(3),
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Text('GEVANGEN', style: AlbumText.title(9, color: AlbumColors.white)),
          if (date != null)
            Text(date!, style: AlbumText.number(22, color: AlbumColors.white)),
        ],
      ),
    ),
  );
}

class _SquareButton extends StatelessWidget {
  const _SquareButton({
    required this.icon,
    required this.tooltip,
    required this.onPressed,
    this.color = AlbumColors.white,
    this.iconColor = AlbumColors.ink,
  });
  final IconData icon;
  final String tooltip;
  final VoidCallback? onPressed;
  final Color color;
  final Color iconColor;

  @override
  Widget build(BuildContext context) => Tooltip(
    message: tooltip,
    child: Semantics(
      button: true,
      label: tooltip,
      excludeSemantics: true,
      child: GestureDetector(
        onTap: onPressed,
        child: Container(
          width: 48,
          height: 48,
          decoration: stickerBox(color: color, shadow: 3),
          child: Icon(icon, color: iconColor),
        ),
      ),
    ),
  );
}
