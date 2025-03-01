import 'package:crypto/crypto.dart';
import 'package:image_picker/image_picker.dart';

class CryptoService {
  static Future<String> hashFileContent(XFile file) async {
    final bytes = await file.readAsBytes();
    return sha256.convert(bytes).toString();
  }
}
