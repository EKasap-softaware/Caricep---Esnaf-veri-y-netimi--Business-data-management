import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../core/formatters.dart';
import '../models.dart';
import '../providers/session_provider.dart';
import '../widgets/common_widgets.dart';
import 'cari_detail_screen.dart';

class CariListScreen extends StatefulWidget {
  const CariListScreen({super.key});

  @override
  State<CariListScreen> createState() => _CariListScreenState();
}

class _CariListScreenState extends State<CariListScreen> {
  final _searchController = TextEditingController();
  List<String> _tips = const ['Hepsi', 'Bireysel', 'Kurumsal', 'Tedarikci'];

  List<CariListItem> _items = [];
  String _selectedTip = 'Hepsi';
  String? _error;
  bool _loading = true;

  List<CariListItem> get _filteredItems {
    final query = _searchController.text.trim().toLowerCase();
    if (query.isEmpty) {
      return _items;
    }

    return _items.where((item) {
      return item.ad.toLowerCase().contains(query) ||
          (item.telefon ?? '').toLowerCase().contains(query) ||
          (item.adres ?? '').toLowerCase().contains(query);
    }).toList();
  }

  @override
  void initState() {
    super.initState();
    _searchController.addListener(() => setState(() {}));
    _load();
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final api = context.read<SessionProvider>().apiService;
      final categories = await api.getCariCategories();
      final result = await api.getCariler(tip: _selectedTip);
      if (!mounted) {
        return;
      }
      setState(() {
        _tips = ['Hepsi', ...categories.where((item) => item.trim().isNotEmpty)];
        if (!_tips.contains(_selectedTip)) {
          _selectedTip = 'Hepsi';
        }
        _items = result;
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

  Future<void> _openEditor({CariListItem? item}) async {
    final result = await showModalBottomSheet<_CariEditorResult>(
      context: context,
      isScrollControlled: true,
      builder: (context) => _CariEditorSheet(
        initialItem: item,
        categories: _tips.where((tip) => tip != 'Hepsi').toList(),
      ),
    );

    if (result == null || !mounted) {
      return;
    }

    try {
      final api = context.read<SessionProvider>().apiService;
      if (item == null) {
        await api.createCari(
          tip: result.tip,
          ad: result.ad,
          telefon: result.telefon,
          adres: result.adres,
        );
      } else {
        await api.updateCari(
          id: item.id,
          tip: result.tip,
          ad: result.ad,
          telefon: result.telefon,
          adres: result.adres,
        );
      }

      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(item == null ? 'Cari eklendi.' : 'Cari guncellendi.')),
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

  Future<void> _addCategory() async {
    final controller = TextEditingController();
    final name = await showModalBottomSheet<String>(
      context: context,
      isScrollControlled: true,
      builder: (context) {
        final bottom = MediaQuery.of(context).viewInsets.bottom;
        return Padding(
          padding: EdgeInsets.fromLTRB(16, 20, 16, bottom + 20),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(
                'Kategori Ekle',
                style: Theme.of(context).textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w800),
              ),
              const SizedBox(height: 16),
              TextField(
                controller: controller,
                autofocus: true,
                decoration: const InputDecoration(labelText: 'Kategori adi'),
                textInputAction: TextInputAction.done,
                onSubmitted: (_) {
                  final value = controller.text.trim();
                  if (value.isNotEmpty) {
                    Navigator.of(context).pop(value);
                  }
                },
              ),
              const SizedBox(height: 18),
              FilledButton.icon(
                onPressed: () {
                  final value = controller.text.trim();
                  if (value.isNotEmpty) {
                    Navigator.of(context).pop(value);
                  }
                },
                icon: const Icon(Icons.add_rounded),
                label: const Text('Ekle'),
              ),
            ],
          ),
        );
      },
    );
    controller.dispose();

    if (name == null || name.trim().isEmpty || !mounted) {
      return;
    }

    try {
      final saved = await context.read<SessionProvider>().apiService.createCariCategory(name.trim());
      if (!mounted) {
        return;
      }
      setState(() {
        _selectedTip = saved;
      });
      await _load();
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Kategori eklendi.')),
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

  Future<void> _deleteCari(CariListItem item) async {
    final confirmed = await confirmAction(
      context,
      title: 'Cari silinsin mi?',
      message: '${item.ad} kaydi silinecek.',
    );

    if (!confirmed || !mounted) {
      return;
    }

    try {
      await context.read<SessionProvider>().apiService.deleteCari(item.id);
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Cari silindi.')),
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

  Future<void> _openDetail(CariListItem item) async {
    await Navigator.of(context).push(
      MaterialPageRoute(
        builder: (_) => CariDetailScreen(cariId: item.id),
      ),
    );
    _load();
  }

  @override
  Widget build(BuildContext context) {
    if (_loading && _items.isEmpty) {
      return const Center(child: CircularProgressIndicator());
    }

    if (_error != null && _items.isEmpty) {
      return ErrorStateView(
        message: _error!,
        onRetry: _load,
      );
    }

    final filtered = _filteredItems;

    return RefreshIndicator(
      onRefresh: _load,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Row(
            children: [
              Expanded(
                child: TextField(
                  controller: _searchController,
                  decoration: const InputDecoration(
                    hintText: 'Cari ara',
                    prefixIcon: Icon(Icons.search_rounded),
                  ),
                ),
              ),
              const SizedBox(width: 10),
              FilledButton.icon(
                onPressed: () => _openEditor(),
                icon: const Icon(Icons.add_rounded),
                label: const Text('Yeni'),
              ),
              const SizedBox(width: 8),
              IconButton.filledTonal(
                onPressed: _addCategory,
                icon: const Icon(Icons.playlist_add_rounded),
                tooltip: 'Kategori ekle',
              ),
            ],
          ),
          const SizedBox(height: 14),
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: _tips.map((tip) {
              final selected = tip == _selectedTip;
              return ChoiceChip(
                label: Text(tip),
                selected: selected,
                onSelected: (_) {
                  if (_selectedTip == tip) {
                    return;
                  }
                  setState(() => _selectedTip = tip);
                  _load();
                },
              );
            }).toList(),
          ),
          const SizedBox(height: 16),
          if (filtered.isEmpty)
            const EmptyStateView(
              title: 'Cari bulunmuyor.',
              message: 'Yeni cari ekleyerek baslayabilirsin.',
            )
          else
            ...filtered.map((item) {
              return Padding(
                padding: const EdgeInsets.only(bottom: 10),
                child: Card(
                  child: ListTile(
                    contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
                    onTap: () => _openDetail(item),
                    title: Text(
                      item.ad,
                      style: const TextStyle(fontWeight: FontWeight.w800),
                    ),
                    subtitle: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const SizedBox(height: 6),
                        Wrap(
                          spacing: 6,
                          runSpacing: 6,
                          children: [
                            Chip(
                              label: Text(item.tip),
                              visualDensity: VisualDensity.compact,
                            ),
                            if ((item.telefon ?? '').isNotEmpty)
                              Chip(
                                label: Text(item.telefon!),
                                visualDensity: VisualDensity.compact,
                              ),
                          ],
                        ),
                        if ((item.adres ?? '').isNotEmpty) ...[
                          const SizedBox(height: 6),
                          Text(
                            item.adres!,
                            maxLines: 2,
                            overflow: TextOverflow.ellipsis,
                          ),
                        ],
                        const SizedBox(height: 8),
                        Text(
                          'Bakiye: ${AppFormatters.money(item.bakiye.abs())}',
                          style: TextStyle(
                            fontWeight: FontWeight.w800,
                            color: AppFormatters.balanceColor(item.bakiye),
                          ),
                        ),
                      ],
                    ),
                    trailing: PopupMenuButton<String>(
                      onSelected: (value) {
                        if (value == 'edit') {
                          _openEditor(item: item);
                        }
                        if (value == 'delete') {
                          _deleteCari(item);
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
                ),
              );
            }),
        ],
      ),
    );
  }
}

class _CariEditorSheet extends StatefulWidget {
  const _CariEditorSheet({
    this.initialItem,
    required this.categories,
  });

  final CariListItem? initialItem;
  final List<String> categories;

  @override
  State<_CariEditorSheet> createState() => _CariEditorSheetState();
}

class _CariEditorSheetState extends State<_CariEditorSheet> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _nameController;
  late final TextEditingController _phoneController;
  late final TextEditingController _addressController;
  late String _selectedTip;

  @override
  void initState() {
    super.initState();
    _nameController = TextEditingController(text: widget.initialItem?.ad ?? '');
    _phoneController = TextEditingController(text: widget.initialItem?.telefon ?? '');
    _addressController = TextEditingController(text: widget.initialItem?.adres ?? '');
    _selectedTip = widget.initialItem?.tip ?? (widget.categories.isNotEmpty ? widget.categories.first : 'Bireysel');
  }

  @override
  void dispose() {
    _nameController.dispose();
    _phoneController.dispose();
    _addressController.dispose();
    super.dispose();
  }

  void _submit() {
    if (!_formKey.currentState!.validate()) {
      return;
    }

    Navigator.of(context).pop(
      _CariEditorResult(
        tip: _selectedTip,
        ad: _nameController.text.trim(),
        telefon: _phoneController.text.trim().isEmpty ? null : _phoneController.text.trim(),
        adres: _addressController.text.trim().isEmpty ? null : _addressController.text.trim(),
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
                widget.initialItem == null ? 'Yeni Cari' : 'Cari Duzenle',
                style: Theme.of(context).textTheme.titleLarge?.copyWith(
                      fontWeight: FontWeight.w800,
                    ),
              ),
              const SizedBox(height: 16),
              DropdownButtonFormField<String>(
                value: _selectedTip,
                decoration: const InputDecoration(labelText: 'Kategori'),
                items: widget.categories
                    .map((category) => DropdownMenuItem(value: category, child: Text(category)))
                    .toList(),
                onChanged: (value) => setState(() => _selectedTip = value ?? _selectedTip),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _nameController,
                decoration: const InputDecoration(labelText: 'Cari adi'),
                validator: (value) {
                  if (value == null || value.trim().isEmpty) {
                    return 'Cari adi gerekli.';
                  }
                  return null;
                },
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _phoneController,
                decoration: const InputDecoration(labelText: 'Telefon'),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _addressController,
                decoration: const InputDecoration(labelText: 'Adres'),
                maxLines: 3,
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

class _CariEditorResult {
  _CariEditorResult({
    required this.tip,
    required this.ad,
    required this.telefon,
    required this.adres,
  });

  final String tip;
  final String ad;
  final String? telefon;
  final String? adres;
}
