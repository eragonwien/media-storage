import 'package:http/http.dart';

extension StreamedResponseExtensions on StreamedResponse {
  void ensureSuccess({required String content}) {
    if (statusCode != 200) {
      throw 'Server returns status code $statusCode: $content';
    }
  }
}

extension DoubleExtensions on double {
  String toDisplaySize() {
    const kb = 1000;
    const mb = kb * 1000;
    const gb = mb * 1000;

    if (this > gb) {
      return '${(this / gb).toStringAsFixed(2)} GB';
    }
    if (this > mb) {
      return '${(this / mb).toStringAsFixed(2)} MB';
    }

    if (this > kb) {
      return '${(this / kb).toStringAsFixed(2)} KB';
    }

    if (this == 0) {
      return '';
    }

    return '${toStringAsFixed(2)} B';
  }
}
