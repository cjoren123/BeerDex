import 'package:flutter/material.dart';
import '../models/app_user.dart';
import '../models/beer.dart';
import '../models/beer_status.dart';
import '../models/scan.dart';
import '../repositories/beer_repository.dart';
import '../repositories/beer_status_repository.dart';
import '../repositories/scan_repository.dart';
import '../repositories/user_repository.dart';
import '../widgets/album_button.dart';
import '../widgets/album_style.dart';
import '../widgets/beer_card.dart';
import '../widgets/beer_header.dart';
import '../widgets/date_label.dart';
import '../widgets/num_badge.dart';
import 'ar_scan.dart';
import 'beer_detail.dart';

/// Home: voortgang in het album, grote scanknop, bier van de dag en recent gescand.
class HomePage extends StatefulWidget {
  const HomePage({
    super.key,
    this.onOpenCollection,
    this.beers,
    this.statuses,
    this.scans,
    this.user,
  });
  final VoidCallback? onOpenCollection;

  // Optioneel: data meegeven (screenshot-tests). Anders komt alles uit de repositories.
  final Stream<List<Beer>>? beers;
  final Stream<Map<String, BeerStatus>>? statuses;
  final Stream<List<Scan>>? scans;
  final Stream<AppUser?>? user;

  @override
  State<HomePage> createState() => _HomePageState();
}

class _HomePageState extends State<HomePage> {
  late final Stream<List<Beer>> beersStream =
      widget.beers ?? BeerRepository().watchBeers();
  late final Stream<Map<String, BeerStatus>> statusesStream =
      widget.statuses ?? BeerStatusRepository().watchStatuses();
  late final Stream<List<Scan>> scansStream =
      widget.scans ?? ScanRepository().watchRecentScans(limit: 5);
  late final Stream<AppUser?> userStream =
      widget.user ?? UserRepository().watchMyProfile();

  void _openDetail(Beer beer, int index) {
    Navigator.of(context).push(
      MaterialPageRoute(
        builder: (_) => BeerDetailPage(beer: beer, number: albumNumber(index)),
      ),
    );
  }

  @override
  Widget build(BuildContext context) => StreamBuilder<List<Beer>>(
    stream: beersStream,
    builder: (context, beersSnapshot) => StreamBuilder<Map<String, BeerStatus>>(
      stream: statusesStream,
      builder: (context, statusesSnapshot) {
        if (beersSnapshot.hasError || statusesSnapshot.hasError) {
          return const _Message('Bieren laden mislukt.');
        }
        if (!beersSnapshot.hasData || !statusesSnapshot.hasData) {
          return const Center(child: CircularProgressIndicator(color: AlbumColors.red));
        }
        final beers = beersSnapshot.data!;
        final statuses = statusesSnapshot.data!;
        final caught = beers.where((b) => statuses[b.id]?.caught == true).length;
        // Elke dag een ander bier, voor iedereen hetzelfde.
        final dayOfYear = DateTime.now().difference(DateTime(DateTime.now().year)).inDays;
        final dayIndex = beers.isEmpty ? -1 : dayOfYear % beers.length;
        void openScanner() => openArScan(context, beers: beers, statuses: statuses);

        return ListView(
          padding: EdgeInsets.zero,
          children: [
            StreamBuilder<AppUser?>(
              stream: userStream,
              builder: (context, snapshot) => BeerHeader(
                title: 'BeerDex',
                kicker: snapshot.data == null ? 'Welkom' : 'Hoi ${snapshot.data!.username}',
                trailing: const Padding(
                  padding: EdgeInsets.only(bottom: 6),
                  child: TiltedTag(text: 'Album 2026'),
                ),
              ),
            ),
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 20, 20, 0),
              child: _Progress(
                caught: caught,
                total: beers.length,
                onTap: widget.onOpenCollection,
              ),
            ),
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 20, 24, 0),
              child: AlbumButton(
                label: 'Scan & vang',
                icon: Icons.center_focus_strong,
                fontSize: 20,
                onPressed: openScanner,
              ),
            ),
            if (dayIndex >= 0)
              Padding(
                padding: const EdgeInsets.fromLTRB(20, 28, 20, 0),
                child: _BeerOfTheDay(
                  beer: beers[dayIndex],
                  number: albumNumber(dayIndex),
                  onTap: () => _openDetail(beers[dayIndex], dayIndex),
                ),
              ),
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 28, 20, 10),
              child: Text('RECENT GESCAND', style: AlbumText.title(16)),
            ),
            StreamBuilder<List<Scan>>(
              stream: scansStream,
              builder: (context, snapshot) {
                if (snapshot.hasError) return const _Message('Scans laden mislukt.');
                final scans = snapshot.data ?? [];
                if (scans.isEmpty) {
                  return const _Message('Nog niets gescand. Richt je camera op een etiket!');
                }
                return SizedBox(
                  height: 190,
                  child: ListView(
                    scrollDirection: Axis.horizontal,
                    padding: const EdgeInsets.fromLTRB(20, 4, 20, 8),
                    children: [
                      for (final (i, scan) in scans.indexed)
                        for (final index in [beers.indexWhere((b) => b.id == scan.beerId)])
                          if (index >= 0)
                            Padding(
                              padding: const EdgeInsets.only(right: 14),
                              child: SizedBox(
                                width: 112,
                                child: Column(
                                  children: [
                                    BeerCard(
                                      beer: beers[index],
                                      number: albumNumber(index),
                                      rotation: i.isEven ? -2 : 1.5,
                                      photoHeight: 92,
                                      nameSize: 9,
                                      favorite: statuses[beers[index].id]?.favorite == true,
                                      onTap: () => _openDetail(beers[index], index),
                                    ),
                                    const SizedBox(height: 8),
                                    if (scan.scannedAt != null)
                                      Text(
                                        formatDate(scan.scannedAt!),
                                        style: AlbumText.body(11, color: AlbumColors.muted, weight: 600),
                                      ),
                                  ],
                                ),
                              ),
                            ),
                    ],
                  ),
                );
              },
            ),
            const SizedBox(height: 24),
          ],
        );
      },
    ),
  );
}

/// "07 / 27" met een balk van 27 vakjes, zoals stickers in een album.
class _Progress extends StatelessWidget {
  const _Progress({required this.caught, required this.total, this.onTap});
  final int caught;
  final int total;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    String two(int v) => v.toString().padLeft(2, '0');
    return Semantics(
      button: onTap != null,
      label: '$caught van $total bieren gevangen. Open het album.',
      excludeSemantics: true,
      child: GestureDetector(
        onTap: onTap,
        child: Container(
          padding: const EdgeInsets.all(16),
          decoration: stickerBox(shadow: 4),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('JOUW ALBUM', style: AlbumText.kicker()),
              Row(
                crossAxisAlignment: CrossAxisAlignment.end,
                children: [
                  Text(two(caught), style: AlbumText.number(64, color: AlbumColors.red)),
                  Padding(
                    padding: const EdgeInsets.only(bottom: 6, left: 6),
                    child: Text('/ ${two(total)}', style: AlbumText.number(34)),
                  ),
                  const Spacer(),
                  Padding(
                    padding: const EdgeInsets.only(bottom: 10),
                    child: Text('GEVANGEN', style: AlbumText.title(13)),
                  ),
                ],
              ),
              const SizedBox(height: 8),
              Row(
                children: [
                  for (var i = 0; i < total; i++)
                    Expanded(
                      child: Container(
                        height: 14,
                        margin: EdgeInsets.only(right: i == total - 1 ? 0 : 2),
                        color: i < caught ? AlbumColors.red : AlbumColors.paperDark,
                      ),
                    ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _BeerOfTheDay extends StatelessWidget {
  const _BeerOfTheDay({required this.beer, required this.number, required this.onTap});
  final Beer beer;
  final String number;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Row(
    crossAxisAlignment: CrossAxisAlignment.start,
    children: [
      SizedBox(
        width: 130,
        child: BeerCard(
          beer: beer,
          number: number,
          rotation: -3,
          photoHeight: 120,
          onTap: onTap,
        ),
      ),
      const SizedBox(width: 18),
      Expanded(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const TiltedTag(text: 'Bier van de dag', angle: -2, color: AlbumColors.red),
            const SizedBox(height: 10),
            Text(beer.name.toUpperCase(), style: AlbumText.title(20)),
            const SizedBox(height: 4),
            Text(beer.breweryName, style: AlbumText.body(14, color: AlbumColors.muted, weight: 600)),
            const SizedBox(height: 8),
            Wrap(
              spacing: 6,
              runSpacing: 6,
              children: [
                NumBadge(text: beer.style.toUpperCase(), size: 15),
                NumBadge(text: '${beer.abv.toStringAsFixed(1)}%', size: 15),
              ],
            ),
            const SizedBox(height: 8),
            GestureDetector(
              onTap: onTap,
              child: Text(
                'BEKIJK →',
                style: AlbumText.title(13, color: AlbumColors.blue),
              ),
            ),
          ],
        ),
      ),
    ],
  );
}

class _Message extends StatelessWidget {
  const _Message(this.text);
  final String text;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.all(20),
    child: Text(text, style: AlbumText.body(15, color: AlbumColors.muted, weight: 500)),
  );
}
