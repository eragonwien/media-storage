import 'package:media_storage/models/backend/storage_status.dart';
import 'package:media_storage/models/category_type.dart';

final List<StorageStatus> storageStatuses = [
  StorageStatus(categoryType: CategoryType.document, fileCount: 10, size: 10),
  StorageStatus(categoryType: CategoryType.image, fileCount: 20, size: 20),
  StorageStatus(categoryType: CategoryType.video, fileCount: 35, size: 35),
  StorageStatus(categoryType: CategoryType.music, fileCount: 15, size: 15),
  StorageStatus(categoryType: CategoryType.unoccupied, fileCount: 20, size: 20),
];
