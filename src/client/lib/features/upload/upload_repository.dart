import 'dart:convert';

import 'package:http/http.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/api/models/get_uploads_response.dart';
import 'package:media_storage/api/models/initialize_upload_request.dart';
import 'package:media_storage/api/models/initialize_upload_response.dart';
import 'package:media_storage/core/mapping.dart';
import 'package:media_storage/core/services/crypto_service.dart';
import 'package:media_storage/core/services/settings_service.dart';

import '../../core/constants.dart';

class UploadRepository {
  static final client = Client();
  static final timeoutDuration = Duration(
    seconds: backendRequestTimeoutSeconds,
  );

  static Future<InitializeUploadResponse> initialize(XFile file) async {
    final baseUrl = await SettingsService.getServerUrl();
    final request = Request(
      'POST',
      Uri.parse('$baseUrl/api/uploads/initialize'),
    );

    request.headers['content-type'] = 'application/json';
    request.headers['X-API-KEY'] = apiKey;

    request.body = jsonEncode(
      InitializeUploadRequest(
        path: file.path,
        hash: await CryptoService.hashFileContent(file),
      ).toMap(),
    );

    final response = await client.send(request).timeout(timeoutDuration);
    final content = await response.stream.bytesToString();

    return InitializeUploadResponse.fromMap(
      jsonDecode(content) as Map<String, dynamic>,
    );
  }

  static Future<void> setContent(int uploadId, XFile file) async {
    final baseUrl = await SettingsService.getServerUrl();
    final request = MultipartRequest(
      'POST',
      Uri.parse('$baseUrl/api/uploads/$uploadId/content'),
    );

    request.headers['X-API-KEY'] = apiKey;

    request.files.add(await MultipartFile.fromPath('file', file.path));

    await client.send(request).timeout(timeoutDuration);
  }

  static Future<void> complete(int uploadId) async {
    final baseUrl = await SettingsService.getServerUrl();
    final request = Request(
      'POST',
      Uri.parse('$baseUrl/api/uploads/$uploadId/complete'),
    );

    request.headers['content-type'] = 'application/json';
    request.headers['X-API-KEY'] = apiKey;

    await client.send(request).timeout(timeoutDuration);
  }

  static Future<List<GetUploadsResponseItem>> getUploads({
    int? startId,
    required int limit,
  }) async {
    Map<String, String> queryParameters = {'limit': limit.toString()};

    if (startId != null) {
      queryParameters['startId'] = startId.toString();
    }

    final baseUrl = await SettingsService.getServerUrl();
    final uri = Uri.parse(
      '$baseUrl/api/uploads',
    ).replace(queryParameters: queryParameters);
    final request = Request('GET', uri);

    request.headers['content-type'] = 'application/json';
    request.headers['X-API-KEY'] = apiKey;

    final response = await client.send(request).timeout(timeoutDuration);
    final content = await response.stream.bytesToString();

    return Mapping.toGetUploadResponseItem(content);
  }
}
