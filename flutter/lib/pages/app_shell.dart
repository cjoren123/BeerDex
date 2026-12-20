import 'package:flutter/material.dart';
import '../widgets/beer_navigation.dart';
import 'collection.dart';
import 'home.dart';
import 'profile.dart';

/// Hoofdscherm na het aanmelden: drie tabs (Home, Album, Profiel).
/// De AR-scanner is geen tab, maar een aparte route (zoals de AR-route in workshop 3).
class AppShell extends StatefulWidget {
  const AppShell({super.key});

  @override
  State<AppShell> createState() => _AppShellState();
}

class _AppShellState extends State<AppShell> {
  int selectedIndex = 0;

  @override
  Widget build(BuildContext context) => Scaffold(
    // Geen SafeArea bovenaan: de gekleurde kopbalk loopt door tot onder de statusbalk.
    body: IndexedStack(
      index: selectedIndex,
      children: [
        HomePage(onOpenCollection: () => setState(() => selectedIndex = 1)),
        const CollectionPage(),
        const ProfilePage(),
      ],
    ),
    bottomNavigationBar: BeerNavigation(
      selectedIndex: selectedIndex,
      onSelected: (index) => setState(() => selectedIndex = index),
    ),
  );
}
