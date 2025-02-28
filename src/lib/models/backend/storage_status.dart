import 'package:media_storage/models/category_type.dart';

class StorageStatus {
  final CategoryType categoryType;
  final double sizePercentage;

  StorageStatus({required this.categoryType, required this.sizePercentage});
}
