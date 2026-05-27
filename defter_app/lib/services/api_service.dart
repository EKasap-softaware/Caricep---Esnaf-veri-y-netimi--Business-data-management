import 'package:http/http.dart' as http;
import 'dart:convert';

class ApiService {
  static const String baseUrl = 'http://localhost:5000/api';
  // Production için: static const String baseUrl = 'https://api.defterapp.com/api';

  static final Map<String, String> _headers = {
    'Content-Type': 'application/json',
    'Accept': 'application/json',
  };

  // ========== AUTH ENDPOINTS ==========
  static Future<http.Response> register({
    required String username,
    required String email,
    required String password,
    required String fullName,
    String? phone,
  }) async {
    return await http.post(
      Uri.parse('$baseUrl/auth/register'),
      headers: _headers,
      body: jsonEncode({
        'username': username,
        'email': email,
        'password': password,
        'fullName': fullName,
        'phone': phone,
      }),
    );
  }

  static Future<http.Response> login({
    required String username,
    required String password,
  }) async {
    return await http.post(
      Uri.parse('$baseUrl/auth/login'),
      headers: _headers,
      body: jsonEncode({
        'username': username,
        'password': password,
      }),
    );
  }

  static Future<http.Response> getProfile(int userId) async {
    return await http.get(
      Uri.parse('$baseUrl/auth/profile/$userId'),
      headers: _headers,
    );
  }

  static Future<http.Response> updateProfile({
    required int userId,
    required String fullName,
    String? email,
    String? phone,
    String? businessType,
  }) async {
    return await http.put(
      Uri.parse('$baseUrl/auth/profile/$userId'),
      headers: _headers,
      body: jsonEncode({
        'fullName': fullName,
        'email': email,
        'phone': phone,
        'businessType': businessType,
      }),
    );
  }

  // ========== DASHBOARD ENDPOINTS ==========
  static Future<http.Response> getDashboardSummary(int userId) async {
    return await http.get(
      Uri.parse('$baseUrl/dashboard/summary/$userId'),
      headers: _headers,
    );
  }

  // ========== LEDGER ENDPOINTS ==========
  static Future<http.Response> getUserLedgers(int userId) async {
    return await http.get(
      Uri.parse('$baseUrl/ledgers/user/$userId'),
      headers: _headers,
    );
  }

  static Future<http.Response> getLedgerDetail(int ledgerId) async {
    return await http.get(
      Uri.parse('$baseUrl/ledgers/$ledgerId'),
      headers: _headers,
    );
  }

  static Future<http.Response> createLedger({
    required int userId,
    required String name,
    String? description,
    String? color,
  }) async {
    return await http.post(
      Uri.parse('$baseUrl/ledgers'),
      headers: _headers,
      body: jsonEncode({
        'userId': userId,
        'name': name,
        'description': description,
        'color': color,
      }),
    );
  }

  static Future<http.Response> updateLedger({
    required int ledgerId,
    String? name,
    String? description,
    String? color,
  }) async {
    return await http.put(
      Uri.parse('$baseUrl/ledgers/$ledgerId'),
      headers: _headers,
      body: jsonEncode({
        'name': name,
        'description': description,
        'color': color,
      }),
    );
  }

  static Future<http.Response> deleteLedger(int ledgerId) async {
    return await http.delete(
      Uri.parse('$baseUrl/ledgers/$ledgerId'),
      headers: _headers,
    );
  }

  // ========== CONTACT ENDPOINTS ==========
  static Future<http.Response> getLedgerContacts(int ledgerId) async {
    return await http.get(
      Uri.parse('$baseUrl/contacts/ledger/$ledgerId'),
      headers: _headers,
    );
  }

  static Future<http.Response> getContactDetail(int contactId) async {
    return await http.get(
      Uri.parse('$baseUrl/contacts/$contactId'),
      headers: _headers,
    );
  }

  static Future<http.Response> createContact({
    required int ledgerId,
    required int userId,
    required String name,
    String? phone,
    String? email,
    String? address,
  }) async {
    return await http.post(
      Uri.parse('$baseUrl/contacts'),
      headers: _headers,
      body: jsonEncode({
        'ledgerId': ledgerId,
        'userId': userId,
        'name': name,
        'phone': phone,
        'email': email,
        'address': address,
      }),
    );
  }

  static Future<http.Response> updateContact({
    required int contactId,
    String? name,
    String? phone,
    String? email,
    String? address,
  }) async {
    return await http.put(
      Uri.parse('$baseUrl/contacts/$contactId'),
      headers: _headers,
      body: jsonEncode({
        'name': name,
        'phone': phone,
        'email': email,
        'address': address,
      }),
    );
  }

  static Future<http.Response> deleteContact(int contactId) async {
    return await http.delete(
      Uri.parse('$baseUrl/contacts/$contactId'),
      headers: _headers,
    );
  }

  // ========== TRANSACTION ENDPOINTS ==========
  static Future<http.Response> getContactTransactions(int contactId) async {
    return await http.get(
      Uri.parse('$baseUrl/transactions/contact/$contactId'),
      headers: _headers,
    );
  }

  static Future<http.Response> getLedgerTransactions(int ledgerId) async {
    return await http.get(
      Uri.parse('$baseUrl/transactions/ledger/$ledgerId'),
      headers: _headers,
    );
  }

  static Future<http.Response> createTransaction({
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
    return await http.post(
      Uri.parse('$baseUrl/transactions'),
      headers: _headers,
      body: jsonEncode({
        'ledgerId': ledgerId,
        'contactId': contactId,
        'userId': userId,
        'type': type,
        'amount': amount,
        'description': description,
        'transactionDate': transactionDate?.toIso8601String(),
        'referenceNumber': referenceNumber,
        'isPaid': isPaid,
      }),
    );
  }

  static Future<http.Response> updateTransaction({
    required int transactionId,
    String? description,
    String? referenceNumber,
    bool? isPaid,
  }) async {
    return await http.put(
      Uri.parse('$baseUrl/transactions/$transactionId'),
      headers: _headers,
      body: jsonEncode({
        'description': description,
        'referenceNumber': referenceNumber,
        'isPaid': isPaid,
      }),
    );
  }

  static Future<http.Response> deleteTransaction(int transactionId) async {
    return await http.delete(
      Uri.parse('$baseUrl/transactions/$transactionId'),
      headers: _headers,
    );
  }
}
