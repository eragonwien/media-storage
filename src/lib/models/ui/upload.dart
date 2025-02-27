import 'package:media_storage/data/ui/categories.dart';
import 'package:media_storage/models/backend/upload_response.dart';
import 'package:media_storage/models/ui/category.dart';

class Upload {
  final int id;
  final String name;
  final double size;
  final Category category;

  Upload({
    required this.id,
    required this.name,
    required this.size,
    required this.category,
  });

  static fromBackendResponse(UploadBackendResponse response) {
    return Upload(
      id: response.id,
      name: response.name,
      size: response.size,
      category:
          categories
              .where((element) => element.type == response.categoryType)
              .first,
    );
  }
}
