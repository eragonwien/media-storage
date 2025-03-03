import 'dart:async';
import 'dart:convert';

import 'package:http/http.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/configuration.dart';
import 'package:media_storage/models/backend/initialize_upload_request.dart';
import 'package:media_storage/models/backend/initialize_upload_response.dart';
import 'package:media_storage/models/upload_state.dart';
import 'package:media_storage/pages/shared/extensions.dart';
import 'package:media_storage/pages/shared/logger.dart';
import 'package:media_storage/pages/shared/services/crypto_service.dart';

class UploadService {
  static final timeoutDuration = Duration(seconds: 2);
  static Future<bool> process(XFile file) async {
    final client = Client();

    try {
      // Initializes a new upload.
      final upload = await initialize(file, client);

      // Upload not required due to duplication.
      if (upload.state == UploadState.duplication) {
        logger.i('Upload ${upload.id} is marked as duplication');
        return true;
      }

      await setContent(upload.id, file, client);
      await complete(upload.id, client);

      return true;
    } on TimeoutException {
      logger.e('Timeout on processing file ${file.name}');
    } catch (exception) {
      logger.e(
        'Error occurred on processing file ${file.name}',
        error: exception,
      );
    } finally {
      client.close();
    }

    return false;
  }

  static Future<InitializeUploadResponse> initialize(
    XFile file,
    Client client,
  ) async {
    final request = Request(
      'POST',
      Uri.parse('$server/api/v1/uploads/initialize'),
    );
    final headers = {'content-type': 'application/json', 'X-API-KEY': apiKey};

    request.headers.addAll(headers);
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

  static setContent(int uploadId, XFile file, Client client) async {
    final request = MultipartRequest(
      'POST',
      Uri.parse('$server/api/v1/uploads/$uploadId/content'),
    );
    final headers = {'X-API-KEY': apiKey};

    request.headers.addAll(headers);
    request.files.add(await MultipartFile.fromPath('file', file.path));

    final response = await client.send(request).timeout(timeoutDuration);
    final content = await response.stream.bytesToString();
    response.ensureSuccess(content: content);
  }

  static Future<void> complete(int uploadId, Client client) async {
    final request = Request(
      'POST',
      Uri.parse('$server/api/v1/uploads/$uploadId/complete'),
    );
    final headers = {'content-type': 'application/json', 'X-API-KEY': apiKey};

    request.headers.addAll(headers);

    final response = await client.send(request).timeout(timeoutDuration);
    final content = await response.stream.bytesToString();
    response.ensureSuccess(content: content);
  }
}
