import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../models.dart';
import '../providers/session_provider.dart';
import '../widgets/common_widgets.dart';

class UsersScreen extends StatefulWidget {
  const UsersScreen({super.key});

  @override
  State<UsersScreen> createState() => _UsersScreenState();
}

class _UsersScreenState extends State<UsersScreen> {
  List<AdminUser> _users = [];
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
      final result = await context.read<SessionProvider>().apiService.getUsers();
      if (!mounted) {
        return;
      }
      setState(() => _users = result);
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

  Future<void> _openEditor({AdminUser? user}) async {
    final result = await showModalBottomSheet<_UserEditorResult>(
      context: context,
      isScrollControlled: true,
      builder: (_) => _UserEditorSheet(initialUser: user),
    );

    if (result == null || !mounted) {
      return;
    }

    try {
      final api = context.read<SessionProvider>().apiService;
      if (user == null) {
        await api.createUser(
          username: result.username,
          role: result.role,
          password: result.password ?? '',
        );
      } else {
        await api.updateUser(
          id: user.id,
          username: result.username,
          role: result.role,
          password: result.password,
        );
      }
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(user == null ? 'Kullanici olusturuldu.' : 'Kullanici guncellendi.')),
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

  Future<void> _deleteUser(AdminUser user) async {
    final confirmed = await confirmAction(
      context,
      title: 'Kullanici silinsin mi?',
      message: '${user.username} kullanicisi silinecek.',
    );
    if (!confirmed || !mounted) {
      return;
    }

    try {
      await context.read<SessionProvider>().apiService.deleteUser(user.id);
      if (!mounted) {
        return;
      }
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Kullanici silindi.')),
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
        title: const Text('Kullanici Yonetimi'),
        actions: [
          IconButton(
            onPressed: () => _openEditor(),
            icon: const Icon(Icons.person_add_alt_rounded),
          ),
        ],
      ),
      body: SafeArea(
        child: _buildBody(),
      ),
    );
  }

  Widget _buildBody() {
    if (_loading && _users.isEmpty) {
      return const Center(child: CircularProgressIndicator());
    }

    if (_error != null && _users.isEmpty) {
      return ErrorStateView(message: _error!, onRetry: _load);
    }

    return RefreshIndicator(
      onRefresh: _load,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          if (_users.isEmpty)
            const EmptyStateView(title: 'Kullanici bulunmuyor.')
          else
            ..._users.map((item) {
              return Padding(
                padding: const EdgeInsets.only(bottom: 10),
                child: Card(
                  child: ListTile(
                    contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
                    title: Text(
                      item.username,
                      style: const TextStyle(fontWeight: FontWeight.w800),
                    ),
                    subtitle: Row(
                      children: [
                        Chip(label: Text(item.role)),
                        const SizedBox(width: 8),
                        if (item.isCurrentUser) const Chip(label: Text('Aktif oturum')),
                      ],
                    ),
                    trailing: PopupMenuButton<String>(
                      onSelected: (value) {
                        if (value == 'edit') {
                          _openEditor(user: item);
                        }
                        if (value == 'delete') {
                          _deleteUser(item);
                        }
                      },
                      itemBuilder: (context) => [
                        const PopupMenuItem(
                          value: 'edit',
                          child: Text('Duzenle'),
                        ),
                        if (!item.isCurrentUser)
                          const PopupMenuItem(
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

class _UserEditorSheet extends StatefulWidget {
  const _UserEditorSheet({this.initialUser});

  final AdminUser? initialUser;

  @override
  State<_UserEditorSheet> createState() => _UserEditorSheetState();
}

class _UserEditorSheetState extends State<_UserEditorSheet> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _usernameController;
  final _passwordController = TextEditingController();
  late String _role;

  @override
  void initState() {
    super.initState();
    _usernameController = TextEditingController(text: widget.initialUser?.username ?? '');
    _role = widget.initialUser?.role ?? 'User';
  }

  @override
  void dispose() {
    _usernameController.dispose();
    _passwordController.dispose();
    super.dispose();
  }

  void _submit() {
    if (!_formKey.currentState!.validate()) {
      return;
    }

    Navigator.of(context).pop(
      _UserEditorResult(
        username: _usernameController.text.trim(),
        role: _role,
        password: _passwordController.text.trim().isEmpty ? null : _passwordController.text.trim(),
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
                widget.initialUser == null ? 'Yeni kullanici' : 'Kullanici duzenle',
                style: Theme.of(context).textTheme.titleLarge?.copyWith(
                      fontWeight: FontWeight.w800,
                    ),
              ),
              const SizedBox(height: 16),
              TextFormField(
                controller: _usernameController,
                decoration: const InputDecoration(labelText: 'Kullanici adi'),
                validator: (value) {
                  if (value == null || value.trim().isEmpty) {
                    return 'Kullanici adi gerekli.';
                  }
                  return null;
                },
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<String>(
                value: _role,
                decoration: const InputDecoration(labelText: 'Rol'),
                items: const [
                  DropdownMenuItem(value: 'Admin', child: Text('Admin')),
                  DropdownMenuItem(value: 'User', child: Text('User')),
                ],
                onChanged: (value) => setState(() => _role = value ?? _role),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _passwordController,
                decoration: InputDecoration(
                  labelText: widget.initialUser == null ? 'Sifre' : 'Yeni sifre',
                ),
                validator: (value) {
                  if (widget.initialUser == null && (value == null || value.trim().isEmpty)) {
                    return 'Sifre gerekli.';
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

class _UserEditorResult {
  _UserEditorResult({
    required this.username,
    required this.role,
    required this.password,
  });

  final String username;
  final String role;
  final String? password;
}
