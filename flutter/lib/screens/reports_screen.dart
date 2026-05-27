import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/formatters.dart';
import '../models.dart';
import '../providers/session_provider.dart';
import '../widgets/common_widgets.dart';
import 'cari_detail_screen.dart';

class ReportsScreen extends StatefulWidget {
  const ReportsScreen({super.key});

  @override
  State<ReportsScreen> createState() => _ReportsScreenState();
}

class _ReportsScreenState extends State<ReportsScreen> {
  CategoryReportData? _data;
  String? _error;
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final result = await context.read<SessionProvider>().apiService.getCategoryReport();
      if (!mounted) {
        return;
      }
      setState(() => _data = result);
    } catch (error) {
      if (!mounted) {
        return;
      }
      setState(() => _error = error.toString());
    } finally {
      if (mounted) {
        setState(() => _loading = false);
      }
    }
  }

  Future<void> _openCari(int id) async {
    await Navigator.of(context).push(
      MaterialPageRoute(builder: (_) => CariDetailScreen(cariId: id)),
    );
    _load();
  }

  @override
  Widget build(BuildContext context) {
    if (_loading && _data == null) {
      return const Center(child: CircularProgressIndicator());
    }

    if (_error != null && _data == null) {
      return ErrorStateView(message: _error!, onRetry: _load);
    }

    final data = _data;
    if (data == null) {
      return const EmptyStateView(title: 'Rapor verisi bulunamadi.');
    }

    return RefreshIndicator(
      onRefresh: _load,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          GridView.count(
            shrinkWrap: true,
            physics: const NeverScrollableScrollPhysics(),
            crossAxisCount: 2,
            crossAxisSpacing: 12,
            mainAxisSpacing: 12,
            childAspectRatio: 1.25,
            children: [
              MetricCard(
                label: 'Toplam Cari',
                value: '${data.toplamCariSayisi}',
                icon: Icons.groups_rounded,
                tint: const Color(0xFF2F7D6D),
              ),
              MetricCard(
                label: 'Toplam Borc',
                value: AppFormatters.money(data.toplamBorc),
                icon: Icons.trending_up_rounded,
                tint: const Color(0xFFC15D4A),
              ),
              MetricCard(
                label: 'Toplam Alacak',
                value: AppFormatters.money(data.toplamAlacak),
                icon: Icons.trending_down_rounded,
                tint: const Color(0xFF2E8B57),
              ),
              MetricCard(
                label: 'Net Bakiye',
                value: AppFormatters.money(data.netBakiye.abs()),
                icon: Icons.balance_rounded,
                tint: AppFormatters.balanceColor(data.netBakiye),
              ),
            ],
          ),
          const SizedBox(height: 16),
          ...data.kategoriler.map((group) {
            return Padding(
              padding: const EdgeInsets.only(bottom: 14),
              child: SectionCard(
                title: group.kategori,
                trailing: Chip(label: Text('${group.cariSayisi} cari')),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Wrap(
                      spacing: 10,
                      runSpacing: 10,
                      children: [
                        Chip(label: Text('Borc ${AppFormatters.money(group.toplamBorc)}')),
                        Chip(label: Text('Alacak ${AppFormatters.money(group.toplamAlacak)}')),
                        Chip(label: Text('Net ${AppFormatters.money(group.netBakiye.abs())}')),
                      ],
                    ),
                    const SizedBox(height: 12),
                    if (group.cariler.isEmpty)
                      const EmptyStateView(title: 'Bu kategoride cari yok.')
                    else
                      ...group.cariler.map((item) {
                        return ListTile(
                          contentPadding: EdgeInsets.zero,
                          onTap: () => _openCari(item.id),
                          title: Text(item.ad),
                          subtitle: Text(
                            '${item.telefon ?? '-'}\n${item.adres ?? 'Adres yok'}',
                          ),
                          isThreeLine: true,
                          trailing: Text(
                            AppFormatters.money(item.bakiye.abs()),
                            style: TextStyle(
                              fontWeight: FontWeight.w800,
                              color: AppFormatters.balanceColor(item.bakiye),
                            ),
                          ),
                        );
                      }),
                  ],
                ),
              ),
            );
          }),
        ],
      ),
    );
  }
}
