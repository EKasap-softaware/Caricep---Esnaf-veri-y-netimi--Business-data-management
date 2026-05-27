import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/formatters.dart';
import '../models.dart';
import '../providers/session_provider.dart';
import '../widgets/common_widgets.dart';

class ExpensesScreen extends StatefulWidget {
  const ExpensesScreen({super.key});

  @override
  State<ExpensesScreen> createState() => _ExpensesScreenState();
}

class _ExpensesScreenState extends State<ExpensesScreen> {
  ExpenseSummary? _data;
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
      final result = await context.read<SessionProvider>().apiService.getExpenses();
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

  Future<void> _openAddExpense() async {
    final result = await showModalBottomSheet<_ExpenseFormResult>(
      context: context,
      isScrollControlled: true,
      builder: (_) => const _ExpenseEditorSheet(),
    );

    if (result == null || !mounted) {
      return;
    }

    try {
      await context.read<SessionProvider>().apiService.createExpense(
            tur: result.tur,
            aciklama: result.aciklama,
            tutar: result.tutar,
            tarih: result.tarih,
          );
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Gider kaydedildi.')),
      );
      _load();
    } catch (error) {
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(error.toString())),
      );
    }
  }

  Future<void> _deleteExpense(ExpenseItem item) async {
    final confirmed = await confirmAction(
      context,
      title: 'Gider silinsin mi?',
      message: '${item.tur} gideri silinecek.',
    );
    if (!confirmed || !mounted) {
      return;
    }

    try {
      await context.read<SessionProvider>().apiService.deleteExpense(item.id);
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Gider silindi.')),
      );
      _load();
    } catch (error) {
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(error.toString())),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Giderler'),
        actions: [
          IconButton(
            onPressed: _openAddExpense,
            icon: const Icon(Icons.add_rounded),
          ),
        ],
      ),
      body: SafeArea(
        child: _buildBody(),
      ),
    );
  }

  Widget _buildBody() {
    if (_loading && _data == null) {
      return const Center(child: CircularProgressIndicator());
    }

    if (_error != null && _data == null) {
      return ErrorStateView(message: _error!, onRetry: _load);
    }

    final data = _data;
    if (data == null) {
      return const EmptyStateView(title: 'Gider verisi bulunamadi.');
    }

    return RefreshIndicator(
      onRefresh: _load,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          GridView.count(
            shrinkWrap: true,
            physics: const NeverScrollableScrollPhysics(),
            crossAxisCount: 3,
            crossAxisSpacing: 12,
            mainAxisSpacing: 12,
            childAspectRatio: 0.9,
            children: [
              MetricCard(
                label: 'Gunluk',
                value: AppFormatters.money(data.gunluk),
                icon: Icons.today_outlined,
                tint: const Color(0xFF5B7FA3),
              ),
              MetricCard(
                label: 'Aylik',
                value: AppFormatters.money(data.aylik),
                icon: Icons.calendar_view_month_outlined,
                tint: const Color(0xFFB6853A),
              ),
              MetricCard(
                label: 'Yillik',
                value: AppFormatters.money(data.yillik),
                icon: Icons.insights_outlined,
                tint: const Color(0xFF2F7D6D),
              ),
            ],
          ),
          const SizedBox(height: 16),
          SectionCard(
            title: 'Gider Kayitlari',
            trailing: FilledButton.tonalIcon(
              onPressed: _openAddExpense,
              icon: const Icon(Icons.add_rounded),
              label: const Text('Yeni'),
            ),
            child: data.giderler.isEmpty
                ? const EmptyStateView(title: 'Gider bulunmuyor.')
                : Column(
                    children: data.giderler.map((item) {
                      return ListTile(
                        contentPadding: EdgeInsets.zero,
                        leading: CircleAvatar(
                          backgroundColor: const Color(0xFFFFF4E5),
                          child: const Icon(Icons.receipt_long_rounded, color: Color(0xFFB6853A)),
                        ),
                        title: Text(item.tur),
                        subtitle: Text('${item.aciklama}\n${AppFormatters.date(item.tarih)}'),
                        isThreeLine: true,
                        trailing: Column(
                          mainAxisAlignment: MainAxisAlignment.center,
                          crossAxisAlignment: CrossAxisAlignment.end,
                          children: [
                            Text(
                              AppFormatters.money(item.tutar),
                              style: const TextStyle(fontWeight: FontWeight.w800),
                            ),
                            IconButton(
                              onPressed: () => _deleteExpense(item),
                              icon: const Icon(Icons.delete_outline_rounded),
                              padding: EdgeInsets.zero,
                            ),
                          ],
                        ),
                      );
                    }).toList(),
                  ),
          ),
        ],
      ),
    );
  }
}

class _ExpenseEditorSheet extends StatefulWidget {
  const _ExpenseEditorSheet();

  @override
  State<_ExpenseEditorSheet> createState() => _ExpenseEditorSheetState();
}

class _ExpenseEditorSheetState extends State<_ExpenseEditorSheet> {
  final _formKey = GlobalKey<FormState>();
  final _descController = TextEditingController();
  final _amountController = TextEditingController();
  final _types = ['Fatura', 'Kira', 'Personel', 'Yemek', 'Diger'];
  late String _type;
  late DateTime _date;

  @override
  void initState() {
    super.initState();
    _type = _types.first;
    _date = DateTime.now();
  }

  @override
  void dispose() {
    _descController.dispose();
    _amountController.dispose();
    super.dispose();
  }

  Future<void> _pickDate() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _date,
      firstDate: DateTime(2020),
      lastDate: DateTime(2100),
    );
    if (picked != null) {
      setState(() => _date = picked);
    }
  }

  void _submit() {
    if (!_formKey.currentState!.validate()) {
      return;
    }
    final amount = double.tryParse(_amountController.text.replaceAll(',', '.')) ?? 0;
    Navigator.of(context).pop(
      _ExpenseFormResult(
        tur: _type,
        aciklama: _descController.text.trim(),
        tutar: amount,
        tarih: _date,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final bottom = MediaQuery.of(context).viewInsets.bottom;
    return Padding(
      padding: EdgeInsets.fromLTRB(16, 20, 16, bottom + 20),
      child: Form(
        key: _formKey,
        child: SingleChildScrollView(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(
                'Yeni gider',
                style: Theme.of(context).textTheme.titleLarge?.copyWith(
                      fontWeight: FontWeight.w800,
                    ),
              ),
              const SizedBox(height: 16),
              DropdownButtonFormField<String>(
                value: _type,
                decoration: const InputDecoration(labelText: 'Tur'),
                items: _types
                    .map((item) => DropdownMenuItem(value: item, child: Text(item)))
                    .toList(),
                onChanged: (value) => setState(() => _type = value ?? _type),
              ),
              const SizedBox(height: 12),
              InkWell(
                onTap: _pickDate,
                borderRadius: BorderRadius.circular(8),
                child: InputDecorator(
                  decoration: const InputDecoration(labelText: 'Tarih'),
                  child: Text(AppFormatters.date(_date)),
                ),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _descController,
                decoration: const InputDecoration(labelText: 'Aciklama'),
                validator: (value) {
                  if (value == null || value.trim().isEmpty) {
                    return 'Aciklama gerekli.';
                  }
                  return null;
                },
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _amountController,
                keyboardType: const TextInputType.numberWithOptions(decimal: true),
                decoration: const InputDecoration(labelText: 'Tutar'),
                validator: (value) {
                  final amount = double.tryParse((value ?? '').replaceAll(',', '.')) ?? 0;
                  if (amount <= 0) {
                    return 'Gecerli tutar gerekli.';
                  }
                  return null;
                },
              ),
              const SizedBox(height: 18),
              FilledButton(
                onPressed: _submit,
                child: const Text('Kaydet'),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _ExpenseFormResult {
  _ExpenseFormResult({
    required this.tur,
    required this.aciklama,
    required this.tutar,
    required this.tarih,
  });

  final String tur;
  final String aciklama;
  final double tutar;
  final DateTime tarih;
}
