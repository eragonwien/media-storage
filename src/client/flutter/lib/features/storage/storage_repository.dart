import 'package:http/http.dart';
import 'package:media_storage/api/models/storage_usage_response.dart';
import 'package:media_storage/core/constants.dart';
import 'package:media_storage/core/mapping.dart';
import 'package:media_storage/core/services/settings_service.dart';

class StorageRepository {
  static final client = Client();
  static final timeoutDuration = Duration(
    seconds: backendRequestTimeoutSeconds,
  );

  static Future<GetStorageUsageResponse> getStorageStatus() async {
    final baseUrl = await SettingsService.getServerUrl();
    final uri = Uri.parse('$baseUrl/api/storage/overview');
    final request = Request('GET', uri);

    request.headers['content-type'] = 'application/json';
    request.headers['X-API-KEY'] = apiKey;

    final response = await client.send(request).timeout(timeoutDuration);
    final content = await response.stream.bytesToString();

    return Mapping.toGetStorageUsageResponse(content);
  }
}
