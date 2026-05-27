import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../providers/session_provider.dart';
import 'cari_list_screen.dart';
import 'dashboard_screen.dart';
import 'expenses_screen.dart';
import 'payment_calendar_screen.dart';
import 'profile_screen.dart';
import 'reports_screen.dart';
import 'users_screen.dart';

class AppShell extends StatefulWidget {
  const AppShell({super.key});

  @override
  State<AppShell> createState() => _AppShellState();
}

class _AppShellState extends State<AppShell> {
  int _currentIndex = 0;

  static const _titles = [
    'Genel Bakis',
    'Cariler',
    'Odeme Takvimi',
    'Raporlar',
    'Daha Fazla',
  ];

  @override
  Widget build(BuildContext context) {
    final session = context.watch<SessionProvider>();

    final pages = [
      const DashboardScreen(),
      const CariListScreen(),
      const PaymentCalendarScreen(),
      const ReportsScreen(),
      _MorePage(isAdmin: session.currentUser?.isAdmin == true),
    ];

    return Scaffold(
      appBar: AppBar(
        title: Text(_titles[_currentIndex]),
      ),
      body: SafeArea(
        child: IndexedStack(
          index: _currentIndex,
          children: pages,
        ),
      ),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _currentIndex,
        onDestinationSelected: (value) => setState(() => _currentIndex = value),
        destinations: const [
          NavigationDestination(
            icon: Icon(Icons.grid_view_rounded),
            label: 'Genel',
          ),
          NavigationDestination(
            icon: Icon(Icons.groups_2_outlined),
            label: 'Cariler',
          ),
          NavigationDestination(
            icon: Icon(Icons.calendar_month_outlined),
            label: 'Takvim',
          ),
          NavigationDestination(
            icon: Icon(Icons.bar_chart_rounded),
            label: 'Raporlar',
          ),
          NavigationDestination(
            icon: Icon(Icons.widgets_outlined),
            label: 'Diger',
          ),
        ],
      ),
    );
  }
}

class _MorePage extends StatelessWidget {
  const _MorePage({required this.isAdmin});

  final bool isAdmin;

  @override
  Widget build(BuildContext context) {
    final user = context.watch<SessionProvider>().currentUser;

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        Card(
          child: ListTile(
            leading: const CircleAvatar(
              child: Icon(Icons.person_rounded),
            ),
            title: Text(user?.username ?? 'Kullanici'),
            subtitle: Text(user?.role ?? 'Rol yok'),
          ),
        ),
        const SizedBox(height: 10),
        Card(
          child: Column(
            children: [
              ListTile(
                leading: const Icon(Icons.receipt_long_rounded),
                title: const Text('Giderler'),
                trailing: const Icon(Icons.chevron_right_rounded),
                onTap: () {
                  Navigator.of(context).push(
                    MaterialPageRoute(builder: (_) => const ExpensesScreen()),
                  );
                },
              ),
              if (isAdmin) const Divider(height: 1),
              if (isAdmin)
                ListTile(
                  leading: const Icon(Icons.admin_panel_settings_outlined),
                  title: const Text('Kullanici Yonetimi'),
                  trailing: const Icon(Icons.chevron_right_rounded),
                  onTap: () {
                    Navigator.of(context).push(
                      MaterialPageRoute(builder: (_) => const UsersScreen()),
                    );
                  },
                ),
              const Divider(height: 1),
              ListTile(
                leading: const Icon(Icons.settings_outlined),
                title: const Text('Profil ve Baglanti'),
                trailing: const Icon(Icons.chevron_right_rounded),
                onTap: () {
                  Navigator.of(context).push(
                    MaterialPageRoute(builder: (_) => const ProfileScreen()),
                  );
                },
              ),
            ],
          ),
        ),
      ],
    );
  }
}
