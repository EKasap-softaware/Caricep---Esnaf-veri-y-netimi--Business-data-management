import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../providers/session_provider.dart';

class ProfileScreen extends StatelessWidget {
  const ProfileScreen({super.key});

  Future<void> _changeBaseUrl(BuildContext context) async {
    final session = context.read<SessionProvider>();
    final controller = TextEditingController(text: session.baseUrl);

    final result = await showDialog<String>(
      context: context,
      builder: (context) {
        return AlertDialog(
          title: const Text('Sunucu adresi'),
          content: TextField(
            controller: controller,
            keyboardType: TextInputType.url,
            decoration: const InputDecoration(
              hintText: 'http://10.0.2.2:5282',
            ),
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.of(context).pop(),
              child: const Text('Vazgec'),
            ),
            FilledButton(
              onPressed: () => Navigator.of(context).pop(controller.text.trim()),
              child: const Text('Kaydet'),
            ),
          ],
        );
      },
    );

    if (result == null || result.isEmpty || !context.mounted) {
      return;
    }

    final ok = await session.updateBaseUrl(result);
    if (!context.mounted) {
      return;
    }

    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(ok ? 'Sunucu adresi guncellendi.' : (session.errorMessage ?? 'Guncellenemedi.')),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final session = context.watch<SessionProvider>();
    final user = session.currentUser;

    return Scaffold(
      appBar: AppBar(
        title: const Text('Profil ve Baglanti'),
      ),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            Card(
              child: Padding(
                padding: const EdgeInsets.all(20),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const CircleAvatar(
                      radius: 28,
                      child: Icon(Icons.person_rounded, size: 28),
                    ),
                    const SizedBox(height: 14),
                    Text(
                      user?.username ?? 'Kullanici',
                      style: Theme.of(context).textTheme.headlineSmall?.copyWith(
                            fontWeight: FontWeight.w800,
                          ),
                    ),
                    const SizedBox(height: 6),
                    Chip(label: Text(user?.role ?? 'Rol')),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),
            Card(
              child: Column(
                children: [
                  ListTile(
                    leading: const Icon(Icons.language_rounded),
                    title: const Text('Sunucu adresi'),
                    subtitle: Text(session.baseUrl),
                  ),
                  Padding(
                    padding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
                    child: Align(
                      alignment: Alignment.centerLeft,
                      child: FilledButton.tonalIcon(
                        onPressed: () => _changeBaseUrl(context),
                        icon: const Icon(Icons.edit_outlined),
                        label: const Text('Adresi duzenle'),
                      ),
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 12),
            FilledButton.icon(
              onPressed: session.isBusy
                  ? null
                  : () async {
                      await session.logout();
                    },
              icon: const Icon(Icons.logout_rounded),
              label: const Text('Cikis Yap'),
            ),
          ],
        ),
      ),
    );
  }
}
