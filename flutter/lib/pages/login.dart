import 'package:firebase_auth/firebase_auth.dart';
import 'package:flutter/material.dart';
import '../models/app_user.dart';
import '../repositories/user_repository.dart';
import '../services/auth_service.dart';
import '../widgets/album_button.dart';
import '../widgets/album_style.dart';
import '../widgets/beer_header.dart';
import '../widgets/date_label.dart';

class LoginPage extends StatefulWidget {
  const LoginPage({super.key});

  @override
  State<LoginPage> createState() => _LoginPageState();
}

class _LoginPageState extends State<LoginPage> {
  final formKey = GlobalKey<FormState>();
  final usernameController = TextEditingController();
  final emailController = TextEditingController();
  final passwordController = TextEditingController();
  final birthDateController = TextEditingController();
  late final authService = AuthService();
  late final userRepository = UserRepository();
  DateTime? birthDate;
  bool isRegistering = false;
  bool isLoading = false;
  String? errorMessage;

  @override
  void dispose() {
    usernameController.dispose();
    emailController.dispose();
    passwordController.dispose();
    birthDateController.dispose();
    super.dispose();
  }

  Future<void> _pickBirthDate() async {
    final today = DateTime.now();
    final picked = await showDatePicker(
      context: context,
      initialDate: birthDate ?? DateTime(today.year - 20, today.month, today.day),
      firstDate: DateTime(today.year - 120),
      lastDate: today,
      helpText: 'Kies je geboortedatum',
    );
    if (picked == null) return;
    setState(() {
      birthDate = picked;
      birthDateController.text = formatDate(picked);
    });
  }

  Future<void> _submit() async {
    if (isLoading || !formKey.currentState!.validate()) return;
    setState(() {
      isLoading = true;
      errorMessage = null;
    });
    try {
      final email = emailController.text.trim();
      final password = passwordController.text;
      if (isRegistering) {
        final user = await authService.register(
          email: email,
          password: password,
        );
        await userRepository.createProfile(
          AppUser(
            id: user.uid,
            username: usernameController.text.trim(),
            email: email,
            birthDate: birthDate!,
          ),
        );
      } else {
        await authService.signIn(email: email, password: password);
      }
    } on FirebaseAuthException catch (e) {
      if (mounted) {
        setState(() => errorMessage = e.message ?? 'Er ging iets mis.');
      }
    } catch (_) {
      if (mounted) {
        setState(() => errorMessage = 'Profiel opslaan mislukt. Probeer opnieuw.');
      }
    } finally {
      if (mounted) setState(() => isLoading = false);
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    body: SafeArea(
      child: Center(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(24),
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 400),
            child: Form(
              key: formKey,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Container(
                    height: 170,
                    decoration: stickerBox(border: 3, shadow: 5),
                    child: Image.asset(
                      'assets/photos/cafe.png',
                      fit: BoxFit.cover,
                      errorBuilder: (_, _, _) => const ColoredBox(color: AlbumColors.red),
                    ),
                  ),
                  const SizedBox(height: 22),
                  Row(
                    crossAxisAlignment: CrossAxisAlignment.end,
                    children: [
                      // Kleiner als het niet past (klein scherm of grote letters op de gsm)
                      Flexible(
                        child: FittedBox(
                          fit: BoxFit.scaleDown,
                          child: Text('BEERDEX', style: AlbumText.title(44)),
                        ),
                      ),
                      const SizedBox(width: 10),
                      const Padding(
                        padding: EdgeInsets.only(bottom: 10),
                        child: TiltedTag(text: '16+', angle: 6, color: AlbumColors.red),
                      ),
                    ],
                  ),
                  const SizedBox(height: 6),
                  Text(
                    isRegistering
                        ? 'Maak een account en begin je album.'
                        : 'Scan het etiket, vang het bier, vul je album.',
                    style: AlbumText.body(16, weight: 500),
                  ),
                  const SizedBox(height: 22),
                  if (isRegistering) ...[
                    TextFormField(
                      controller: usernameController,
                      enabled: !isLoading,
                      decoration: const InputDecoration(
                        labelText: 'Gebruikersnaam',
                      ),
                      validator: (value) {
                        final name = value?.trim() ?? '';
                        if (name.length < 2 || name.length > 30) {
                          return 'Gebruik 2 tot 30 tekens.';
                        }
                        return null;
                      },
                    ),
                    const SizedBox(height: 16),
                  ],
                  TextFormField(
                    controller: emailController,
                    enabled: !isLoading,
                    keyboardType: TextInputType.emailAddress,
                    autocorrect: false,
                    decoration: const InputDecoration(labelText: 'E-mail'),
                    validator: (value) {
                      final email = value?.trim() ?? '';
                      if (!RegExp(r'^[^\s@]+@[^\s@]+\.[^\s@]+$').hasMatch(email)) {
                        return 'Vul een geldig e-mailadres in.';
                      }
                      return null;
                    },
                  ),
                  const SizedBox(height: 16),
                  TextFormField(
                    controller: passwordController,
                    enabled: !isLoading,
                    obscureText: true,
                    autocorrect: false,
                    enableSuggestions: false,
                    decoration: const InputDecoration(labelText: 'Wachtwoord'),
                    validator: (value) => (value ?? '').length < 6
                        ? 'Gebruik minstens zes tekens.'
                        : null,
                  ),
                  if (isRegistering) ...[
                    const SizedBox(height: 16),
                    TextFormField(
                      controller: birthDateController,
                      enabled: !isLoading,
                      readOnly: true,
                      onTap: _pickBirthDate,
                      decoration: const InputDecoration(
                        labelText: 'Geboortedatum',
                        helperText: 'BeerDex is voor 16+.',
                        suffixIcon: Icon(Icons.calendar_today_outlined),
                      ),
                      validator: (_) {
                        if (birthDate == null) return 'Kies je geboortedatum.';
                        final age = AppUser.ageOn(birthDate!, DateTime.now());
                        if (age < AppUser.minimumAge) {
                          return 'Je moet minstens ${AppUser.minimumAge} jaar zijn.';
                        }
                        return null;
                      },
                    ),
                  ],
                  if (errorMessage != null) ...[
                    const SizedBox(height: 16),
                    Container(
                      padding: const EdgeInsets.all(10),
                      decoration: stickerBox(color: const Color(0xFFF6D5CF), shadow: 0),
                      child: Text(errorMessage!, style: AlbumText.body(14, weight: 600)),
                    ),
                  ],
                  const SizedBox(height: 24),
                  AlbumButton(
                    onPressed: isLoading ? null : _submit,
                    label: isLoading
                        ? 'Even wachten...'
                        : isRegistering ? 'Registreren' : 'Aanmelden',
                  ),
                  const SizedBox(height: 8),
                  TextButton(
                    onPressed: isLoading
                        ? null
                        : () => setState(() {
                            isRegistering = !isRegistering;
                            errorMessage = null;
                          }),
                    child: Text(
                      isRegistering
                          ? 'Al een account? Meld je aan'
                          : 'Nog geen account? Registreer',
                      style: AlbumText.body(15, color: AlbumColors.blue, weight: 700),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    ),
  );
}
