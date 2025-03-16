import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/pages/shared/services/backend_service.dart';
import 'package:media_storage/pages/shared/widgets/error_placeholder.dart';
import 'package:media_storage/pages/upload_history/models/upload_history_page_item.dart';

class MediaFilePage extends StatelessWidget {
  const MediaFilePage({
    super.key,
    required this.mediaFile,
    required this.categoryType,
  });

  final UploadHistoryPageItemMediaFile mediaFile;
  final CategoryType categoryType;

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      automaticallyImplyLeading: Navigator.canPop(context),
      actions: [IconButton(onPressed: () {}, icon: Icon(Icons.cast))],
      actionsPadding: EdgeInsets.only(right: 8.0),
    ),
    body: MediaFilePageBody(mediaFile: mediaFile, categoryType: categoryType),
    bottomNavigationBar: BottomAppBar(
      child: Row(
        mainAxisSize: MainAxisSize.max,
        mainAxisAlignment: MainAxisAlignment.spaceAround,
        children: [
          IconButton(onPressed: () {}, icon: Icon(Icons.share)),
          IconButton(onPressed: () {}, icon: Icon(Icons.favorite_border)),
          IconButton(onPressed: () {}, icon: Icon(Icons.download)),
          IconButton(onPressed: () {}, icon: Icon(Icons.delete)),
        ],
      ),
    ),
  );
}

class MediaFilePageBody extends StatelessWidget {
  const MediaFilePageBody({
    super.key,
    required this.mediaFile,
    required this.categoryType,
  });

  final UploadHistoryPageItemMediaFile mediaFile;
  final CategoryType categoryType;

  @override
  Widget build(BuildContext context) {
    switch (categoryType) {
      case CategoryType.image:
        return MediaFilePageBodyImage(mediaFile: mediaFile);
      case CategoryType.none:
      case CategoryType.document:
      case CategoryType.audio:
      case CategoryType.video:
      case CategoryType.other:
      case CategoryType.unoccupied:
        return MediaFilePageBodyNotSupportedPlaceholder();
    }
  }
}

class MediaFilePageBodyImage extends StatelessWidget {
  const MediaFilePageBodyImage({super.key, required this.mediaFile});

  final UploadHistoryPageItemMediaFile mediaFile;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: InteractiveViewer(
        child: Image.network(
          BackendService.getMediaFileUrl(mediaFile.id),
          headers: BackendService.getHeaders(),
          fit: BoxFit.fill,
          errorBuilder:
              (context, error, stackTrace) => ErrorPlaceholder(
                message: 'Unable to load image',
                error: error,
              ),
        ),
      ),
    );
  }
}

class MediaFilePageBodyNotSupportedPlaceholder extends StatelessWidget {
  const MediaFilePageBodyNotSupportedPlaceholder({super.key});

  @override
  Widget build(BuildContext context) {
    return const Center(child: Text('No preview available'));
  }
}
