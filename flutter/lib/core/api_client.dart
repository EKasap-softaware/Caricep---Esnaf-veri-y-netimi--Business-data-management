  import 'dart:io';

  import 'package:cookie_jar/cookie_jar.dart';
  import 'package:dio/dio.dart';
  import 'package:dio_cookie_manager/dio_cookie_manager.dart';
  import 'package:path_provider/path_provider.dart';
  import 'package:shared_preferences/shared_preferences.dart';

  class ApiClient {
    ApiClient._({
      required this.dio,
      required this.cookieJar,
      required String baseUrl,
    }) : _baseUrl = baseUrl;

    static const _baseUrlKey = 'api_base_url';
    static const defaultBaseUrl = 'http://10.0.2.2:5282';

    final Dio dio;
    final PersistCookieJar cookieJar;
    String _baseUrl;

    String get baseUrl => _baseUrl;

    static Future<ApiClient> create() async {
      final prefs = await SharedPreferences.getInstance();
      final baseUrl = prefs.getString(_baseUrlKey) ?? defaultBaseUrl;
      final dir = await getApplicationSupportDirectory();
      final cookieDir = Directory('${dir.path}/cookies');
      if (!cookieDir.existsSync()) {
        cookieDir.createSync(recursive: true);
      }

      final cookieJar = PersistCookieJar(
        storage: FileStorage(cookieDir.path),
        ignoreExpires: false,
      );

      final dio = Dio(
        BaseOptions(
          baseUrl: baseUrl,
          connectTimeout: const Duration(seconds: 15),
          receiveTimeout: const Duration(seconds: 20),
          sendTimeout: const Duration(seconds: 20),
          headers: const {
            'Accept': 'application/json',
            'Content-Type': 'application/json',
          },
          validateStatus: (status) => status != null && status < 500,
        ),
      );

      dio.interceptors.add(CookieManager(cookieJar));

      return ApiClient._(
        dio: dio,
        cookieJar: cookieJar,
        baseUrl: baseUrl,
      );
    }

    Future<void> setBaseUrl(String value) async {
      final sanitized = value.trim().replaceAll(RegExp(r'/$'), '');
      _baseUrl = sanitized.isEmpty ? defaultBaseUrl : sanitized;
      dio.options.baseUrl = _baseUrl;
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString(_baseUrlKey, _baseUrl);
    }
  }
