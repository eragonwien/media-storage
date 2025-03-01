import 'package:media_storage/models/category_type.dart';

class StorageStatus {
  final CategoryType categoryType;
  final int fileCount;
  final double size;

  StorageStatus({
    required this.categoryType,
    required this.fileCount,
    required this.size,
  });
}
