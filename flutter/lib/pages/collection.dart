import 'package:flutter/material.dart';
import '../models/beer.dart';
import '../models/beer_status.dart';
import '../repositories/beer_repository.dart';
import '../repositories/beer_status_repository.dart';
import '../viewmodels/collection_viewmodel.dart';
import '../widgets/album_style.dart';
import '../widgets/beer_card.dart';
import '../widgets/beer_header.dart';
import '../widgets/num_badge.dart';
import 'ar_scan.dart';
import 'beer_detail.dart';

/// Het album: elk bier heeft een vast nummer. Gevangen = sticker, nog niet = leeg vakje.
class CollectionPage extends StatefulWidget {
  const CollectionPage({super.key, this.beers, this.statuses});

  // Optioneel: data meegeven (screenshot-tests). Anders komt alles uit de repositories.
  final Stream<List<Beer>>? beers;
  final Stream<Map<String, BeerStatus>>? statuses;

  @override
  State<CollectionPage> createState() => _CollectionPageState();
}

class _CollectionPageState extends State<CollectionPage> {
  final viewModel = CollectionViewModel();
  late final Stream<List<Beer>> beersStream =
      widget.beers ?? BeerRepository().watchBeers();
  late final Stream<Map<String, BeerStatus>> statusesStream =
      widget.statuses ?? BeerStatusRepository().watchStatuses();

  // Elke sticker staat een tikje anders, zoals echt geplakt.
  static const rotations = [-2.0, 1.5, -1.0, 2.0, -0.5, -1.5, 1.0];

  @override
  void dispose() {
    viewModel.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => StreamBuilder<List<Beer>>(
    stream: beersStream,
    builder: (context, beersSnapshot) => StreamBuilder<Map<String, BeerStatus>>(
      stream: statusesStream,
      builder: (context, statusesSnapshot) {
        if (beersSnapshot.hasError || statusesSnapshot.hasError) {
          return const Center(child: Text('Album laden mislukt.'));
        }
        if (!beersSnapshot.hasData || !statusesSnapshot.hasData) {
          return const Center(child: CircularProgressIndicator(color: AlbumColors.blue));
        }
        final beers = beersSnapshot.data!;
        final statuses = statusesSnapshot.data!;
        final caughtCount = beers.where((b) => statuses[b.id]?.caught == true).length;

        return AnimatedBuilder(
          animation: viewModel,
          builder: (context, _) {
            final visible = viewModel.filter(beers, statuses);
            return Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                BeerHeader(
                  title: 'Mijn album',
                  color: AlbumColors.blue,
                  kicker: '$caughtCount van ${beers.length} gevangen',
                  trailing: IconButton(
                    tooltip: 'Scan een etiket',
                    onPressed: () => openArScan(context, beers: beers, statuses: statuses),
                    icon: const Icon(Icons.center_focus_strong, color: AlbumColors.white, size: 30),
                  ),
                ),
                _filters(beers),
                Expanded(
                  child: visible.isEmpty
                      ? Center(
                          child: Padding(
                            padding: const EdgeInsets.all(24),
                            child: Text(
                              beers.isEmpty
                                  ? 'Nog geen bieren in Firestore. Voer het seed-script uit (zie README).'
                                  : 'Geen bieren voor deze filters.',
                              textAlign: TextAlign.center,
                              style: AlbumText.body(15, color: AlbumColors.muted, weight: 500),
                            ),
                          ),
                        )
                      : GridView.builder(
                          padding: const EdgeInsets.fromLTRB(16, 12, 16, 24),
                          gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                            crossAxisCount: 3,
                            mainAxisSpacing: 16,
                            crossAxisSpacing: 12,
                            childAspectRatio: 0.66,
                          ),
                          itemCount: visible.length,
                          itemBuilder: (context, index) {
                            final beer = visible[index];
                            final number = albumNumber(beers.indexOf(beer));
                            final status = statuses[beer.id];
                            void open() => Navigator.of(context).push(
                              MaterialPageRoute(
                                builder: (_) => BeerDetailPage(beer: beer, number: number),
                              ),
                            );
                            if (status?.caught != true) {
                              return Padding(
                                padding: const EdgeInsets.all(2),
                                child: EmptySlot(
                                  number: number,
                                  style: beer.style,
                                  height: double.infinity,
                                  onTap: open,
                                ),
                              );
                            }
                            return Align(
                              alignment: Alignment.topCenter,
                              child: BeerCard(
                                beer: beer,
                                number: number,
                                favorite: status?.favorite == true,
                                rotation: rotations[index % rotations.length],
                                photoHeight: 100,
                                nameSize: 9,
                                onTap: open,
                              ),
                            );
                          },
                        ),
                ),
              ],
            );
          },
        );
      },
    ),
  );

  Widget _filters(List<Beer> beers) => Container(
    decoration: const BoxDecoration(
      border: Border(bottom: BorderSide(color: AlbumColors.ink, width: 2)),
    ),
    child: SingleChildScrollView(
      scrollDirection: Axis.horizontal,
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 12),
      child: Row(
        children: [
          _Chip(
            label: 'Gevangen',
            selected: viewModel.onlyCaught,
            onTap: () => viewModel.setOnlyCaught(!viewModel.onlyCaught),
          ),
          const SizedBox(width: 8),
          _Menu(
            label: viewModel.style ?? 'Stijl',
            selected: viewModel.style != null,
            all: 'Alle stijlen',
            options: viewModel.styles(beers),
            onSelected: viewModel.setStyle,
          ),
          const SizedBox(width: 8),
          _Menu(
            label: viewModel.brewery ?? 'Brouwerij',
            selected: viewModel.brewery != null,
            all: 'Alle brouwerijen',
            options: viewModel.breweries(beers),
            onSelected: viewModel.setBrewery,
          ),
          if (viewModel.hasFilters) ...[
            const SizedBox(width: 8),
            _Chip(label: 'Wis ✕', selected: false, onTap: viewModel.clearFilters),
          ],
        ],
      ),
    ),
  );
}

class _Chip extends StatelessWidget {
  const _Chip({required this.label, required this.selected, required this.onTap, this.trailing});
  final String label;
  final bool selected;
  final VoidCallback? onTap;
  final Widget? trailing;

  @override
  Widget build(BuildContext context) => Semantics(
    button: true,
    selected: selected,
    label: label,
    excludeSemantics: true,
    child: GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 7),
        decoration: stickerBox(
          color: selected ? AlbumColors.yellow : AlbumColors.white,
          shadow: selected ? 0 : 2,
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(label.toUpperCase(), style: AlbumText.title(12)),
            ?trailing,
          ],
        ),
      ),
    ),
  );
}

/// Chip die een lijstje opent (stijl of brouwerij).
class _Menu extends StatelessWidget {
  const _Menu({
    required this.label,
    required this.selected,
    required this.all,
    required this.options,
    required this.onSelected,
  });
  final String label;
  final bool selected;
  final String all;
  final List<String> options;
  final ValueChanged<String?> onSelected;

  @override
  Widget build(BuildContext context) => PopupMenuButton<String>(
    tooltip: label,
    color: AlbumColors.white,
    shape: const RoundedRectangleBorder(side: BorderSide(color: AlbumColors.ink, width: 2)),
    onSelected: (value) => onSelected(value.isEmpty ? null : value),
    itemBuilder: (_) => [
      PopupMenuItem(value: '', child: Text(all, style: AlbumText.body(14, weight: 700))),
      for (final option in options)
        PopupMenuItem(value: option, child: Text(option, style: AlbumText.body(14))),
    ],
    child: IgnorePointer(
      child: _Chip(
        label: label,
        selected: selected,
        onTap: () {},
        trailing: const Icon(Icons.arrow_drop_down, size: 18, color: AlbumColors.ink),
      ),
    ),
  );
}
