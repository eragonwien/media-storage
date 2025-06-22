import '../../core/constants.dart';

class MediaRepository {
  static String getMediaFileThumbnailUrl(int id) {
    return '$server/api/mediaFiles/$id/thumbnails';
  }

  static Map<String, String> getHeaders() => {'X-API-KEY': apiKey};
}
