import 'dart:io';

import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/pages/shared/services/backend_service.dart';
import 'package:media_storage/pages/shared/widgets/error_placeholder.dart';
import 'package:video_player/video_player.dart';

class MediaFilePage extends StatelessWidget {
  const MediaFilePage({super.key, required this.mediaFile});

  final MediaFilePageModel mediaFile;

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      automaticallyImplyLeading: Navigator.canPop(context),
      actions: [IconButton(onPressed: () {}, icon: Icon(Icons.cast))],
      actionsPadding: EdgeInsets.only(right: 8.0),
    ),
    body: MediaFilePageBody(mediaFile: mediaFile),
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
  const MediaFilePageBody({super.key, required this.mediaFile});

  final MediaFilePageModel mediaFile;
  @override
  Widget build(BuildContext context) {
    switch (mediaFile.categoryType) {
      case CategoryType.image:
        return MediaFilePageBodyImage(mediaFile: mediaFile);
      case CategoryType.none:
      case CategoryType.document:
      case CategoryType.audio:
      case CategoryType.video:
        return MediaFilePageBodyVideo(mediaFile: mediaFile);
      case CategoryType.other:
      case CategoryType.unoccupied:
        return MediaFilePageBodyNotSupportedPlaceholder();
    }
  }
}

class MediaFilePageBodyImage extends StatelessWidget {
  const MediaFilePageBodyImage({super.key, required this.mediaFile});

  final MediaFilePageModel mediaFile;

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

class MediaFilePageBodyVideo extends StatefulWidget {
  const MediaFilePageBodyVideo({super.key, required this.mediaFile});

  final MediaFilePageModel mediaFile;

  @override
  State<MediaFilePageBodyVideo> createState() => _MediaFilePageBodyVideoState();
}

class _MediaFilePageBodyVideoState extends State<MediaFilePageBodyVideo> {
  late VideoPlayerController videoController;
  late Future<void> _initializeVideoPlayerFuture;

  @override
  void initState() {
    super.initState();
    videoController = VideoPlayerController.networkUrl(
      Uri.parse(BackendService.getMediaFileUrl(widget.mediaFile.id)),
      httpHeaders: BackendService.getHeaders(),
    );
    _initializeVideoPlayerFuture = videoController.initialize();
    videoController.play();
  }

  @override
  void dispose() {
    videoController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return FutureBuilder(
      future: _initializeVideoPlayerFuture,
      builder: (context, snapshot) {
        if (snapshot.connectionState == ConnectionState.done) {
          return Center(
            child: AspectRatio(
              aspectRatio: videoController.value.aspectRatio,
              child: VideoPlayer(videoController),
            ),
          );
        }

        return Center(child: CircularProgressIndicator());
      },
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

class MediaFilePageModel {
  final int id;
  final CategoryType categoryType;

  MediaFilePageModel({required this.id, required this.categoryType});
}
