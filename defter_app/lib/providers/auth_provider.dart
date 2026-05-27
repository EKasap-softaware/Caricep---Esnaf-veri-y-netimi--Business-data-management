import 'package:flutter/material.dart';
import 'dart:convert';
import 'package:shared_preferences/shared_preferences.dart';
import '../models/models.dart';
import '../services/api_service.dart';

class AuthProvider extends ChangeNotifier {
  User? _currentUser;
  bool _isLoading = false;
  String? _errorMessage;
  bool _isLoggedIn = false;

  // Getters
  User? get currentUser => _currentUser;
  bool get isLoading => _isLoading;
  String? get errorMessage => _errorMessage;
  bool get isLoggedIn => _isLoggedIn;

  // ========== REGISTER ==========
  Future<bool> register({
    required String username,
    required String email,
    required String password,
    required String fullName,
    String? phone,
  }) async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final response = await ApiService.register(
        username: username,
        email: email,
        password: password,
        fullName: fullName,
        phone: phone,
      );

      if (response.statusCode == 201) {
        final jsonResponse = jsonDecode(response.body);
        if (jsonResponse['success']) {
          final userData = jsonResponse['data'];
          _currentUser = User(
            id: userData['userId'],
            username: userData['username'],
            email: userData['email'],
            fullName: userData['fullName'],
            phone: userData['phone'],
            profileImage: userData['profileImage'],
            businessType: userData['businessType'],
            createdAt: DateTime.parse(userData['createdAt']),
            isActive: true,
          );

          await _saveUserLocally(_currentUser!);
          _isLoggedIn = true;
          _isLoading = false;
          notifyListeners();
          return true;
        }
      }

      _errorMessage = 'Kayıt başarısız oldu';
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

  // ========== LOGIN ==========
  Future<bool> login({
    required String username,
    required String password,
  }) async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final response = await ApiService.login(
        username: username,
        password: password,
      );

      if (response.statusCode == 200) {
        final jsonResponse = jsonDecode(response.body);
        if (jsonResponse['success']) {
          final userData = jsonResponse['data'];
          _currentUser = User(
            id: userData['userId'],
            username: userData['username'],
            email: userData['email'],
            fullName: userData['fullName'],
            phone: userData['phone'],
            profileImage: userData['profileImage'],
            businessType: userData['businessType'],
            createdAt: DateTime.parse(userData['createdAt']),
            isActive: true,
          );

          await _saveUserLocally(_currentUser!);
          _isLoggedIn = true;
          _isLoading = false;
          notifyListeners();
          return true;
        }
      }

      _errorMessage = 'Kullanıcı adı veya şifre yanlış';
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

  // ========== LOGOUT ==========
  Future<void> logout() async {
    _currentUser = null;
    _isLoggedIn = false;
    _errorMessage = null;

    final prefs = await SharedPreferences.getInstance();
    await prefs.remove('user_data');
    await prefs.remove('user_id');

    notifyListeners();
  }

  // ========== UPDATE PROFILE ==========
  Future<bool> updateProfile({
    required String fullName,
    String? email,
    String? phone,
    String? businessType,
  }) async {
    if (_currentUser == null) return false;

    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final response = await ApiService.updateProfile(
        userId: _currentUser!.id,
        fullName: fullName,
        email: email,
        phone: phone,
        businessType: businessType,
      );

      if (response.statusCode == 200) {
        final jsonResponse = jsonDecode(response.body);
        if (jsonResponse['success']) {
          final userData = jsonResponse['data'];
          _currentUser = User(
            id: _currentUser!.id,
            username: userData['username'],
            email: userData['email'],
            fullName: userData['fullName'],
            phone: userData['phone'],
            businessType: userData['businessType'],
            createdAt: _currentUser!.createdAt,
            lastLogin: _currentUser!.lastLogin,
            isActive: userData['isActive'],
          );

          await _saveUserLocally(_currentUser!);
          _isLoading = false;
          notifyListeners();
          return true;
        }
      }

      _errorMessage = 'Profil güncellemesi başarısız';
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

  // ========== LOAD USER LOCALLY ==========
  Future<void> loadUserLocally() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final userData = prefs.getString('user_data');

      if (userData != null) {
        final jsonData = jsonDecode(userData);
        _currentUser = User.fromJson(jsonData);
        _isLoggedIn = true;
        notifyListeners();
      }
    } catch (e) {
      print('Error loading user: $e');
    }
  }

  // ========== SAVE USER LOCALLY ==========
  Future<void> _saveUserLocally(User user) async {
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString('user_data', jsonEncode(user.toJson()));
      await prefs.setInt('user_id', user.id);
    } catch (e) {
      print('Error saving user: $e');
    }
  }
}
