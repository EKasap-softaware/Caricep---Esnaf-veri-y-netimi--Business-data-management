import 'package:dio/dio.dart';

import '../core/api_client.dart';
import '../models.dart';

class ApiException implements Exception {
  ApiException(this.message, {this.statusCode});

  final String message;
  final int? statusCode;

  @override
  String toString() => message;
}

class MobileApiService {
  MobileApiService(this._client);

  final ApiClient _client;

  String get baseUrl => _client.baseUrl;

  Future<void> updateBaseUrl(String value) => _client.setBaseUrl(value);

  Future<T> _unwrap<T>(
    Future<Response<dynamic>> request,
    T Function(Object? raw) decoder,
  ) async {
    try {
      final response = await request;
      final body = response.data;
      if (body is! Map<String, dynamic>) {
        throw ApiException('Sunucudan beklenen yanit alinamadi.', statusCode: response.statusCode);
      }

      final envelope = ApiEnvelope<T>.fromJson(body, decoder);
      if (response.statusCode == 401) {
        throw ApiException(
          envelope.message.isEmpty ? 'Oturum suresi doldu.' : envelope.message,
          statusCode: response.statusCode,
        );
      }

      if (!envelope.success || response.statusCode == null || response.statusCode! >= 400) {
        throw ApiException(
          envelope.message.isEmpty ? 'Islem basarisiz oldu.' : envelope.message,
          statusCode: response.statusCode,
        );
      }

      return envelope.data as T;
    } on DioException catch (error) {
      throw ApiException(
        error.message ?? 'Sunucuya baglanirken hata olustu.',
        statusCode: error.response?.statusCode,
      );
    }
  }

  Future<UserSession> login({
    required String username,
    required String password,
  }) {
    return _unwrap(
      _client.dio.post(
        '/api/mobile/auth/login',
        data: {
          'Username': username,
          'Password': password,
        },
      ),
      (raw) => UserSession.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<UserSession> getMe() {
    return _unwrap(
      _client.dio.get('/api/mobile/auth/me'),
      (raw) => UserSession.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<void> logout() async {
    await _unwrap(
      _client.dio.post('/api/mobile/auth/logout'),
      (raw) => raw?.toString() ?? 'OK',
    );
  }

  Future<DashboardData> getDashboard() {
    return _unwrap(
      _client.dio.get('/api/mobile/dashboard'),
      (raw) => DashboardData.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<List<CariListItem>> getCariler({String? tip}) {
    return _unwrap(
      _client.dio.get(
        '/api/mobile/cariler',
        queryParameters: tip == null || tip == 'Hepsi' ? null : {'tip': tip},
      ),
      (raw) => (raw as List)
          .map((item) => CariListItem.fromJson((item as Map).cast<String, dynamic>()))
          .toList(),
    );
  }

  Future<List<String>> getCariCategories() {
    return _unwrap(
      _client.dio.get('/api/mobile/cariler/kategoriler'),
      (raw) => (raw as List).map((item) => item.toString()).toList(),
    );
  }

  Future<String> createCariCategory(String name) {
    return _unwrap(
      _client.dio.post(
        '/api/mobile/cariler/kategoriler',
        data: {'Ad': name},
      ),
      (raw) => raw?.toString() ?? name,
    );
  }

  Future<CariDetailData> getCariDetail(int id) {
    return _unwrap(
      _client.dio.get('/api/mobile/cariler/$id'),
      (raw) => CariDetailData.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<CariListItem> createCari({
    required String tip,
    required String ad,
    String? telefon,
    String? adres,
  }) {
    return _unwrap(
      _client.dio.post(
        '/api/mobile/cariler',
        data: {
          'Tip': tip,
          'Ad': ad,
          'Telefon': telefon,
          'Adres': adres,
        },
      ),
      (raw) => CariListItem.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<CariListItem> updateCari({
    required int id,
    required String tip,
    required String ad,
    String? telefon,
    String? adres,
  }) {
    return _unwrap(
      _client.dio.put(
        '/api/mobile/cariler/$id',
        data: {
          'Tip': tip,
          'Ad': ad,
          'Telefon': telefon,
          'Adres': adres,
        },
      ),
      (raw) => CariListItem.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<void> deleteCari(int id) async {
    await _unwrap(
      _client.dio.delete('/api/mobile/cariler/$id'),
      (raw) => raw?.toString() ?? 'OK',
    );
  }

  Future<List<ReadyProduct>> getReadyProducts() {
    return _unwrap(
      _client.dio.get('/api/mobile/hazir-urunler'),
      (raw) => (raw as List)
          .map((item) => ReadyProduct.fromJson((item as Map).cast<String, dynamic>()))
          .toList(),
    );
  }

  Future<ReadyProduct> createReadyProduct({
    required String name,
    required String unit,
  }) {
    return _unwrap(
      _client.dio.post(
        '/api/mobile/hazir-urunler',
        data: {
          'Name': name,
          'Unit': unit,
        },
      ),
      (raw) => ReadyProduct.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<List<TransactionDetail>> createBulkSales({
    required int cariId,
    required DateTime tarih,
    required List<Map<String, dynamic>> items,
  }) {
    return _unwrap(
      _client.dio.post(
        '/api/mobile/cariler/$cariId/satislar',
        data: {
          'Tarih': tarih.toIso8601String(),
          'Items': items,
        },
      ),
      (raw) => (raw as List)
          .map((item) => TransactionDetail.fromJson((item as Map).cast<String, dynamic>()))
          .toList(),
    );
  }

  Future<TransactionDetail> createTransaction({
    required int cariId,
    required Map<String, dynamic> payload,
  }) {
    return _unwrap(
      _client.dio.post('/api/mobile/cariler/$cariId/islemler', data: payload),
      (raw) => TransactionDetail.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<TransactionDetail> updateTransaction({
    required int transactionId,
    required Map<String, dynamic> payload,
  }) {
    return _unwrap(
      _client.dio.put('/api/mobile/islemler/$transactionId', data: payload),
      (raw) => TransactionDetail.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<void> deleteTransaction(int transactionId) async {
    await _unwrap(
      _client.dio.delete('/api/mobile/islemler/$transactionId'),
      (raw) => raw?.toString() ?? 'OK',
    );
  }

  Future<ExpenseSummary> getExpenses() {
    return _unwrap(
      _client.dio.get('/api/mobile/giderler'),
      (raw) => ExpenseSummary.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<ExpenseItem> createExpense({
    required String tur,
    required String aciklama,
    required double tutar,
    required DateTime tarih,
  }) {
    return _unwrap(
      _client.dio.post(
        '/api/mobile/giderler',
        data: {
          'Tur': tur,
          'Aciklama': aciklama,
          'Tutar': tutar,
          'Tarih': tarih.toIso8601String(),
        },
      ),
      (raw) => ExpenseItem.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<void> deleteExpense(int id) async {
    await _unwrap(
      _client.dio.delete('/api/mobile/giderler/$id'),
      (raw) => raw?.toString() ?? 'OK',
    );
  }

  Future<PaymentCalendarData> getPaymentCalendar({
    required int year,
    required int month,
  }) {
    return _unwrap(
      _client.dio.get(
        '/api/mobile/odeme-takvimi',
        queryParameters: {
          'year': year,
          'month': month,
        },
      ),
      (raw) => PaymentCalendarData.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<CategoryReportData> getCategoryReport() {
    return _unwrap(
      _client.dio.get('/api/mobile/raporlar/kategoriler'),
      (raw) => CategoryReportData.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<List<AdminUser>> getUsers() {
    return _unwrap(
      _client.dio.get('/api/mobile/users'),
      (raw) => (raw as List)
          .map((item) => AdminUser.fromJson((item as Map).cast<String, dynamic>()))
          .toList(),
    );
  }

  Future<AdminUser> createUser({
    required String username,
    required String role,
    required String password,
  }) {
    return _unwrap(
      _client.dio.post(
        '/api/mobile/users',
        data: {
          'Username': username,
          'Role': role,
          'Password': password,
        },
      ),
      (raw) => AdminUser.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<AdminUser> updateUser({
    required int id,
    required String username,
    required String role,
    String? password,
  }) {
    return _unwrap(
      _client.dio.put(
        '/api/mobile/users/$id',
        data: {
          'Username': username,
          'Role': role,
          'Password': password,
        },
      ),
      (raw) => AdminUser.fromJson((raw as Map).cast<String, dynamic>()),
    );
  }

  Future<void> deleteUser(int id) async {
    await _unwrap(
      _client.dio.delete('/api/mobile/users/$id'),
      (raw) => raw?.toString() ?? 'OK',
    );
  }
}
