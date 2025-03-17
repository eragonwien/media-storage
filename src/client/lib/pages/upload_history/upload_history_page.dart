import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/pages/media_file_page/media_file_page.dart';
import 'package:media_storage/pages/shared/logger.dart';
import 'package:media_storage/pages/shared/routing.dart';
import 'package:media_storage/pages/shared/services/backend_service.dart';
import 'package:media_storage/pages/shared/services/category_service.dart';
import 'package:media_storage/pages/upload_history/models/upload_history_page_item.dart';
import 'package:media_storage/pages/upload_history/services/upload_history_page_service.dart';

class UploadHistoryPage extends StatefulWidget {
  const UploadHistoryPage({super.key});

  @override
  State<UploadHistoryPage> createState() => _UploadHistoryPageState();
}

class _UploadHistoryPageState extends State<UploadHistoryPage> {
  static const limit = 20;
  List<UploadHistoryPageItem> items = [];
  int? startId;
  bool loading = false;
  bool hasMore = true;
  final scrollController = ScrollController();

  @override
  void initState() {
    super.initState();
    loadData();
    scrollController.addListener(onScroll);
  }

  @override
  void dispose() {
    scrollController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('Upload history'),
        automaticallyImplyLeading: Navigator.canPop(context),
      ),
      body: RefreshIndicator(
        onRefresh: onRefresh,
        child: GridView.builder(
          controller: scrollController,
          gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
            crossAxisCount: 2,
            mainAxisSpacing: 8,
            crossAxisSpacing: 8,
          ),
          padding: const EdgeInsets.all(20),
          itemCount: items.length,
          itemBuilder: (context, index) {
            if (index < items.length) {
              final item = items.elementAt(index);
              return UploadHistoryPageBodyGridTile(mediaFile: item.mediaFile);
            }

            return Center(child: CircularProgressIndicator());
          },
        ),
      ),
    );
  }

  Future<void> loadData() async {
    if (!hasMore) return;
    if (loading) return;

    setState(() => loading = true);

    final data = await UploadHistoryPageService.get(
      startId: startId,
      limit: limit,
    );

    if (data.isNotEmpty) {
      setState(() {
        items.addAll(data);
        startId = data.last.id;
        hasMore = true;
      });
    } else {
      setState(() => hasMore = false);
    }

    setState(() => loading = false);
  }

  void onScroll() {
    if (!hasMore) return;
    if (loading) return;

    if (scrollController.position.pixels ==
        scrollController.position.maxScrollExtent) {
      loadData();
    }
  }

  Future<void> onRefresh() async {
    if (loading) return;

    // Reset state.
    setState(() => items.clear());
    setState(() => startId = null);
    setState(() => hasMore = true);

    // Wait at least 1s.
    await Future.wait([loadData(), Future.delayed(Duration(seconds: 1))]);
  }
}

class UploadHistoryPageBodyGridTile extends StatelessWidget {
  const UploadHistoryPageBodyGridTile({super.key, required this.mediaFile});
  final UploadHistoryPageItemMediaFile? mediaFile;

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: () => onTap(context: context, mediaFile: mediaFile),
      child: UploadHistoryPageBodyGridTileThumbnail(mediaFile: mediaFile),
    );
  }

  void onTap({
    required BuildContext context,
    required UploadHistoryPageItemMediaFile? mediaFile,
  }) {
    if (mediaFile == null) return;

    Routing.push(
      context,
      (context) => MediaFilePage(
        mediaFile: MediaFilePageModel(
          id: mediaFile.id,
          categoryType: mediaFile.categoryType,
        ),
      ),
    );
  }
}

class UploadHistoryPageBodyGridTileThumbnail extends StatelessWidget {
  const UploadHistoryPageBodyGridTileThumbnail({
    super.key,
    required this.mediaFile,
  });
  final UploadHistoryPageItemMediaFile? mediaFile;

  @override
  Widget build(BuildContext context) {
    if (mediaFile == null) return Placeholder();

    switch (mediaFile!.categoryType) {
      case CategoryType.image:
      case CategoryType.video:
        return UploadHistoryPageBodyGridTileImageThumbnail(
          mediaFile: mediaFile!,
        );
      case CategoryType.none:
      case CategoryType.document:
      case CategoryType.audio:
      case CategoryType.other:
      case CategoryType.unoccupied:
        return UploadHistoryPageBodyGridTileThumbnailPlaceholder(
          mediaFile: mediaFile!,
        );
    }
  }
}

class UploadHistoryPageBodyGridTileImageThumbnail extends StatelessWidget {
  const UploadHistoryPageBodyGridTileImageThumbnail({
    super.key,
    this.onTap,
    required this.mediaFile,
  });

  final Function()? onTap;
  final UploadHistoryPageItemMediaFile mediaFile;

  @override
  Widget build(BuildContext context) => Image.network(
    BackendService.getMediaFileThumbnailUrl(mediaFile.id),
    headers: BackendService.getHeaders(),
    fit: BoxFit.cover,
    errorBuilder: (context, error, stackTrace) {
      logger.e(
        'Failed to load thumbnail image for ${mediaFile.filename}',
        error: error,
      );
      return UploadHistoryPageBodyGridTileThumbnailPlaceholder(
        mediaFile: mediaFile,
      );
    },
  );
}

class UploadHistoryPageBodyGridTileThumbnailPlaceholder
    extends StatelessWidget {
  const UploadHistoryPageBodyGridTileThumbnailPlaceholder({
    super.key,
    required this.mediaFile,
  });

  final UploadHistoryPageItemMediaFile mediaFile;

  @override
  Widget build(BuildContext context) => Container(
    color: Colors.grey.shade200,
    padding: const EdgeInsets.all(8.0),
    child: Column(
      mainAxisAlignment: MainAxisAlignment.center,
      crossAxisAlignment: CrossAxisAlignment.center,
      children: [
        SizedBox(
          height: 50,
          width: 50,
          child: FittedBox(
            fit: BoxFit.cover,
            child: Icon(CategoryService.getIcon(mediaFile.categoryType)),
          ),
        ),
        Text(mediaFile.filename, overflow: TextOverflow.ellipsis),
      ],
    ),
  );
}
