import 'package:flutter/widgets.dart';

import 'app.dart';
import 'core/api_client.dart';
import 'services/mobile_api_service.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  final apiClient = await ApiClient.create();
  final apiService = MobileApiService(apiClient);
  runApp(CariTakipApp(apiService: apiService));
}
