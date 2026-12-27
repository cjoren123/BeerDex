import 'package:flutter/material.dart';
import '../models/app_user.dart';
import '../models/beer.dart';
import '../models/beer_status.dart';
import '../repositories/beer_repository.dart';
import '../repositories/beer_status_repository.dart';
import '../repositories/scan_repository.dart';
import '../repositories/user_repository.dart';
import '../services/auth_service.dart';
import '../widgets/album_button.dart';
import '../widgets/album_style.dart';
import '../widgets/beer_card.dart';
import '../widgets/beer_header.dart';
import '../widgets/num_badge.dart';
import '../widgets/rating_stars.dart';
import 'beer_detail.dart';

/// Profiel: favorieten, eigen scores en statistieken. Uitloggen.
class ProfilePage extends StatefulWidget {
  const ProfilePage({
    super.key,
    this.user,
    this.beers,
    this.statuses,
    this.scanCount,
  });

  // Optioneel: data meegeven (screenshot-tests). Anders komt alles uit de repositories.
  final Stream<AppUser?>? user;
  final Stream<List<Beer>>? beers;
  final Stream<Map<String, BeerStatus>>? statuses;
  final Stream<int>? scanCount;

  @override
  State<ProfilePage> createState() => _ProfilePageState();
}

class _ProfilePageState extends State<ProfilePage> {
  late final authService = AuthService();
  late final Stream<AppUser?> userStream =
      widget.user ?? UserRepository().watchMyProfile();
  late final Stream<List<Beer>> beersStream =
      widget.beers ?? BeerRepository().watchBeers();
  late final Stream<Map<String, BeerStatus>> statusesStream =
      widget.statuses ?? BeerStatusRepository().watchStatuses();
  late final Stream<int> scanCountStream =
      widget.scanCount ?? ScanRepository().watchScanCount();
  bool isSigningOut = false;

  Future<void> _signOut() async {
    if (isSigningOut) return;
    setState(() => isSigningOut = true);
    try {
      await authService.signOut();
    } catch (_) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Uitloggen mislukt. Probeer opnieuw.')),
        );
      }
    } finally {
      if (mounted) setState(() => isSigningOut = false);
    }
  }

  void _openDetail(Beer beer, String number) {
    Navigator.of(context).push(
      MaterialPageRoute(builder: (_) => BeerDetailPage(beer: beer, number: number)),
    );
  }

  @override
  Widget build(BuildContext context) => StreamBuilder<List<Beer>>(
    stream: beersStream,
    builder: (context, beersSnapshot) => StreamBuilder<Map<String, BeerStatus>>(
      stream: statusesStream,
      builder: (context, statusesSnapshot) {
        if (beersSnapshot.hasError || statusesSnapshot.hasError) {
          return const Center(child: Text('Profiel laden mislukt.'));
        }
        if (!beersSnapshot.hasData || !statusesSnapshot.hasData) {
          return const Center(child: CircularProgressIndicator());
        }
        final beers = beersSnapshot.data!;
        final statuses = statusesSnapshot.data!;
        BeerStatus statusOf(Beer beer) =>
            statuses[beer.id] ?? BeerStatus(beerId: beer.id);
        final caught = beers.where((b) => statusOf(b).caught).toList();
        final favorites = beers.where((b) => statusOf(b).favorite).toList();
        final rated = beers.where((b) => statusOf(b).rating > 0).toList()
          ..sort((a, b) => statusOf(b).rating.compareTo(statusOf(a).rating));
        final styles = caught.map((b) => b.style).toSet().length;

        String numberOf(Beer beer) => albumNumber(beers.indexOf(beer));

        return ListView(
          padding: EdgeInsets.zero,
          children: [
            StreamBuilder<AppUser?>(
              stream: userStream,
              builder: (context, snapshot) => BeerHeader(
                title: snapshot.data?.username ?? 'Profiel',
                color: AlbumColors.ink,
                kicker: snapshot.data?.email ?? 'Verzamelaar',
              ),
            ),
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 20, 20, 0),
              child: StreamBuilder<int>(
                stream: scanCountStream,
                builder: (context, snapshot) => GridView(
                  shrinkWrap: true,
                  physics: const NeverScrollableScrollPhysics(),
                  // De vakjes groeien mee als de gsm grote letters gebruikt
                  gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
                    crossAxisCount: 2,
                    mainAxisSpacing: 14,
                    crossAxisSpacing: 14,
                    mainAxisExtent: 30 + MediaQuery.textScalerOf(context).scale(56),
                  ),
                  children: [
                    _Stat(label: 'Gevangen', value: '${caught.length}/${beers.length}', color: AlbumColors.yellow),
                    _Stat(label: 'Stijlen', value: '$styles'),
                    _Stat(label: 'Favorieten', value: '${favorites.length}'),
                    _Stat(label: 'Scans', value: '${snapshot.data ?? 0}'),
                  ],
                ),
              ),
            ),
            _title('Favorieten'),
            if (favorites.isEmpty)
              _hint('Tik op het hartje (in AR of bij een bier) om een favoriet te bewaren.')
            else
              SizedBox(
                height: 170,
                child: ListView(
                  scrollDirection: Axis.horizontal,
                  padding: const EdgeInsets.fromLTRB(20, 4, 20, 8),
                  children: [
                    for (final (i, beer) in favorites.indexed)
                      Padding(
                        padding: const EdgeInsets.only(right: 14),
                        child: SizedBox(
                          width: 104,
                          child: Align(
                            alignment: Alignment.topCenter,
                            child: BeerCard(
                              beer: beer,
                              number: numberOf(beer),
                              favorite: true,
                              rotation: i.isEven ? 2 : -1.5,
                              photoHeight: 86,
                              nameSize: 9,
                              onTap: () => _openDetail(beer, numberOf(beer)),
                            ),
                          ),
                        ),
                      ),
                  ],
                ),
              ),
            _title('Mijn scores'),
            if (rated.isEmpty) _hint('Nog geen scores gegeven.'),
            for (final beer in rated)
              Padding(
                padding: const EdgeInsets.fromLTRB(20, 0, 20, 10),
                child: GestureDetector(
                  onTap: () => _openDetail(beer, numberOf(beer)),
                  child: Container(
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                    decoration: stickerBox(shadow: 2),
                    child: Row(
                      children: [
                        NumBadge(text: numberOf(beer), size: 16),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Text(
                            beer.name.toUpperCase(),
                            overflow: TextOverflow.ellipsis,
                            style: AlbumText.title(13),
                          ),
                        ),
                        RatingStars(rating: statusOf(beer).rating, size: 26),
                      ],
                    ),
                  ),
                ),
              ),
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 24, 24, 28),
              child: AlbumButton(
                label: isSigningOut ? 'Even wachten...' : 'Uitloggen',
                icon: Icons.logout,
                color: AlbumColors.white,
                onPressed: isSigningOut ? null : _signOut,
              ),
            ),
          ],
        );
      },
    ),
  );

  Widget _title(String text) => Padding(
    padding: const EdgeInsets.fromLTRB(20, 28, 20, 10),
    child: Text(text.toUpperCase(), style: AlbumText.title(16)),
  );

  Widget _hint(String text) => Padding(
    padding: const EdgeInsets.symmetric(horizontal: 20),
    child: Text(text, style: AlbumText.body(14, color: AlbumColors.muted, weight: 500)),
  );
}

class _Stat extends StatelessWidget {
  const _Stat({required this.label, required this.value, this.color = AlbumColors.white});
  final String label;
  final String value;
  final Color color;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.fromLTRB(14, 10, 14, 10),
    decoration: stickerBox(color: color, shadow: 3),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisAlignment: MainAxisAlignment.center,
      children: [
        Text(value, style: AlbumText.number(40)),
        Text(label.toUpperCase(), style: AlbumText.title(11)),
      ],
    ),
  );
}
