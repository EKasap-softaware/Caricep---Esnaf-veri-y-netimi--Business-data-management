import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/formatters.dart';
import '../models.dart';
import '../providers/session_provider.dart';
import '../widgets/common_widgets.dart';

class CariDetailScreen extends StatefulWidget {
  const CariDetailScreen({
    super.key,
    required this.cariId,
  });

  final int cariId;

  @override
  State<CariDetailScreen> createState() => _CariDetailScreenState();
}

class _CariDetailScreenState extends State<CariDetailScreen> {
  CariDetailData? _detail;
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
      final result = await context.read<SessionProvider>().apiService.getCariDetail(widget.cariId);
      if (!mounted) {
        return;
      }
      setState(() => _detail = result);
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

  Future<void> _openBulkSale() async {
    final detail = _detail;
    if (detail == null) {
      return;
    }

    final result = await showModalBottomSheet<_BulkSaleResult>(
      context: context,
      isScrollControlled: true,
      builder: (context) => _BulkSaleSheet(
        readyProducts: detail.hazirKalemler,
        units: detail.birimler,
        onCreateReadyProduct: (name, unit) {
          return context.read<SessionProvider>().apiService.createReadyProduct(
                name: name,
                unit: unit,
              );
        },
      ),
    );

    if (result == null || !mounted) {
      return;
    }

    try {
      await context.read<SessionProvider>().apiService.createBulkSales(
            cariId: detail.cari.id,
            tarih: result.tarih,
            items: result.items.map((e) => e.toPayload()).toList(),
          );
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Satis kalemleri kaydedildi.')),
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

  Future<void> _openTransactionEditor({
    required String type,
    TransactionDetail? existing,
  }) async {
    final detail = _detail;
    if (detail == null) {
      return;
    }

    final result = await showModalBottomSheet<_TransactionFormResult>(
      context: context,
      isScrollControlled: true,
      builder: (context) => _TransactionEditorSheet(
        type: type,
        existing: existing,
        readyProducts: detail.hazirKalemler,
        units: detail.birimler,
      ),
    );

    if (result == null || !mounted) {
      return;
    }

    try {
      final api = context.read<SessionProvider>().apiService;
      if (existing == null) {
        await api.createTransaction(
          cariId: detail.cari.id,
          payload: result.toPayload(),
        );
      } else {
        await api.updateTransaction(
          transactionId: existing.id,
          payload: result.toPayload(),
        );
      }

      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(existing == null ? 'Hareket kaydedildi.' : 'Hareket guncellendi.'),
        ),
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

  Future<void> _createReadyProduct({
    required String name,
    required String unit,
  }) async {
    try {
      await context.read<SessionProvider>().apiService.createReadyProduct(
            name: name,
            unit: unit,
          );
      if (!mounted) {
        return;
      }
      await _load();
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Hazir urun eklendi.')),
      );
    } catch (error) {
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(error.toString())),
      );
    }
  }

  Future<void> _deleteTransaction(TransactionDetail item) async {
    final confirmed = await confirmAction(
      context,
      title: 'Hareket silinsin mi?',
      message: '${item.islemTuru} kaydi silinecek.',
    );

    if (!confirmed || !mounted) {
      return;
    }

    try {
      await context.read<SessionProvider>().apiService.deleteTransaction(item.id);
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Hareket silindi.')),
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
      appBar: AppBar(),
      body: SafeArea(
        child: _buildBody(),
      ),
    );
  }

  Widget _buildBody() {
    if (_loading && _detail == null) {
      return const Center(child: CircularProgressIndicator());
    }

    if (_error != null && _detail == null) {
      return ErrorStateView(
        message: _error!,
        onRetry: _load,
      );
    }

    final detail = _detail;
    if (detail == null) {
      return const EmptyStateView(title: 'Cari bulunamadi.');
    }

    final cari = detail.cari;

    return RefreshIndicator(
      onRefresh: _load,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Text(
            cari.ad,
            style: const TextStyle(
              fontSize: 24,
              fontWeight: FontWeight.w800,
            ),
          ),
          const SizedBox(height: 6),
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: [
              Chip(label: Text(cari.tip)),
              if ((cari.telefon ?? '').isNotEmpty) Chip(label: Text(cari.telefon!)),
            ],
          ),
          if ((cari.adres ?? '').isNotEmpty) ...[
            const SizedBox(height: 8),
            Text(
              cari.adres!,
              style: const TextStyle(color: Color(0xFF66737F)),
            ),
          ],
          const SizedBox(height: 16),
          Row(
            children: [
              Expanded(
                child: MetricCard(
                  label: 'Toplam Borc',
                  value: AppFormatters.money(cari.borc),
                  icon: Icons.trending_up_rounded,
                  tint: const Color(0xFFC15D4A),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: MetricCard(
                  label: 'Toplam Alacak',
                  value: AppFormatters.money(cari.alacak),
                  icon: Icons.trending_down_rounded,
                  tint: const Color(0xFF2E8B57),
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          MetricCard(
            label: 'Net Bakiye',
            value: AppFormatters.money(cari.bakiye.abs()),
            icon: Icons.balance_rounded,
            tint: AppFormatters.balanceColor(cari.bakiye),
          ),
          const SizedBox(height: 16),
          SectionCard(
            title: 'Hizli Islemler',
            child: Wrap(
              spacing: 10,
              runSpacing: 10,
              children: [
                FilledButton.icon(
                  onPressed: _openBulkSale,
                  icon: const Icon(Icons.point_of_sale_rounded),
                  label: const Text('Satis'),
                ),
                FilledButton.tonalIcon(
                  onPressed: () => _openTransactionEditor(type: 'Alis'),
                  icon: const Icon(Icons.inventory_2_outlined),
                  label: const Text('Alis'),
                ),
                FilledButton.tonalIcon(
                  onPressed: () => _openTransactionEditor(type: 'Tahsilat'),
                  icon: const Icon(Icons.payments_outlined),
                  label: const Text('Tahsilat'),
                ),
                FilledButton.tonalIcon(
                  onPressed: () => _openTransactionEditor(type: 'Odeme'),
                  icon: const Icon(Icons.call_made_rounded),
                  label: const Text('Odeme'),
                ),
                FilledButton.tonalIcon(
                  onPressed: () => _openTransactionEditor(type: 'BorcEkle'),
                  icon: const Icon(Icons.add_card_rounded),
                  label: const Text('Manuel Borc'),
                ),
                OutlinedButton.icon(
                  onPressed: () async {
                    final readyProduct = await showDialog<_ReadyProductDraft>(
                      context: context,
                      builder: (_) => _ReadyProductDialog(units: detail.birimler),
                    );
                    if (readyProduct == null) {
                      return;
                    }
                    _createReadyProduct(name: readyProduct.name, unit: readyProduct.unit);
                  },
                  icon: const Icon(Icons.add_box_outlined),
                  label: const Text('Hazir Urun'),
                ),
              ],
            ),
          ),
          const SizedBox(height: 16),
          SectionCard(
            title: 'Hesap Hareketleri',
            child: detail.islemler.isEmpty
                ? const EmptyStateView(title: 'Hareket bulunmuyor.')
                : Column(
                    children: detail.islemler.map((item) {
                      final title = item.urunCinsi?.isNotEmpty == true
                          ? item.urunCinsi!
                          : (item.aciklama?.isNotEmpty == true ? item.aciklama! : item.islemTuru);

                      return Card(
                        margin: const EdgeInsets.only(bottom: 10),
                        child: ListTile(
                          contentPadding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
                          title: Text(
                            title,
                            style: const TextStyle(fontWeight: FontWeight.w800),
                          ),
                          subtitle: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              const SizedBox(height: 6),
                              Wrap(
                                spacing: 8,
                                runSpacing: 6,
                                children: [
                                  Chip(label: Text(item.islemTuru)),
                                  Chip(label: Text(AppFormatters.date(item.tarih))),
                                  if (item.vadeTarihi != null)
                                    Chip(label: Text('Vade ${AppFormatters.date(item.vadeTarihi!)}')),
                                ],
                              ),
                              const SizedBox(height: 8),
                              Text('Tutar: ${AppFormatters.money(item.tutar)}'),
                              if (item.miktar > 0)
                                Text(
                                  'Miktar: ${item.miktar.toStringAsFixed(2)} ${item.birim ?? ''} • Birim fiyat: ${AppFormatters.money(item.birimFiyat)}',
                                ),
                              Text(
                                'Yuruyen bakiye: ${AppFormatters.money(item.runningBalance.abs())}',
                                style: TextStyle(
                                  fontWeight: FontWeight.w700,
                                  color: AppFormatters.balanceColor(item.runningBalance),
                                ),
                              ),
                            ],
                          ),
                          trailing: PopupMenuButton<String>(
                            onSelected: (value) {
                              if (value == 'edit') {
                                _openTransactionEditor(
                                  type: item.islemTuru,
                                  existing: item,
                                );
                              }
                              if (value == 'delete') {
                                _deleteTransaction(item);
                              }
                            },
                            itemBuilder: (context) => const [
                              PopupMenuItem(
                                value: 'edit',
                                child: Text('Duzenle'),
                              ),
                              PopupMenuItem(
                                value: 'delete',
                                child: Text('Sil'),
                              ),
                            ],
                          ),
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

class _ReadyProductDialog extends StatefulWidget {
  const _ReadyProductDialog({required this.units});

  final List<String> units;

  @override
  State<_ReadyProductDialog> createState() => _ReadyProductDialogState();
}

class _ReadyProductDialogState extends State<_ReadyProductDialog> {
  final _formKey = GlobalKey<FormState>();
  final _nameController = TextEditingController();
  late String _unit;

  @override
  void initState() {
    super.initState();
    _unit = widget.units.isNotEmpty ? widget.units.first : 'Adet';
  }

  @override
  void dispose() {
    _nameController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: const Text('Hazir urun ekle'),
      content: Form(
        key: _formKey,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextFormField(
              controller: _nameController,
              decoration: const InputDecoration(labelText: 'Urun adi'),
              validator: (value) {
                if (value == null || value.trim().isEmpty) {
                  return 'Urun adi gerekli.';
                }
                return null;
              },
            ),
            const SizedBox(height: 12),
            DropdownButtonFormField<String>(
              value: _unit,
              decoration: const InputDecoration(labelText: 'Varsayilan birim'),
              items: widget.units
                  .map((item) => DropdownMenuItem(value: item, child: Text(item)))
                  .toList(),
              onChanged: (value) => setState(() => _unit = value ?? _unit),
            ),
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(),
          child: const Text('Vazgec'),
        ),
        FilledButton(
          onPressed: () {
            if (!_formKey.currentState!.validate()) {
              return;
            }
            Navigator.of(context).pop(
              _ReadyProductDraft(name: _nameController.text.trim(), unit: _unit),
            );
          },
          child: const Text('Kaydet'),
        ),
      ],
    );
  }
}

class _BulkSaleSheet extends StatefulWidget {
  const _BulkSaleSheet({
    required this.readyProducts,
    required this.units,
    required this.onCreateReadyProduct,
  });

  final List<ReadyProduct> readyProducts;
  final List<String> units;
  final Future<ReadyProduct> Function(String name, String unit) onCreateReadyProduct;

  @override
  State<_BulkSaleSheet> createState() => _BulkSaleSheetState();
}

class _BulkSaleSheetState extends State<_BulkSaleSheet> {
  final _productController = TextEditingController();
  final _quantityController = TextEditingController();
  final _priceController = TextEditingController();
  final _totalController = TextEditingController();

  late DateTime _date;
  late String _unit;
  late List<ReadyProduct> _products;
  final List<_SaleLineDraft> _items = [];

  @override
  void initState() {
    super.initState();
    _date = DateTime.now();
    _products = [...widget.readyProducts];
    _unit = widget.units.isNotEmpty ? widget.units.first : 'Adet';
  }

  @override
  void dispose() {
    _productController.dispose();
    _quantityController.dispose();
    _priceController.dispose();
    _totalController.dispose();
    super.dispose();
  }

  double get _quantity => double.tryParse(_quantityController.text.replaceAll(',', '.')) ?? 0;
  double get _price => double.tryParse(_priceController.text.replaceAll(',', '.')) ?? 0;
  double get _total => double.tryParse(_totalController.text.replaceAll(',', '.')) ?? 0;

  void _syncTotal() {
    if (_quantity > 0 && _price > 0) {
      _totalController.text = (_quantity * _price).toStringAsFixed(2);
    }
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

  Future<void> _addReadyProduct() async {
    final result = await showDialog<_ReadyProductDraft>(
      context: context,
      builder: (_) => _ReadyProductDialog(units: widget.units),
    );

    if (result == null || !mounted) {
      return;
    }

    try {
      final saved = await widget.onCreateReadyProduct(result.name, result.unit);
      if (!mounted) {
        return;
      }
      setState(() {
        final exists = _products.any((item) => item.name.toLowerCase() == saved.name.toLowerCase());
        if (!exists) {
          _products.add(saved);
        }
        _productController.text = saved.name;
        _unit = saved.unit;
      });
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Hazir urun listeye eklendi.')),
      );
    } catch (error) {
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(error.toString())),
      );
    }
  }

  void _addLine() {
    final name = _productController.text.trim();
    var total = _total;
    var price = _price;

    if (_quantity > 0 && price > 0 && total <= 0) {
      total = _quantity * price;
    }

    if (_quantity > 0 && total > 0 && price <= 0) {
      price = total / _quantity;
    }

    if (name.isEmpty || total <= 0) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Urun ve gecerli toplam fiyat girin.')),
      );
      return;
    }

    setState(() {
      _items.add(
        _SaleLineDraft(
          urunCinsi: name,
          birim: _unit,
          miktar: _quantity,
          birimFiyat: price,
          tutar: total,
        ),
      );
      _productController.clear();
      _quantityController.clear();
      _priceController.clear();
      _totalController.clear();
      _unit = widget.units.isNotEmpty ? widget.units.first : 'Adet';
    });
  }

  @override
  Widget build(BuildContext context) {
    final bottom = MediaQuery.of(context).viewInsets.bottom;
    final totalAmount = _items.fold<double>(0, (sum, item) => sum + item.tutar);

    return Padding(
      padding: EdgeInsets.fromLTRB(16, 20, 16, bottom + 20),
      child: SingleChildScrollView(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(
              'Satis kalemleri',
              style: Theme.of(context).textTheme.titleLarge?.copyWith(
                    fontWeight: FontWeight.w800,
                  ),
            ),
            const SizedBox(height: 14),
            InkWell(
              onTap: _pickDate,
              borderRadius: BorderRadius.circular(8),
              child: InputDecorator(
                decoration: const InputDecoration(
                  labelText: 'Tarih',
                  prefixIcon: Icon(Icons.calendar_today_rounded),
                ),
                child: Text(AppFormatters.date(_date)),
              ),
            ),
            const SizedBox(height: 12),
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _productController,
                    decoration: const InputDecoration(
                      labelText: 'Hazir urun',
                      hintText: 'Urun sec veya yaz',
                    ),
                  ),
                ),
                const SizedBox(width: 8),
                IconButton(
                  onPressed: _addReadyProduct,
                  icon: const Icon(Icons.add_box_outlined),
                  tooltip: 'Hazir urun ekle',
                ),
              ],
            ),
            const SizedBox(height: 10),
            if (_products.isNotEmpty)
              Wrap(
                spacing: 8,
                runSpacing: 8,
                children: _products.take(10).map((item) {
                  return ActionChip(
                    label: Text(item.name),
                    onPressed: () {
                      setState(() {
                        _productController.text = item.name;
                        _unit = item.unit;
                      });
                    },
                  );
                }).toList(),
              ),
            const SizedBox(height: 12),
            Row(
              children: [
                Expanded(
                  child: DropdownButtonFormField<String>(
                    value: _unit,
                    decoration: const InputDecoration(labelText: 'Birim'),
                    items: widget.units
                        .map((item) => DropdownMenuItem(value: item, child: Text(item)))
                        .toList(),
                    onChanged: (value) => setState(() => _unit = value ?? _unit),
                  ),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: TextField(
                    controller: _quantityController,
                    keyboardType: const TextInputType.numberWithOptions(decimal: true),
                    onChanged: (_) => _syncTotal(),
                    decoration: const InputDecoration(labelText: 'Miktar'),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 12),
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _priceController,
                    keyboardType: const TextInputType.numberWithOptions(decimal: true),
                    onChanged: (_) => _syncTotal(),
                    decoration: const InputDecoration(labelText: 'Birim fiyat'),
                  ),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: TextField(
                    controller: _totalController,
                    keyboardType: const TextInputType.numberWithOptions(decimal: true),
                    decoration: const InputDecoration(labelText: 'Toplam fiyat'),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 14),
            FilledButton.tonalIcon(
              onPressed: _addLine,
              icon: const Icon(Icons.playlist_add_rounded),
              label: const Text('Listeye ekle'),
            ),
            const SizedBox(height: 16),
            if (_items.isEmpty)
              const EmptyStateView(
                title: 'Henuz satis kalemi yok.',
                message: 'Hazir urun secip satirlari biriktirebilirsin.',
              )
            else ...[
              ..._items.asMap().entries.map((entry) {
                final item = entry.value;
                return Card(
                  margin: const EdgeInsets.only(bottom: 10),
                  child: ListTile(
                    title: Text(item.urunCinsi),
                    subtitle: Text(
                      item.miktar > 0
                          ? '${item.miktar.toStringAsFixed(2)} ${item.birim} • ${AppFormatters.money(item.birimFiyat)}'
                          : item.birim,
                    ),
                    trailing: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text(
                          AppFormatters.money(item.tutar),
                          style: const TextStyle(fontWeight: FontWeight.w800),
                        ),
                        IconButton(
                          onPressed: () => setState(() => _items.removeAt(entry.key)),
                          icon: const Icon(Icons.close_rounded),
                        ),
                      ],
                    ),
                  ),
                );
              }),
              const SizedBox(height: 6),
              Text(
                'Toplam: ${AppFormatters.money(totalAmount)}',
                textAlign: TextAlign.right,
                style: const TextStyle(fontWeight: FontWeight.w800),
              ),
              const SizedBox(height: 12),
              FilledButton(
                onPressed: () {
                  Navigator.of(context).pop(
                    _BulkSaleResult(
                      tarih: _date,
                      items: _items,
                    ),
                  );
                },
                child: const Text('Satislari kaydet'),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

class _TransactionEditorSheet extends StatefulWidget {
  const _TransactionEditorSheet({
    required this.type,
    required this.readyProducts,
    required this.units,
    this.existing,
  });

  final String type;
  final TransactionDetail? existing;
  final List<ReadyProduct> readyProducts;
  final List<String> units;

  @override
  State<_TransactionEditorSheet> createState() => _TransactionEditorSheetState();
}

class _TransactionEditorSheetState extends State<_TransactionEditorSheet> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _itemController;
  late final TextEditingController _quantityController;
  late final TextEditingController _priceController;
  late final TextEditingController _totalController;
  late final TextEditingController _noteController;
  late DateTime _date;
  DateTime? _dueDate;
  late String _type;
  late String _unit;

  bool get _isTrade => _type == 'Satis' || _type == 'Alis';

  @override
  void initState() {
    super.initState();
    final existing = widget.existing;
    _type = existing?.islemTuru ?? widget.type;
    _itemController = TextEditingController(text: existing?.urunCinsi ?? '');
    _quantityController = TextEditingController(
      text: existing != null && existing.miktar > 0 ? existing.miktar.toStringAsFixed(2) : '',
    );
    _priceController = TextEditingController(
      text: existing != null && existing.birimFiyat > 0 ? existing.birimFiyat.toStringAsFixed(2) : '',
    );
    _totalController = TextEditingController(
      text: existing?.tutar.toStringAsFixed(2) ?? '',
    );
    _noteController = TextEditingController(text: existing?.aciklama ?? '');
    _date = existing?.tarih ?? DateTime.now();
    _dueDate = existing?.vadeTarihi;
    _unit = existing?.birim ?? (widget.units.isNotEmpty ? widget.units.first : 'Adet');
  }

  @override
  void dispose() {
    _itemController.dispose();
    _quantityController.dispose();
    _priceController.dispose();
    _totalController.dispose();
    _noteController.dispose();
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

  Future<void> _pickDueDate() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _dueDate ?? _date.add(const Duration(days: 15)),
      firstDate: DateTime(2020),
      lastDate: DateTime(2100),
    );
    if (picked != null) {
      setState(() => _dueDate = picked);
    }
  }

  void _syncTotal() {
    final quantity = double.tryParse(_quantityController.text.replaceAll(',', '.')) ?? 0;
    final price = double.tryParse(_priceController.text.replaceAll(',', '.')) ?? 0;
    if (quantity > 0 && price > 0) {
      _totalController.text = (quantity * price).toStringAsFixed(2);
    }
  }

  void _submit() {
    if (!_formKey.currentState!.validate()) {
      return;
    }

    final quantity = double.tryParse(_quantityController.text.replaceAll(',', '.')) ?? 0;
    final unitPrice = double.tryParse(_priceController.text.replaceAll(',', '.')) ?? 0;
    final total = double.tryParse(_totalController.text.replaceAll(',', '.')) ?? 0;

    Navigator.of(context).pop(
      _TransactionFormResult(
        type: _type,
        itemName: _isTrade ? _itemController.text.trim() : null,
        unit: _isTrade ? _unit : null,
        quantity: _isTrade ? quantity : 0,
        unitPrice: _isTrade ? unitPrice : 0,
        total: total,
        note: _noteController.text.trim().isEmpty ? null : _noteController.text.trim(),
        date: _date,
        dueDate: _type == 'Alis' ? _dueDate : null,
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
                widget.existing == null ? 'Hareket ekle' : 'Hareket duzenle',
                style: Theme.of(context).textTheme.titleLarge?.copyWith(
                      fontWeight: FontWeight.w800,
                    ),
              ),
              const SizedBox(height: 16),
              DropdownButtonFormField<String>(
                value: _type,
                decoration: const InputDecoration(labelText: 'Tur'),
                items: const [
                  DropdownMenuItem(value: 'Satis', child: Text('Satis')),
                  DropdownMenuItem(value: 'Alis', child: Text('Alis')),
                  DropdownMenuItem(value: 'Tahsilat', child: Text('Tahsilat')),
                  DropdownMenuItem(value: 'Odeme', child: Text('Odeme')),
                  DropdownMenuItem(value: 'BorcEkle', child: Text('Manuel Borc')),
                ],
                onChanged: (value) => setState(() => _type = value ?? _type),
              ),
              const SizedBox(height: 12),
              InkWell(
                onTap: _pickDate,
                borderRadius: BorderRadius.circular(8),
                child: InputDecorator(
                  decoration: const InputDecoration(
                    labelText: 'Tarih',
                    prefixIcon: Icon(Icons.calendar_today_rounded),
                  ),
                  child: Text(AppFormatters.date(_date)),
                ),
              ),
              if (_isTrade) ...[
                const SizedBox(height: 12),
                TextFormField(
                  controller: _itemController,
                  decoration: const InputDecoration(labelText: 'Kalem / urun'),
                  validator: (value) {
                    if (_isTrade && (value == null || value.trim().isEmpty)) {
                      return 'Kalem bilgisi gerekli.';
                    }
                    return null;
                  },
                ),
                const SizedBox(height: 10),
                if (widget.readyProducts.isNotEmpty)
                  Wrap(
                    spacing: 8,
                    runSpacing: 8,
                    children: widget.readyProducts.take(10).map((item) {
                      return ActionChip(
                        label: Text(item.name),
                        onPressed: () {
                          setState(() {
                            _itemController.text = item.name;
                            _unit = item.unit;
                          });
                        },
                      );
                    }).toList(),
                  ),
                const SizedBox(height: 12),
                Row(
                  children: [
                    Expanded(
                      child: DropdownButtonFormField<String>(
                        value: _unit,
                        decoration: const InputDecoration(labelText: 'Birim'),
                        items: widget.units
                            .map((item) => DropdownMenuItem(value: item, child: Text(item)))
                            .toList(),
                        onChanged: (value) => setState(() => _unit = value ?? _unit),
                      ),
                    ),
                    if (_type == 'Alis') ...[
                      const SizedBox(width: 10),
                      Expanded(
                        child: InkWell(
                          onTap: _pickDueDate,
                          borderRadius: BorderRadius.circular(8),
                          child: InputDecorator(
                            decoration: const InputDecoration(
                              labelText: 'Vade',
                              prefixIcon: Icon(Icons.event_available_outlined),
                            ),
                            child: Text(
                              _dueDate == null ? 'Secilmedi' : AppFormatters.date(_dueDate!),
                            ),
                          ),
                        ),
                      ),
                    ],
                  ],
                ),
                const SizedBox(height: 12),
                Row(
                  children: [
                    Expanded(
                      child: TextField(
                        controller: _quantityController,
                        keyboardType: const TextInputType.numberWithOptions(decimal: true),
                        onChanged: (_) => _syncTotal(),
                        decoration: const InputDecoration(labelText: 'Miktar'),
                      ),
                    ),
                    const SizedBox(width: 10),
                    Expanded(
                      child: TextField(
                        controller: _priceController,
                        keyboardType: const TextInputType.numberWithOptions(decimal: true),
                        onChanged: (_) => _syncTotal(),
                        decoration: const InputDecoration(labelText: 'Birim fiyat'),
                      ),
                    ),
                  ],
                ),
              ],
              const SizedBox(height: 12),
              TextFormField(
                controller: _totalController,
                keyboardType: const TextInputType.numberWithOptions(decimal: true),
                decoration: const InputDecoration(labelText: 'Toplam tutar'),
                validator: (value) {
                  final total = double.tryParse((value ?? '').replaceAll(',', '.')) ?? 0;
                  if (total <= 0) {
                    return 'Gecerli toplam tutar girin.';
                  }
                  return null;
                },
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _noteController,
                maxLines: 3,
                decoration: const InputDecoration(labelText: 'Not / aciklama'),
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

class _SaleLineDraft {
  _SaleLineDraft({
    required this.urunCinsi,
    required this.birim,
    required this.miktar,
    required this.birimFiyat,
    required this.tutar,
  });

  final String urunCinsi;
  final String birim;
  final double miktar;
  final double birimFiyat;
  final double tutar;

  Map<String, dynamic> toPayload() {
    return {
      'UrunCinsi': urunCinsi,
      'Birim': birim,
      'Miktar': miktar,
      'BirimFiyat': birimFiyat,
      'Tutar': tutar,
    };
  }
}

class _BulkSaleResult {
  _BulkSaleResult({
    required this.tarih,
    required this.items,
  });

  final DateTime tarih;
  final List<_SaleLineDraft> items;
}

class _ReadyProductDraft {
  _ReadyProductDraft({
    required this.name,
    required this.unit,
  });

  final String name;
  final String unit;
}

class _TransactionFormResult {
  _TransactionFormResult({
    required this.type,
    required this.itemName,
    required this.unit,
    required this.quantity,
    required this.unitPrice,
    required this.total,
    required this.note,
    required this.date,
    required this.dueDate,
  });

  final String type;
  final String? itemName;
  final String? unit;
  final double quantity;
  final double unitPrice;
  final double total;
  final String? note;
  final DateTime date;
  final DateTime? dueDate;

  Map<String, dynamic> toPayload() {
    return {
      'IslemTuru': type,
      'UrunCinsi': itemName,
      'Birim': unit,
      'Miktar': quantity,
      'BirimFiyat': unitPrice,
      'Tutar': total,
      'Aciklama': note,
      'VadeTarihi': dueDate?.toIso8601String(),
      'Tarih': date.toIso8601String(),
    };
  }
}
