import 'package:media_storage/core/constants.dart';
import 'package:shared_preferences/shared_preferences.dart';

class SettingsService {
  static Future<String> getServerUrl() async {
    final prefs = await SharedPreferences.getInstance();
    return prefs.getString(serverUrlCacheKey) ?? defaultServerUrl;
  }
}
