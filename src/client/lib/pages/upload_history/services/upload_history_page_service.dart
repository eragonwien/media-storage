import 'package:media_storage/pages/shared/services/backend_service.dart';
import 'package:media_storage/pages/shared/services/category_service.dart';
import 'package:media_storage/pages/upload_history/models/upload_history_page_item.dart';

class UploadHistoryPageService {
  static Future<List<UploadHistoryPageItem>> get({
    int? startId,
    required int limit,
  }) async {
    final backendUploads = await BackendService.getUploads(
      startId: startId,
      limit: limit,
    );

    final recentUploads =
        backendUploads
            .map(
              (e) => UploadHistoryPageItem(
                id: e.id,
                name: e.name,
                size: e.size,
                category: UploadHistoryPageItemCategory(
                  name: CategoryService.getName(e.category.type),
                  type: e.category.type,
                  icon: CategoryService.getIcon(e.category.type),
                ),
                mediaFile:
                    e.mediaFile != null
                        ? UploadHistoryPageItemMediaFile(
                          id: e.mediaFile!.id,
                          filename: e.mediaFile!.filename,
                          contentType: e.mediaFile!.contentType,
                          categoryType: e.category.type,
                        )
                        : null,
              ),
            )
            .toList();

    return recentUploads;
  }
}
