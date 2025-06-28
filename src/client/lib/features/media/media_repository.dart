import 'package:media_storage/core/services/settings_service.dart';

import '../../core/constants.dart';

class MediaRepository {
  static Future<String> getMediaFileThumbnailUrl(int id) async {
    final baseUrl = await SettingsService.getServerUrl();
    return '$baseUrl/api/mediaFiles/$id/thumbnails';
  }

  static Map<String, String> getHeaders() => {'X-API-KEY': apiKey};
}
