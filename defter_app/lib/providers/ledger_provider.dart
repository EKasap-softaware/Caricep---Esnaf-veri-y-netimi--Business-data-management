import 'package:flutter/material.dart';
import 'dart:convert';
import '../models/models.dart';
import '../services/api_service.dart';

class LedgerProvider extends ChangeNotifier {
  List<Ledger> _ledgers = [];
  Ledger? _selectedLedger;
  List<Contact> _contacts = [];
  List<Transaction> _transactions = [];
  bool _isLoading = false;
  String? _errorMessage;

  // Getters
  List<Ledger> get ledgers => _ledgers;
  Ledger? get selectedLedger => _selectedLedger;
  List<Contact> get contacts => _contacts;
  List<Transaction> get transactions => _transactions;
  bool get isLoading => _isLoading;
  String? get errorMessage => _errorMessage;

  // ========== GET USER LEDGERS ==========
  Future<bool> getUserLedgers(int userId) async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final response = await ApiService.getUserLedgers(userId);

      if (response.statusCode == 200) {
        final jsonResponse = jsonDecode(response.body);
        if (jsonResponse['success']) {
          final ledgersData = jsonResponse['data'] as List;
          _ledgers = ledgersData
              .map((item) => Ledger.fromJson(item as Map<String, dynamic>))
              .toList();

          _isLoading = false;
          notifyListeners();
          return true;
        }
      }

      _errorMessage = 'Defterler yüklenemedi';
      _isLoading = false;
      notifyListeners();
      return false;
    } catch (e) {
      _errorMessage = 'Hata: $e';
      _isLoading = false;
      notifyListeners();
      return false;
    }
  }

  // ========== GET LEDGER DETAIL ==========
  Future<bool> getLedgerDetail(int ledgerId) async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final response = await ApiService.getLedgerDetail(ledgerId);

      if (response.statusCode == 200) {
        final jsonResponse = jsonDecode(response.body);
        if (jsonResponse['success']) {
          _selectedLedger = Ledger.fromJson(jsonResponse['data']);

          // Aynı zamanda kişileri de yükle
          await getLedgerContacts(ledgerId);

          _isLoading = false;
          notifyListeners();
          return true;
        }
      }

      _errorMessage = 'Defter bulunamadı';
      _isLoading = false;
      notifyListeners();
      return false;
    } catch (e) {
      _errorMessage = 'Hata: $e';
      _isLoading = false;
      notifyListeners();
      return false;
    }
  }

  // ========== CREATE LEDGER ==========
  Future<bool> createLedger({
    required int userId,
    required String name,
    String? description,
    String? color,
  }) async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final response = await ApiService.createLedger(
        userId: userId,
        name: name,
        description: description,
        color: color,
      );

      if (response.statusCode == 201) {
        final jsonResponse = jsonDecode(response.body);
        if (jsonResponse['success']) {
          final newLedger = Ledger.fromJson(jsonResponse['data']);
          _ledgers.add(newLedger);

          _isLoading = false;
          notifyListeners();
          return true;
        }
      }

      _errorMessage = 'Defter oluşturulamadı';
      _isLoading = false;
      notifyListeners();
      return false;
    } catch (e) {
      _errorMessage = 'Hata: $e';
      _isLoading = false;
      notifyListeners();
      return false;
    }
  }

  // ========== GET LEDGER CONTACTS ==========
  Future<bool> getLedgerContacts(int ledgerId) async {
    try {
      final response = await ApiService.getLedgerContacts(ledgerId);

      if (response.statusCode == 200) {
        final jsonResponse = jsonDecode(response.body);
        if (jsonResponse['success']) {
          final contactsData = jsonResponse['data'] as List;
          _contacts = contactsData
              .map((item) => Contact.fromJson(item as Map<String, dynamic>))
              .toList();

          notifyListeners();
          return true;
        }
      }

      return false;
    } catch (e) {
      print('Error: $e');
      return false;
    }
  }

  // ========== CREATE CONTACT ==========
  Future<bool> createContact({
    required int ledgerId,
    required int userId,
    required String name,
    String? phone,
    String? email,
    String? address,
  }) async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final response = await ApiService.createContact(
        ledgerId: ledgerId,
        userId: userId,
        name: name,
        phone: phone,
        email: email,
        address: address,
      );

      if (response.statusCode == 201) {
        final jsonResponse = jsonDecode(response.body);
        if (jsonResponse['success']) {
          final newContact = Contact.fromJson(jsonResponse['data']);
          _contacts.add(newContact);

          _isLoading = false;
          notifyListeners();
          return true;
        }
      }

      _errorMessage = 'Kişi eklenemedi';
      _isLoading = false;
      notifyListeners();
      return false;
    } catch (e) {
      _errorMessage = 'Hata: $e';
      _isLoading = false;
      notifyListeners();
      return false;
    }
  }

  // ========== GET CONTACT TRANSACTIONS ==========
  Future<bool> getContactTransactions(int contactId) async {
    try {
      final response = await ApiService.getContactTransactions(contactId);

      if (response.statusCode == 200) {
        final jsonResponse = jsonDecode(response.body);
        if (jsonResponse['success']) {
          final transactionsData = jsonResponse['data'] as List;
          _transactions = transactionsData
              .map((item) =>
                  Transaction.fromJson(item as Map<String, dynamic>))
              .toList();

          notifyListeners();
          return true;
        }
      }

      return false;
    } catch (e) {
      print('Error: $e');
      return false;
    }
  }

  // ========== CREATE TRANSACTION ==========
  Future<bool> createTransaction({
    required int ledgerId,
    required int contactId,
    required int userId,
    required String type,
    required double amount,
    String? description,
    DateTime? transactionDate,
    String? referenceNumber,
    bool? isPaid,
  }) async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final response = await ApiService.createTransaction(
        ledgerId: ledgerId,
        contactId: contactId,
        userId: userId,
        type: type,
        amount: amount,
        description: description,
        transactionDate: transactionDate,
        referenceNumber: referenceNumber,
        isPaid: isPaid,
      );

      if (response.statusCode == 201) {
        final jsonResponse = jsonDecode(response.body);
        if (jsonResponse['success']) {
          final newTransaction = Transaction.fromJson(jsonResponse['data']);
          _transactions.add(newTransaction);

          // Defter detayını ve kişileri yenile
          if (_selectedLedger != null) {
            await getLedgerDetail(_selectedLedger!.id);
          }

          _isLoading = false;
          notifyListeners();
          return true;
        }
      }

      _errorMessage = 'İşlem eklenemedi';
      _isLoading = false;
      notifyListeners();
      return false;
    } catch (e) {
      _errorMessage = 'Hata: $e';
      _isLoading = false;
      notifyListeners();
      return false;
    }
  }

  // ========== CLEAR ==========
  void clear() {
    _ledgers = [];
    _selectedLedger = null;
    _contacts = [];
    _transactions = [];
    _errorMessage = null;
    notifyListeners();
  }
}
