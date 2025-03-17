import 'dart:convert';

import 'package:http/http.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/configuration.dart';
import 'package:media_storage/models/backend/get_categories_response.dart';
import 'package:media_storage/models/backend/get_uploads_response.dart';
import 'package:media_storage/models/backend/initialize_upload_request.dart';
import 'package:media_storage/models/backend/initialize_upload_response.dart';
import 'package:media_storage/pages/shared/extensions.dart';
import 'package:media_storage/pages/shared/logger.dart';
import 'package:media_storage/pages/shared/services/crypto_service.dart';
import 'package:media_storage/pages/shared/services/mapping.dart';

class BackendService {
  static final client = Client();
  static final timeoutDuration = Duration(
    seconds: backendRequestTimeoutSeconds,
  );

  static Future<List<GetUploadsResponseItem>> getUploads({
    int? startId,
    required int limit,
  }) async {
    Map<String, String> queryParameters = {'limit': limit.toString()};

    if (startId != null) {
      queryParameters['startId'] = startId.toString();
    }

    final uri = Uri.parse(
      '$server/api/v1/uploads',
    ).replace(queryParameters: queryParameters);
    final request = Request('GET', uri);

    request.headers['content-type'] = 'application/json';
    request.headers['X-API-KEY'] = apiKey;

    final response = await client.send(request).timeout(timeoutDuration);
    final content = await response.stream.bytesToString();
    response.ensureSuccess(content: content);

    return Mapping.toGetUploadResponseItem(content);
  }

  static Future<InitializeUploadResponse> initializeUpload(
    XFile file,
    Client client,
  ) async {
    final request = Request(
      'POST',
      Uri.parse('$server/api/v1/uploads/initialize'),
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
    response.ensureSuccess(content: content);

    return InitializeUploadResponse.fromMap(
      jsonDecode(content) as Map<String, dynamic>,
    );
  }

  static Future<void> setUploadContent(
    int uploadId,
    XFile file,
    Client client,
  ) async {
    final request = MultipartRequest(
      'POST',
      Uri.parse('$server/api/v1/uploads/$uploadId/content'),
    );

    request.headers['X-API-KEY'] = apiKey;

    request.files.add(await MultipartFile.fromPath('file', file.path));

    final response = await client.send(request).timeout(timeoutDuration);
    final content = await response.stream.bytesToString();
    response.ensureSuccess(content: content);
  }

  static Future<void> completeUpload(int uploadId, Client client) async {
    final request = Request(
      'POST',
      Uri.parse('$server/api/v1/uploads/$uploadId/complete'),
    );

    request.headers['content-type'] = 'application/json';
    request.headers['X-API-KEY'] = apiKey;

    final response = await client.send(request).timeout(timeoutDuration);
    final content = await response.stream.bytesToString();
    response.ensureSuccess(content: content);
  }

  static Future<List<GetCategoriesResponseItem>> getCategories() async {
    final request = Request('GET', Uri.parse('$server/api/v1/categories'));

    request.headers['content-type'] = 'application/json';
    request.headers['X-API-KEY'] = apiKey;

    final response = await client.send(request).timeout(timeoutDuration);
    final content = await response.stream.bytesToString();
    response.ensureSuccess(content: content);

    return Mapping.toGetCategoriesResponseItems(content);
  }

  static String getMediaFileThumbnailUrl(int id) {
    return '$server/api/v1/mediaFiles/$id/thumbnails';
  }

  static String getMediaFileUrl(int id) {
    return '$server/api/v1/mediaFiles/$id';
  }

  static Map<String, String> getHeaders() => {'X-API-KEY': apiKey};
}
