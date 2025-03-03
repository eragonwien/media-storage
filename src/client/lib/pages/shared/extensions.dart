import 'package:http/http.dart';

extension StreamedResponseExtensions on StreamedResponse {
  void ensureSuccess({required String content}) {
    if (statusCode != 200) {
      throw 'Server returns status code $statusCode: $content';
    }
  }
}
