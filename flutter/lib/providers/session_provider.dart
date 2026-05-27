import 'package:flutter/foundation.dart';

import '../models.dart';
import '../services/mobile_api_service.dart';

class SessionProvider extends ChangeNotifier {
  SessionProvider(this.apiService);

  final MobileApiService apiService;

  UserSession? currentUser;
  bool isReady = false;
  bool isBusy = false;
  String? errorMessage;

  String get baseUrl => apiService.baseUrl;

  Future<void> bootstrap() async {
    isReady = false;
    errorMessage = null;
    notifyListeners();

    try {
      currentUser = await apiService.getMe();
    } catch (_) {
      currentUser = null;
    } finally {
      isReady = true;
      notifyListeners();
    }
  }

  Future<bool> login({
    required String baseUrl,
    required String username,
    required String password,
  }) async {
    isBusy = true;
    errorMessage = null;
    notifyListeners();

    try {
      await apiService.updateBaseUrl(baseUrl);
      currentUser = await apiService.login(
        username: username,
        password: password,
      );
      return true;
    } catch (error) {
      errorMessage = error.toString();
      currentUser = null;
      return false;
    } finally {
      isBusy = false;
      isReady = true;
      notifyListeners();
    }
  }

  Future<bool> updateBaseUrl(String value) async {
    try {
      await apiService.updateBaseUrl(value);
      errorMessage = null;
      notifyListeners();
      return true;
    } catch (error) {
      errorMessage = error.toString();
      notifyListeners();
      return false;
    }
  }

  Future<void> logout() async {
    isBusy = true;
    notifyListeners();
    try {
      await apiService.logout();
    } catch (_) {
      // Oturum zaten dusmus olabilir.
    } finally {
      currentUser = null;
      isBusy = false;
      notifyListeners();
    }
  }
}
