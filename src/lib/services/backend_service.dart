import 'package:logger/logger.dart';
import 'package:media_storage/data/backend/storage_status.dart';
import 'package:media_storage/data/backend/uploads.dart';
import 'package:media_storage/models/backend/upload_response.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/models/ui/dashboard_page_data.dart';
import 'package:media_storage/services/category_service.dart';

import '../models/entities/upload.dart';

class BackendService {
  final logger = Logger(printer: PrettyPrinter());

  Future<UploadBackendResponse> upload(Upload upload) async {
    logger.i('Uploading file ${upload.name} to server...');

    await Future.delayed(Duration(seconds: 3));

    logger.i('File ${upload.name} is uploaded to server successfully.');

    return UploadBackendResponse(
      id: 0,
      name: 'dummy',
      size: 0,
      categoryType: CategoryType.document,
    );
  }

  Future<List<UploadBackendResponse>> list(int limit) async {
    return uploads.take(limit).toList();
  }

  Future<DashboardPageData> getDashboardData() async {
    final data = storageStatuses.map(
      (e) => (
        category: CategoryService.get(e.categoryType),
        fileCount: e.fileCount,
        size: e.size,
      ),
    );

    final storageChartMap = Map.fromEntries(
      data.map((e) => MapEntry(e.category.name, e.size)),
    );

    final categories =
        data
            .where((e) => e.category.type != CategoryType.unoccupied)
            .map(
              (e) => DashboardPageCategory(
                name: e.category.name,
                type: e.category.type,
                icon: e.category.icon,
                color: e.category.color,
                fileCount: e.fileCount,
                size: e.size,
              ),
            )
            .toList();

    final recentUploads =
        uploads
            .take(10)
            .map(
              (e) => (upload: e, category: CategoryService.get(e.categoryType)),
            )
            .map(
              (e) => DashboardPageUpload(
                id: e.upload.id,
                name: e.upload.name,
                size: e.upload.size,
                category: DashboardPageUploadCategory(
                  name: e.category.name,
                  icon: e.category.icon,
                ),
              ),
            )
            .toList();

    return DashboardPageData(
      storageChartMap: storageChartMap,
      categories: categories,
      recentUploads: recentUploads,
    );
  }
}
