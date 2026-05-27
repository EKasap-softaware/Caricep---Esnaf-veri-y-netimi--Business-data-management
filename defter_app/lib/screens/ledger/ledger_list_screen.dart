import 'package:flutter/material.dart';

class LedgerListScreen extends StatelessWidget {
  const LedgerListScreen({Key? key}) : super(key: key);

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Defterler')),
      body: const Center(
        child: Text('Defterler Sayfası'),
      ),
    );
  }
}

class LedgerDetailScreen extends StatelessWidget {
  const LedgerDetailScreen({Key? key}) : super(key: key);

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Defter Detayı')),
      body: const Center(
        child: Text('Defter Detay Sayfası'),
      ),
    );
  }
}
