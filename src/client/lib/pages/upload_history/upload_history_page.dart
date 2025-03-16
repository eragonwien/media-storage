import 'package:flutter/material.dart';
import 'package:media_storage/pages/shared/services/backend_service.dart';
import 'package:media_storage/pages/shared/widgets/error_placeholder.dart';
import 'package:media_storage/pages/upload_history/models/upload_history_page_item.dart';
import 'package:media_storage/pages/upload_history/services/upload_history_page_service.dart';

class UploadHistoryPage extends StatefulWidget {
  const UploadHistoryPage({super.key});

  @override
  State<UploadHistoryPage> createState() => _UploadHistoryPageState();
}

class _UploadHistoryPageState extends State<UploadHistoryPage> {
  static const limit = 20;
  late Future<List<UploadHistoryPageItem>> dataFuture;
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
      body: Padding(
        padding: const EdgeInsets.all(8.0),
        child: RefreshIndicator(
          onRefresh: onRefresh,
          child: GridView.builder(
            controller: scrollController,
            gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
              crossAxisCount: 1,
              mainAxisSpacing: 8,
              crossAxisSpacing: 8,
            ),
            itemCount: items.length,
            itemBuilder: (context, index) {
              if (index < items.length) {
                final item = items.elementAt(index);

                return Card(
                  child: Padding(
                    padding: const EdgeInsets.all(16.0),
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        ListTile(
                          leading: Icon(item.category.icon),
                          title: Text(
                            item.name,
                            overflow: TextOverflow.ellipsis,
                            maxLines: 1,
                          ),
                          trailing: IconButton(
                            onPressed:
                                () => onItemMoreButtonPressed(
                                  context: context,
                                  item: item,
                                ),
                            icon: Icon(Icons.more_vert),
                          ),
                        ),
                        UploadHistoryPageThumbnail(mediaFile: item.mediaFile),
                      ],
                    ),
                  ),
                );
              }

              return Center(child: CircularProgressIndicator());
            },
          ),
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

  void onItemMoreButtonPressed({
    required BuildContext context,
    required UploadHistoryPageItem item,
  }) {
    showBottomSheet(
      context: context,
      builder: (BuildContext context) {
        return Padding(
          padding: const EdgeInsets.all(8.0),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.start,
            mainAxisSize: MainAxisSize.min,
            children: [
              ListTile(
                leading: UploadHistoryPageThumbnail(mediaFile: item.mediaFile),
                title: Text(
                  item.name,
                  overflow: TextOverflow.ellipsis,
                  maxLines: 1,
                ),
                trailing: IconButton(
                  onPressed: () => Navigator.pop(context),
                  icon: Icon(Icons.close),
                ),
              ),
              Divider(),
              ListTile(leading: Icon(Icons.download), title: Text('Download')),
              ListTile(leading: Icon(Icons.delete), title: Text('Delete')),
            ],
          ),
        );
      },
    );
  }
}

class UploadHistoryPageThumbnail extends StatelessWidget {
  const UploadHistoryPageThumbnail({super.key, required this.mediaFile});
  final UploadHistoryPageItemMediaFile? mediaFile;

  @override
  Widget build(BuildContext context) {
    if (mediaFile == null) return Placeholder();

    return Expanded(
      child: Image.network(
        BackendService.getMediaThumbnailUrl(mediaFile!.id),
        fit: BoxFit.cover,
        errorBuilder:
            (context, error, stackTrace) => ErrorPlaceholder(
              message: 'Unable to load thumbnail',
              error: error,
            ),
      ),
    );
  }
}
