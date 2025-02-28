import 'package:media_storage/models/backend/storage_status.dart';
import 'package:media_storage/models/category_type.dart';

final List<StorageStatus> storageStatuses = [
  StorageStatus(categoryType: CategoryType.document, sizePercentage: 10),
  StorageStatus(categoryType: CategoryType.image, sizePercentage: 20),
  StorageStatus(categoryType: CategoryType.video, sizePercentage: 35),
  StorageStatus(categoryType: CategoryType.music, sizePercentage: 15),
  StorageStatus(categoryType: CategoryType.unoccupied, sizePercentage: 20),
];
