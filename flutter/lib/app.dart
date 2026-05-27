import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import 'core/app_theme.dart';
import 'providers/session_provider.dart';
import 'screens/app_shell.dart';
import 'screens/login_screen.dart';
import 'services/mobile_api_service.dart';

class CariTakipApp extends StatelessWidget {
  const CariTakipApp({
    super.key,
    required this.apiService,
  });

  final MobileApiService apiService;

  @override
  Widget build(BuildContext context) {
    return ChangeNotifierProvider<SessionProvider>(
      create: (_) => SessionProvider(apiService)..bootstrap(),
      child: MaterialApp(
        debugShowCheckedModeBanner: false,
        title: 'Cari Takip',
        theme: AppTheme.lightTheme,
        home: Consumer<SessionProvider>(
          builder: (context, session, _) {
            if (!session.isReady) {
              return const Scaffold(
                body: Center(child: CircularProgressIndicator()),
              );
            }

            if (session.currentUser == null) {
              return const LoginScreen();
            }

            return const AppShell();
          },
        ),
      ),
    );
  }
}
