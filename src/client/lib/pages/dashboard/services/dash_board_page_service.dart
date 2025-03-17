import 'package:media_storage/pages/dashboard/models/dashboard_page_data.dart';
import 'package:media_storage/pages/shared/services/backend_service.dart';
import 'package:media_storage/pages/shared/services/category_service.dart';

class DashboardPageService {
  static Future<DashboardPageData> get() async {
    final backendCategories = await BackendService.getCategories();
    final backendUploads = await BackendService.getUploads(limit: 5);

    final categories =
        backendCategories
            .map(
              (e) => DashboardPageCategory(
                name: CategoryService.getName(e.type),
                type: e.type,
                icon: CategoryService.getIcon(e.type),
                fileCount: e.fileCount,
                size: e.size,
              ),
            )
            .toList();

    final recentUploads =
        backendUploads
            .map(
              (e) => DashboardPageUpload(
                id: e.id,
                name: e.name,
                size: e.size,
                category: DashboardPageUploadCategory(
                  name: CategoryService.getName(e.category.type),
                  icon: CategoryService.getIcon(e.category.type),
                  type: e.category.type,
                ),
                mediaFile: DashboardPageUploadMediaFile(
                  id: e.mediaFile!.id,
                  fileName: e.mediaFile!.filename,
                  contentType: e.mediaFile!.contentType,
                ),
              ),
            )
            .toList();

    return DashboardPageData(
      categories: categories,
      recentUploads: recentUploads,
    );
  }
}
