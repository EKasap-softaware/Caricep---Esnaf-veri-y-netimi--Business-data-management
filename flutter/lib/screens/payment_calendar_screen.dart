import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/formatters.dart';
import '../models.dart';
import '../providers/session_provider.dart';
import '../widgets/common_widgets.dart';
import 'cari_detail_screen.dart';

class PaymentCalendarScreen extends StatefulWidget {
  const PaymentCalendarScreen({super.key});

  @override
  State<PaymentCalendarScreen> createState() => _PaymentCalendarScreenState();
}

class _PaymentCalendarScreenState extends State<PaymentCalendarScreen> {
  late DateTime _month;
  PaymentCalendarData? _data;
  String? _error;
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    final now = DateTime.now();
    _month = DateTime(now.year, now.month, 1);
    _load();
  }

  Future<void> _load() async {
    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final result = await context.read<SessionProvider>().apiService.getPaymentCalendar(
            year: _month.year,
            month: _month.month,
          );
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

  Future<void> _changeMonth(int delta) async {
    setState(() => _month = DateTime(_month.year, _month.month + delta, 1));
    _load();
  }

  Future<void> _openCari(int cariId) async {
    await Navigator.of(context).push(
      MaterialPageRoute(builder: (_) => CariDetailScreen(cariId: cariId)),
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
      return const EmptyStateView(title: 'Takvim verisi bulunamadi.');
    }

    final firstDay = DateTime(data.year, data.month, 1);
    final startOffset = firstDay.weekday - 1;
    final daysInMonth = DateTime(data.year, data.month + 1, 0).day;
    final totalCells = ((startOffset + daysInMonth + 6) ~/ 7) * 7;
    final eventMap = <String, List<PaymentEvent>>{};
    for (final event in data.events) {
      final key = '${event.date.year}-${event.date.month}-${event.date.day}';
      eventMap.putIfAbsent(key, () => []).add(event);
    }

    return RefreshIndicator(
      onRefresh: _load,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Row(
            children: [
              IconButton(
                onPressed: () => _changeMonth(-1),
                icon: const Icon(Icons.chevron_left_rounded),
              ),
              Expanded(
                child: Text(
                  data.monthLabel,
                  textAlign: TextAlign.center,
                  style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w800),
                ),
              ),
              IconButton(
                onPressed: () => _changeMonth(1),
                icon: const Icon(Icons.chevron_right_rounded),
              ),
            ],
          ),
          const SizedBox(height: 12),
          GridView.count(
            shrinkWrap: true,
            crossAxisCount: 2,
            crossAxisSpacing: 12,
            mainAxisSpacing: 12,
            physics: const NeverScrollableScrollPhysics(),
            childAspectRatio: 1.25,
            children: [
              MetricCard(
                label: 'Bu Ay Planlanan',
                value: AppFormatters.money(data.plannedThisMonthTotal),
                icon: Icons.schedule_outlined,
                tint: const Color(0xFFB6853A),
              ),
              MetricCard(
                label: 'Bu Ay Odenen',
                value: AppFormatters.money(data.paidThisMonthTotal),
                icon: Icons.check_circle_outline_rounded,
                tint: const Color(0xFF2E8B57),
              ),
              MetricCard(
                label: 'Geciken Toplam',
                value: AppFormatters.money(data.overdueTotal),
                icon: Icons.warning_amber_rounded,
                tint: const Color(0xFFC15D4A),
              ),
              MetricCard(
                label: '7 Gun Icinde',
                value: AppFormatters.money(data.upcomingWeekTotal),
                icon: Icons.event_upcoming_rounded,
                tint: const Color(0xFF4F7AA0),
              ),
            ],
          ),
          const SizedBox(height: 16),
          SectionCard(
            title: 'Aylik Takvim',
            child: Column(
              children: [
                const Row(
                  children: [
                    Expanded(child: Center(child: Text('Pzt'))),
                    Expanded(child: Center(child: Text('Sal'))),
                    Expanded(child: Center(child: Text('Car'))),
                    Expanded(child: Center(child: Text('Per'))),
                    Expanded(child: Center(child: Text('Cum'))),
                    Expanded(child: Center(child: Text('Cmt'))),
                    Expanded(child: Center(child: Text('Paz'))),
                  ],
                ),
                const SizedBox(height: 10),
                GridView.builder(
                  shrinkWrap: true,
                  physics: const NeverScrollableScrollPhysics(),
                  itemCount: totalCells,
                  gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                    crossAxisCount: 7,
                    crossAxisSpacing: 6,
                    mainAxisSpacing: 6,
                    childAspectRatio: 0.82,
                  ),
                  itemBuilder: (context, index) {
                    final day = index - startOffset + 1;
                    if (day < 1 || day > daysInMonth) {
                      return const SizedBox.shrink();
                    }

                    final key = '${data.year}-${data.month}-$day';
                    final events = eventMap[key] ?? const [];
                    final date = DateTime(data.year, data.month, day);
                    final today = DateTime.now();
                    final isToday = today.year == date.year &&
                        today.month == date.month &&
                        today.day == date.day;

                    return InkWell(
                      onTap: events.isEmpty
                          ? null
                          : () async {
                              await showModalBottomSheet<void>(
                                context: context,
                                builder: (context) {
                                  return ListView(
                                    padding: const EdgeInsets.all(16),
                                    children: events.map((event) {
                                      return ListTile(
                                        contentPadding: EdgeInsets.zero,
                                        title: Text(event.cariAd),
                                        subtitle: Text(
                                          '${event.title} • ${event.detail}\n${AppFormatters.money(event.amount)}',
                                        ),
                                        isThreeLine: true,
                                        onTap: () {
                                          Navigator.of(context).pop();
                                          _openCari(event.cariId);
                                        },
                                      );
                                    }).toList(),
                                  );
                                },
                              );
                            },
                      child: Container(
                        padding: const EdgeInsets.all(6),
                        decoration: BoxDecoration(
                          color: events.isEmpty ? Colors.white : const Color(0xFFF7FBFA),
                          borderRadius: BorderRadius.circular(8),
                          border: Border.all(
                            color: isToday ? const Color(0xFF2F7D6D) : const Color(0xFFE5ECE8),
                          ),
                        ),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              '$day',
                              style: TextStyle(
                                fontWeight: FontWeight.w800,
                                color: isToday ? const Color(0xFF2F7D6D) : const Color(0xFF182026),
                              ),
                            ),
                            const SizedBox(height: 4),
                            if (events.isEmpty)
                              const Spacer()
                            else ...[
                              Container(
                                width: double.infinity,
                                padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 3),
                                decoration: BoxDecoration(
                                  color: events.first.eventType == 'Paid'
                                      ? const Color(0xFFEAF8EF)
                                      : const Color(0xFFFFF4E5),
                                  borderRadius: BorderRadius.circular(6),
                                ),
                                child: Text(
                                  events.first.cariAd,
                                  maxLines: 1,
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(fontSize: 10, fontWeight: FontWeight.w700),
                                ),
                              ),
                              if (events.length > 1) ...[
                                const SizedBox(height: 4),
                                Text(
                                  '+${events.length - 1} kayit',
                                  style: const TextStyle(fontSize: 10),
                                ),
                              ],
                            ],
                          ],
                        ),
                      ),
                    );
                  },
                ),
              ],
            ),
          ),
          const SizedBox(height: 16),
          SectionCard(
            title: 'Geciken Odemeler',
            child: _eventList(data.overduePayments),
          ),
          const SizedBox(height: 16),
          SectionCard(
            title: 'Yaklasan Odemeler',
            child: _eventList(data.upcomingPayments),
          ),
          const SizedBox(height: 16),
          SectionCard(
            title: 'Son Odemeler',
            child: _eventList(data.recentPayments),
          ),
        ],
      ),
    );
  }

  Widget _eventList(List<PaymentEvent> items) {
    if (items.isEmpty) {
      return const EmptyStateView(title: 'Kayit bulunmuyor.');
    }

    return Column(
      children: items.map((item) {
        return ListTile(
          contentPadding: EdgeInsets.zero,
          onTap: () => _openCari(item.cariId),
          leading: CircleAvatar(
            backgroundColor: item.eventType == 'Paid'
                ? const Color(0xFFEAF8EF)
                : const Color(0xFFFFF4E5),
            child: Icon(
              item.eventType == 'Paid' ? Icons.check_rounded : Icons.schedule_rounded,
              color: item.eventType == 'Paid'
                  ? const Color(0xFF2E8B57)
                  : const Color(0xFFB6853A),
            ),
          ),
          title: Text(item.cariAd),
          subtitle: Text('${AppFormatters.date(item.date)} • ${item.detail}'),
          trailing: Text(
            AppFormatters.money(item.amount),
            style: const TextStyle(fontWeight: FontWeight.w800),
          ),
        );
      }).toList(),
    );
  }
}
