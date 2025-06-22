import 'package:flutter/material.dart';
import 'package:media_storage/api/models/get_uploads_response.dart';
import 'package:media_storage/core/services/logger.dart';
import 'package:media_storage/features/media/media_repository.dart';
import 'package:media_storage/features/upload/upload_repository.dart';

class FilesPage extends StatefulWidget {
  const FilesPage({super.key});

  @override
  State<FilesPage> createState() => _MyFilesPageState();
}

class _MyFilesPageState extends State<FilesPage> {
  // Scroll controller to detect when user scrolls to the end
  final ScrollController scrollController = ScrollController();

  // List to hold all loaded media items
  final List<GetUploadsResponseItem> uploads = [];

  // Flag to prevent multiple concurrent load requests
  bool isLoadingMore = false;

  // Flag to indicate if there's more data to load from the API
  bool hasMoreData = true;

  // Number of items to fetch per request
  final int itemsPerPage = 10;

  int? startId;

  @override
  void initState() {
    super.initState();
    loadMoreItems(); // Initial load of items when the page is first built
    scrollController.addListener(_onScroll); // Add listener for scroll events
  }

  @override
  void dispose() {
    scrollController.removeListener(
      _onScroll,
    ); // Remove listener to prevent memory leaks
    scrollController.dispose(); // Dispose the controller
    super.dispose();
  }

  // Listener for scroll events
  void _onScroll() {
    // Check if the user has scrolled to the very bottom of the list
    if (scrollController.position.pixels ==
        scrollController.position.maxScrollExtent) {
      // If there's more data to load and not already loading, trigger load
      if (!isLoadingMore && hasMoreData) {
        loadMoreItems();
      }
    }
  }

  // Method to load more items from the "API"
  Future<void> loadMoreItems() async {
    // Prevent loading if already loading or no more data is available
    if (isLoadingMore || !hasMoreData) return;

    setState(() {
      isLoadingMore = true; // Set loading flag to true
    });

    try {
      // Simulate API call with pagination
      final newItems = await loadUploads(startId: startId, limit: itemsPerPage);

      if (newItems.isEmpty) {
        hasMoreData = false; // No more data to load
      }

      setState(() {
        uploads.addAll(newItems); // Add new items to the existing list
        isLoadingMore = false; // Reset loading flag
        startId = uploads.last.id; // Update start ID for next fetch
      });
    } catch (e) {
      // Handle error during data fetching
      logger.e('Error loading more items: $e');
      setState(() {
        isLoadingMore = false; // Reset loading flag even on error
      });
    }
  }

  // Simulated asynchronous method to fetch paginated data
  Future<List<GetUploadsResponseItem>> loadUploads({
    required int? startId,
    required int limit,
  }) {
    return UploadRepository.getUploads(startId: startId, limit: limit);
  }

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      // Allow this page to scroll
      controller: scrollController, // Attach the scroll controller
      padding: const EdgeInsets.all(24.0),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Text(
            'My Uploaded Files',
            style: TextStyle(
              fontSize: 24,
              fontWeight: FontWeight.bold,
              color: Color(0xFF374151), // gray-800
            ),
          ),
          const SizedBox(height: 16),
          // Filter/Sort options could go here
          Row(
            key: const ValueKey('searchFilterRow'), // Added a key to the Row
            children: [
              Flexible(
                // Changed from Expanded
                child: TextField(
                  decoration: InputDecoration(
                    hintText: 'Search files...',
                    prefixIcon: const Icon(Icons.search),
                    border: OutlineInputBorder(
                      borderRadius: BorderRadius.circular(12.0),
                      borderSide: BorderSide.none,
                    ),
                    filled: true,
                    fillColor: Colors.grey.shade100,
                    contentPadding: const EdgeInsets.symmetric(vertical: 0),
                  ),
                ),
              ),
              const SizedBox(width: 12),
              Container(
                padding: const EdgeInsets.all(8.0),
                decoration: BoxDecoration(
                  color: Colors.indigo.shade100,
                  borderRadius: BorderRadius.circular(12.0),
                ),
                child: const Icon(Icons.filter_list, color: Colors.indigo),
              ),
            ],
          ),
          const SizedBox(height: 24),
          // Display the GridView based on the _GetUploadsResponseItems list
          GridView.builder(
            shrinkWrap: true, // Important: GridView takes only necessary space
            physics:
                const NeverScrollableScrollPhysics(), // Disables GridView's own scrolling (parent handles it)
            gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
              crossAxisCount: 2, // 2 columns
              crossAxisSpacing: 16.0,
              mainAxisSpacing: 16.0,
              childAspectRatio: 1.0, // Square items
            ),
            itemCount:
                uploads.length +
                (isLoadingMore
                    ? 1
                    : 0), // Add 1 for loading indicator if loading
            itemBuilder: (context, index) {
              // If it's the last item and we are loading more, show a CircularProgressIndicator
              if (index == uploads.length && isLoadingMore) {
                return const Center(child: CircularProgressIndicator());
              }

              // Otherwise, build the media item
              final item = uploads[index];
              return Container(
                decoration: BoxDecoration(
                  color: const Color(0xFFE5E7EB), // gray-200
                  borderRadius: BorderRadius.circular(8.0),
                  boxShadow: [
                    BoxShadow(
                      color: Colors.black12,
                      blurRadius: 2,
                      offset: const Offset(0, 1),
                    ),
                  ],
                ),
                child: Stack(
                  fit: StackFit.expand,
                  children: [
                    ClipRRect(
                      borderRadius: BorderRadius.circular(8.0),
                      child: Image.network(
                        MediaRepository.getMediaFileThumbnailUrl(
                          item.mediaFile!.id,
                        ),
                        fit: BoxFit.cover,
                        errorBuilder:
                            (context, error, stackTrace) => const Center(
                              child: Icon(
                                Icons.broken_image,
                                color: Colors.grey,
                              ),
                            ),
                        loadingBuilder: (context, child, loadingProgress) {
                          if (loadingProgress == null) return child;
                          return Center(
                            child: CircularProgressIndicator(
                              value:
                                  loadingProgress.expectedTotalBytes != null
                                      ? loadingProgress.cumulativeBytesLoaded /
                                          loadingProgress.expectedTotalBytes!
                                      : null,
                            ),
                          );
                        },
                      ),
                    ),
                    Positioned(
                      bottom: 8,
                      left: 8,
                      child: Container(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 8,
                          vertical: 4,
                        ),
                        decoration: BoxDecoration(
                          color: Colors.black.withValues(alpha: 0.5),
                          borderRadius: BorderRadius.circular(99.0),
                        ),
                        child: Text(
                          item.name,
                          style: const TextStyle(
                            color: Colors.white,
                            fontSize: 10,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ),
                    ),
                  ],
                ),
              );
            },
          ),
          if (!hasMoreData && uploads.isNotEmpty)
            const Padding(
              padding: EdgeInsets.all(16.0),
              child: Center(
                child: Text(
                  'You have reached the end of your files.',
                  style: TextStyle(color: Colors.grey),
                ),
              ),
            ),
          const SizedBox(height: 24),
          SizedBox(
            width: double.infinity,
            child: ElevatedButton(
              onPressed: () {
                // Clear existing items and reset pagination for a full refresh
                setState(() {
                  uploads.clear();
                  startId = null;
                  hasMoreData = true;
                  isLoadingMore =
                      false; // Ensure this is false before reloading
                });
                loadMoreItems(); // Re-fetch data from the beginning
              },
              style: ElevatedButton.styleFrom(
                backgroundColor: const Color(0xFFE5E7EB),
                padding: const EdgeInsets.symmetric(vertical: 16),
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(8.0),
                ),
                elevation: 0,
              ),
              child: const Text(
                'Refresh Files',
                style: TextStyle(
                  fontSize: 16,
                  fontWeight: FontWeight.w600,
                  color: Color(0xFF4B5563),
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}
