import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/pages/shared/logger.dart';
import 'package:media_storage/pages/shared/services/mapping.dart';

class GetCategoriesResponseItem {
  final int id;
  final CategoryType type;
  final int fileCount;
  final double size;

  GetCategoriesResponseItem({
    required this.id,
    required this.type,
    required this.fileCount,
    required this.size,
  });

  static GetCategoriesResponseItem fromMap(Map<String, dynamic> map) {
    return GetCategoriesResponseItem(
      id: map['id'].toInt(),
      type: Mapping.toCategoryType(map['type']),
      fileCount: map['fileCount'].toInt(),
      size: map['size'].toDouble(),
    );
  }
}
