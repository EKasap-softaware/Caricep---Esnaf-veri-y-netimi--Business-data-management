import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/formatters.dart';
import '../models.dart';
import '../providers/session_provider.dart';
import '../widgets/common_widgets.dart';
import 'cari_detail_screen.dart';

class DashboardScreen extends StatefulWidget {
  const DashboardScreen({super.key});

  @override
  State<DashboardScreen> createState() => _DashboardScreenState();
}

class _DashboardScreenState extends State<DashboardScreen> {
  DashboardData? _data;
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
      final api = context.read<SessionProvider>().apiService;
      final result = await api.getDashboard();
      if (!mounted) {
        return;
      }
      setState(() {
        _data = result;
      });
    } catch (error) {
      if (!mounted) {
        return;
      }
      setState(() {
        _error = error.toString();
      });
    } finally {
      if (mounted) {
        setState(() {
          _loading = false;
        });
      }
    }
  }

  Future<void> _openCari(int cariId) async {
    await Navigator.of(context).push(
      MaterialPageRoute(
        builder: (_) => CariDetailScreen(cariId: cariId),
      ),
    );
    _load();
  }

  @override
  Widget build(BuildContext context) {
    if (_loading && _data == null) {
      return const Center(child: CircularProgressIndicator());
    }

    if (_error != null && _data == null) {
      return ErrorStateView(
        message: _error!,
        onRetry: _load,
      );
    }

    final data = _data;
    if (data == null) {
      return const EmptyStateView(title: 'Veri bulunamadi.');
    }

    return RefreshIndicator(
      onRefresh: _load,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          GridView.count(
            shrinkWrap: true,
            crossAxisCount: 2,
            crossAxisSpacing: 12,
            mainAxisSpacing: 12,
            physics: const NeverScrollableScrollPhysics(),
            childAspectRatio: 1.25,
            children: [
              MetricCard(
                label: 'Bireysel Alacak',
                value: AppFormatters.money(data.bireyselAlacak),
                icon: Icons.person_outline_rounded,
                tint: const Color(0xFF5B7FA3),
              ),
              MetricCard(
                label: 'Kurumsal Alacak',
                value: AppFormatters.money(data.kurumsalAlacak),
                icon: Icons.apartment_rounded,
                tint: const Color(0xFF3F6B8C),
              ),
              MetricCard(
                label: 'Tedarikci Borc',
                value: AppFormatters.money(data.tedarikciBorc),
                icon: Icons.local_shipping_outlined,
                tint: const Color(0xFFB6853A),
              ),
              MetricCard(
                label: 'Toplam Cari',
                value: '${data.toplamCari}',
                icon: Icons.groups_2_outlined,
                tint: const Color(0xFF2F7D6D),
              ),
            ],
          ),
          const SizedBox(height: 12),
          Row(
            children: [
              Expanded(
                child: MetricCard(
                  label: 'Toplam Alacak',
                  value: AppFormatters.money(data.toplamAlacak),
                  icon: Icons.savings_outlined,
                  tint: const Color(0xFF2E8B57),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: MetricCard(
                  label: 'Net Durum',
                  value: AppFormatters.money(data.netDurum.abs()),
                  icon: Icons.analytics_outlined,
                  tint: AppFormatters.balanceColor(data.netDurum),
                ),
              ),
            ],
          ),
          if (data.yaklasanOdemeler.isNotEmpty) ...[
            const SizedBox(height: 16),
            SectionCard(
              title: 'Yaklasan Odemeler',
              child: SizedBox(
                height: 118,
                child: ListView.separated(
                  scrollDirection: Axis.horizontal,
                  itemBuilder: (context, index) {
                    final item = data.yaklasanOdemeler[index];
                    return InkWell(
                      onTap: () => _openCari(item.cariId),
                      borderRadius: BorderRadius.circular(8),
                      child: Container(
                        width: 220,
                        padding: const EdgeInsets.all(14),
                        decoration: BoxDecoration(
                          color: const Color(0xFFFFF7EA),
                          borderRadius: BorderRadius.circular(8),
                          border: Border.all(color: const Color(0xFFF4D49D)),
                        ),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            Text(
                              item.cariAd,
                              style: Theme.of(context).textTheme.titleSmall?.copyWith(
                                    fontWeight: FontWeight.w800,
                                  ),
                            ),
                            Text(
                              item.detail,
                              maxLines: 2,
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(color: Color(0xFF6B7177)),
                            ),
                            Row(
                              children: [
                                Expanded(
                                  child: Text(
                                    AppFormatters.date(item.date),
                                    style: const TextStyle(fontWeight: FontWeight.w700),
                                  ),
                                ),
                                Text(
                                  AppFormatters.money(item.amount),
                                  style: const TextStyle(
                                    fontWeight: FontWeight.w800,
                                    color: Color(0xFFB6853A),
                                  ),
                                ),
                              ],
                            ),
                          ],
                        ),
                      ),
                    );
                  },
                  separatorBuilder: (_, __) => const SizedBox(width: 10),
                  itemCount: data.yaklasanOdemeler.length,
                ),
              ),
            ),
          ],
          const SizedBox(height: 16),
          SectionCard(
            title: 'Son Finans Hareketleri',
            child: data.sonIslemler.isEmpty
                ? const EmptyStateView(title: 'Hareket bulunmuyor.')
                : Column(
                    children: data.sonIslemler.map((item) {
                      return ListTile(
                        contentPadding: EdgeInsets.zero,
                        onTap: () => _openCari(item.cariId),
                        leading: CircleAvatar(
                          backgroundColor: _typeTint(item.islemTuru).withOpacity(0.12),
                          child: Icon(
                            _typeIcon(item.islemTuru),
                            color: _typeTint(item.islemTuru),
                            size: 20,
                          ),
                        ),
                        title: Text(item.cariAd),
                        subtitle: Text(
                          '${item.islemTuru} • ${item.displayText}\n${AppFormatters.date(item.tarih)}',
                        ),
                        isThreeLine: true,
                        trailing: Text(
                          AppFormatters.money(item.tutar),
                          style: const TextStyle(fontWeight: FontWeight.w800),
                        ),
                      );
                    }).toList(),
                  ),
          ),
          const SizedBox(height: 16),
          SectionCard(
            title: 'Son CRUD Islemleri',
            child: data.sonCrudIslemleri.isEmpty
                ? const EmptyStateView(title: 'Kayit bulunmuyor.')
                : Column(
                    children: data.sonCrudIslemleri.map((item) {
                      return ListTile(
                        contentPadding: EdgeInsets.zero,
                        leading: CircleAvatar(
                          backgroundColor: _crudTint(item.actionType).withOpacity(0.12),
                          child: Icon(
                            _crudIcon(item.actionType),
                            color: _crudTint(item.actionType),
                            size: 20,
                          ),
                        ),
                        title: Text(item.entityName),
                        subtitle: Text(
                          '${item.description}\n${AppFormatters.dateTime(item.createdAt)}',
                        ),
                        isThreeLine: true,
                        trailing: Text(item.userName ?? '-'),
                      );
                    }).toList(),
                  ),
          ),
        ],
      ),
    );
  }

  IconData _typeIcon(String type) {
    switch (type) {
      case 'Satis':
        return Icons.sell_outlined;
      case 'Alis':
        return Icons.inventory_2_outlined;
      case 'Tahsilat':
        return Icons.payments_outlined;
      case 'Odeme':
        return Icons.call_made_rounded;
      default:
        return Icons.receipt_long_outlined;
    }
  }

  Color _typeTint(String type) {
    switch (type) {
      case 'Satis':
        return const Color(0xFFC15D4A);
      case 'Alis':
        return const Color(0xFF4F7AA0);
      case 'Tahsilat':
        return const Color(0xFF2E8B57);
      case 'Odeme':
        return const Color(0xFFB6853A);
      default:
        return const Color(0xFF66737F);
    }
  }

  IconData _crudIcon(String type) {
    switch (type) {
      case 'Create':
        return Icons.add_circle_outline_rounded;
      case 'Update':
        return Icons.edit_outlined;
      case 'Delete':
        return Icons.delete_outline_rounded;
      default:
        return Icons.change_circle_outlined;
    }
  }

  Color _crudTint(String type) {
    switch (type) {
      case 'Create':
        return const Color(0xFF2E8B57);
      case 'Update':
        return const Color(0xFF4F7AA0);
      case 'Delete':
        return const Color(0xFFC15D4A);
      default:
        return const Color(0xFF66737F);
    }
  }
}
