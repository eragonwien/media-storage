import 'dart:async';
import 'dart:io';
import 'dart:math';

import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/api/models/get_uploads_response.dart';
import 'package:media_storage/api/models/storage_usage_response.dart';
import 'package:media_storage/api/models/upload_state.dart';
import 'package:media_storage/core/http_overrides.dart';
import 'package:media_storage/core/services/logger.dart';
import 'package:media_storage/features/files/files_page.dart';
import 'package:media_storage/features/media/media_repository.dart';
import 'package:media_storage/features/storage/storage_repository.dart';
import 'package:media_storage/features/upload/upload_page.dart';
import 'package:media_storage/features/upload/upload_repository.dart';

import 'features/settings/settings_page.dart';

void main() {
  HttpOverrides.global = AppHttpOverrides();
  runApp(const MediaStorageApp());
}

class MediaStorageApp extends StatelessWidget {
  const MediaStorageApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Media Storage App',
      theme: ThemeData(
        primarySwatch: Colors.indigo,
        fontFamily:
            'Inter', // Assuming Inter font is available or custom loaded
        visualDensity: VisualDensity.adaptivePlatformDensity,
        appBarTheme: const AppBarTheme(
          backgroundColor: Colors.white,
          foregroundColor: Color(0xFF374151), // gray-800
          elevation: 0,
          titleTextStyle: TextStyle(
            fontSize: 24,
            fontWeight: FontWeight.bold,
            color: Color(0xFF374151),
          ),
        ),
      ),
      home: const MediaStorageHomePage(),
    );
  }
}

class MediaStorageHomePage extends StatefulWidget {
  const MediaStorageHomePage({super.key});

  @override
  State<MediaStorageHomePage> createState() => _MediaStorageHomePageState();
}

class _MediaStorageHomePageState extends State<MediaStorageHomePage> {
  int _selectedIndex = 0; // For bottom navigation bar
  late PageController _pageController;

  @override
  void initState() {
    super.initState();
    _pageController = PageController(initialPage: _selectedIndex);
  }

  @override
  void dispose() {
    _pageController.dispose();
    super.dispose();
  }

  void onItemTapped(int index) {
    setState(() {
      _selectedIndex = index;
      _pageController.animateToPage(
        index,
        duration: const Duration(milliseconds: 300),
        curve: Curves.ease,
      );
    });
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: const Color(
        0xFFF0F2F5,
      ), // Corresponds to Tailwind's bg-gray-100/bg-gray-50
      body: Center(
        child: Container(
          width:
              MediaQuery.of(context).size.width > 400
                  ? 400
                  : MediaQuery.of(context).size.width *
                      0.95, // Max width for mobile frame
          height:
              MediaQuery.of(context).size.height > 800
                  ? 800
                  : MediaQuery.of(context).size.height *
                      0.95, // Max height for mobile frame
          decoration: BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.circular(
              40.0,
            ), // Rounded corners for the phone frame
            boxShadow: [
              BoxShadow(
                color: Colors.black.withValues(alpha: 0.15),
                blurRadius: 30,
              ),
            ],
          ),
          child: Column(
            children: [
              // Notch simulation
              Container(
                margin: const EdgeInsets.only(top: 12.0),
                width: 120,
                height: 24,
                decoration: const BoxDecoration(
                  color: Colors.black,
                  borderRadius: BorderRadius.only(
                    bottomLeft: Radius.circular(16.0),
                    bottomRight: Radius.circular(16.0),
                  ),
                ),
              ),
              // Header
              MediaStorageHomePageHeader(),
              // Main Content Area
              Expanded(
                child: PageView(
                  controller: _pageController,
                  onPageChanged: (index) {
                    setState(() {
                      _selectedIndex = index;
                    });
                  },
                  children: [
                    MediaStorageHomePageContent(
                      navigateToMyFilesPage: () => onItemTapped(2),
                    ), // The original home content
                    const UploadPage(), // New Upload page
                    const FilesPage(), // New My Files page (using existing GridView)
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
      bottomNavigationBar: Container(
        decoration: BoxDecoration(
          color: Colors.white,
          boxShadow: [
            BoxShadow(
              color: Colors.black12,
              blurRadius: 10,
              offset: const Offset(0, -5),
            ),
          ],
          borderRadius: const BorderRadius.only(
            bottomLeft: Radius.circular(35.0), // Rounded bottom corners
            bottomRight: Radius.circular(35.0),
          ),
        ),
        padding: const EdgeInsets.only(
          bottom: 16.0,
        ), // Add padding for bottom frame curve
        child: ClipRRect(
          borderRadius: const BorderRadius.only(
            bottomLeft: Radius.circular(35.0),
            bottomRight: Radius.circular(35.0),
          ),
          child: BottomNavigationBar(
            currentIndex: _selectedIndex,
            onTap: onItemTapped,
            backgroundColor: Colors.white,
            selectedItemColor: const Color(0xFF4F46E5), // indigo-600
            unselectedItemColor: const Color(0xFF6B7280), // gray-500
            showSelectedLabels: true,
            showUnselectedLabels: true,
            selectedLabelStyle: const TextStyle(
              fontSize: 10,
              fontWeight: FontWeight.w600,
            ),
            unselectedLabelStyle: const TextStyle(fontSize: 10),
            items: const <BottomNavigationBarItem>[
              BottomNavigationBarItem(
                icon: Icon(Icons.home_outlined, size: 28),
                label: 'Home',
              ),
              BottomNavigationBarItem(
                icon: Icon(Icons.cloud_upload_outlined, size: 28),
                label: 'Upload',
              ),
              BottomNavigationBarItem(
                icon: Icon(Icons.folder_open_outlined, size: 28),
                label: 'My Files',
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class MediaStorageHomePageContent extends StatefulWidget {
  const MediaStorageHomePageContent({
    super.key,
    required this.navigateToMyFilesPage,
  });

  final void Function() navigateToMyFilesPage;

  @override
  State<MediaStorageHomePageContent> createState() =>
      _MediaStorageHomePageContentState();
}

class _MediaStorageHomePageContentState
    extends State<MediaStorageHomePageContent> {
  late Future<List<GetUploadsResponseItem>> recentUploadsFuture;

  @override
  void initState() {
    super.initState();
    recentUploadsFuture = loadRecentUploads();
  }

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      padding: const EdgeInsets.all(24.0),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // Upload Section
          UploadSection(),
          const SizedBox(height: 32),

          // Recently Uploaded Section
          const Text(
            'Recently Uploaded',
            style: TextStyle(
              fontSize: 20,
              fontWeight: FontWeight.w600,
              color: Color(0xFF374151), // gray-800
            ),
          ),
          const SizedBox(height: 16),
          FutureBuilder<List<GetUploadsResponseItem>>(
            future: recentUploadsFuture,
            builder: (context, snapshot) {
              if (snapshot.connectionState == ConnectionState.waiting) {
                // Show a loading indicator while data is being fetched
                return const Center(child: CircularProgressIndicator());
              } else if (snapshot.hasError) {
                // Show an error message if something went wrong
                return Center(
                  child: Column(
                    children: [
                      const Icon(Icons.error, color: Colors.red, size: 48),
                      const SizedBox(height: 8),
                      Text(
                        'Error: ${snapshot.error}',
                        textAlign: TextAlign.center,
                      ),
                      ElevatedButton(
                        onPressed: () {
                          setState(() {
                            recentUploadsFuture =
                                loadRecentUploads(); // Retry fetching
                          });
                        },
                        child: const Text('Retry'),
                      ),
                    ],
                  ),
                );
              } else if (!snapshot.hasData || snapshot.data!.isEmpty) {
                // Show a message if no data is available
                return const Center(child: Text('No media items found.'));
              } else {
                // Data has been successfully fetched, display the GridView
                final List<GetUploadsResponseItem> recentUploads =
                    snapshot.data!;
                // Limit to a maximum of 5 items
                final int itemCount = min(recentUploads.length, 5);

                return GridView.builder(
                  shrinkWrap: true,
                  physics:
                      const NeverScrollableScrollPhysics(), // Disable scrolling for inner GridView
                  gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                    crossAxisCount: 2, // 2 columns for mobile
                    crossAxisSpacing: 16.0,
                    mainAxisSpacing: 16.0,
                    childAspectRatio: 1.0, // Square items
                  ),
                  itemCount: itemCount, // Number of placeholder items
                  itemBuilder: (context, index) {
                    final item = recentUploads[index];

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
                              item.image!,
                              headers: MediaRepository.getHeaders(),
                              fit: BoxFit.cover,
                              errorBuilder:
                                  (context, error, stackTrace) => Center(
                                    child: Icon(Icons.broken_image),
                                  ), // Fallback for image loading errors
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
                                ),
                              ),
                            ),
                          ),
                        ],
                      ),
                    );
                  },
                );
              }
            },
          ),
          const SizedBox(height: 24),
          SizedBox(
            width: double.infinity,
            child: ElevatedButton(
              onPressed: () => widget.navigateToMyFilesPage(),
              style: ElevatedButton.styleFrom(
                backgroundColor: const Color(0xFFE5E7EB), // gray-200
                padding: const EdgeInsets.symmetric(vertical: 16),
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(8.0),
                ),
                elevation: 0,
              ),
              child: const Text(
                'View All Files',
                style: TextStyle(
                  fontSize: 16,
                  fontWeight: FontWeight.w600,
                  color: Color(0xFF4B5563), // gray-700
                ),
              ),
            ),
          ),
          const SizedBox(height: 32),

          // Storage Usage Section
          const Text(
            'Storage Usage',
            style: TextStyle(
              fontSize: 20,
              fontWeight: FontWeight.w600,
              color: Color(0xFF374151), // gray-800
            ),
          ),
          const SizedBox(height: 16),
          StorageUsageSection(),
        ],
      ),
    );
  }

  Future<List<GetUploadsResponseItem>> loadRecentUploads() async {
    var items = await UploadRepository.getUploads(limit: 6);

    for (var item in items) {
      item.image = await MediaRepository.getMediaFileThumbnailUrl(
        item.mediaFile!.id,
      );
    }

    return items;
  }
}

class MediaStorageHomePageHeader extends StatelessWidget {
  const MediaStorageHomePageHeader({super.key});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(16.0),
      decoration: const BoxDecoration(
        color: Colors.white,
        boxShadow: [
          BoxShadow(color: Colors.black12, blurRadius: 4, offset: Offset(0, 2)),
        ],
        borderRadius: BorderRadius.only(
          topLeft: Radius.circular(35.0), // Rounded top corners
          topRight: Radius.circular(35.0),
        ),
      ),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          const Text(
            'Media Storage',
            style: TextStyle(
              fontSize: 24,
              fontWeight: FontWeight.bold,
              color: Color(0xFF374151), // gray-800
            ),
          ),
          Container(
            padding: const EdgeInsets.all(8.0),
            decoration: BoxDecoration(
              color: const Color(0xFFF3F4F6), // gray-100
              shape: BoxShape.circle,
            ),
            child: IconButton(
              icon: const Icon(
                Icons.settings_outlined,
                color: Color(0xFF4B5563), // gray-600
                size: 24,
              ),
              onPressed: () {
                // Navigate to the SettingsPage
                Navigator.push(
                  context,
                  MaterialPageRoute(builder: (context) => const SettingsPage()),
                );
              },
            ),
          ),
        ],
      ),
    );
  }
}

class UploadSection extends StatefulWidget {
  const UploadSection({super.key});

  @override
  State<UploadSection> createState() => _UploadSectionState();
}

class _UploadSectionState extends State<UploadSection> {
  bool uploading = false;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(24.0),
      decoration: BoxDecoration(
        gradient: const LinearGradient(
          colors: [
            Color(0xFF4F46E5),
            Color(0xFF8B5CF6),
          ], // indigo-600 to purple-700
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
        ),
        borderRadius: BorderRadius.circular(16.0),
        boxShadow: [
          BoxShadow(
            color: Colors.indigo.withValues(alpha: 0.3),
            blurRadius: 10,
            offset: const Offset(0, 5),
          ),
        ],
      ),
      child: Column(
        children: [
          Icon(
            Icons.cloud_upload_outlined, // Replaced SVG with Material Icon
            size: 80,
            color: const Color(
              0xFFEEF2FF,
            ).withValues(alpha: 0.8), // indigo-100 opacity 80
          ),
          const SizedBox(height: 16),
          const Text(
            'Upload Your Media',
            textAlign: TextAlign.center,
            style: TextStyle(
              fontSize: 28,
              fontWeight: FontWeight.w800,
              color: Colors.white,
            ),
          ),
          const SizedBox(height: 12),
          const Text(
            'Seamlessly upload images and videos to your private cloud storage.',
            textAlign: TextAlign.center,
            style: TextStyle(
              fontSize: 16,
              color: Color(0xFFEEF2FF), // indigo-100
            ),
          ),
          const SizedBox(height: 24),
          ElevatedButton(
            onPressed: () async {
              if (uploading) {
                return;
              }

              setState(() => uploading = true);

              final files = await ImagePicker().pickMultipleMedia();

              for (var file in files) {
                try {
                  final upload = await UploadRepository.initialize(file);

                  if (upload.state == UploadState.duplication) {
                    logger.i('Upload ${upload.id} is marked as duplication');
                    continue;
                  }

                  await UploadRepository.setContent(upload.id, file);
                  await UploadRepository.complete(upload.id);

                  logger.i('Upload ${upload.id} is uploaded successfully');
                } on TimeoutException {
                  logger.e('Timeout on processing file ${file.name}');
                } catch (exception) {
                  logger.e(
                    'Error occurred on processing file ${file.name}',
                    error: exception,
                  );
                }
              }

              setState(() => uploading = false);
            },
            style: ElevatedButton.styleFrom(
              backgroundColor: Colors.white,
              padding: const EdgeInsets.symmetric(vertical: 16, horizontal: 32),
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(99.0), // rounded-full
              ),
              elevation: 5,
              shadowColor: Colors.black26,
            ),
            child: const Text(
              'Choose Files',
              style: TextStyle(
                fontSize: 18,
                fontWeight: FontWeight.w600,
                color: Color(0xFF4338CA), // indigo-700
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class StorageUsageSection extends StatefulWidget {
  const StorageUsageSection({super.key});

  @override
  State<StorageUsageSection> createState() => _StorageUsageSectionState();
}

class _StorageUsageSectionState extends State<StorageUsageSection> {
  late Future<GetStorageUsageResponse> storageUsageFuture;

  @override
  void initState() {
    storageUsageFuture = StorageRepository.getStorageStatus();
    super.initState();
  }

  @override
  Widget build(BuildContext context) => FutureBuilder<GetStorageUsageResponse>(
    future: storageUsageFuture,
    builder: (context, snapshot) {
      if (snapshot.connectionState == ConnectionState.waiting) {
        // Show a loading indicator while data is being fetched
        return const Center(child: CircularProgressIndicator());
      } else if (snapshot.hasError) {
        // Show an error message if something went wrong
        return Center(
          child: Column(
            children: [
              const Icon(Icons.error, color: Colors.red, size: 48),
              const SizedBox(height: 8),
              Text('Error: ${snapshot.error}', textAlign: TextAlign.center),
              ElevatedButton(
                onPressed: () {
                  setState(() {
                    storageUsageFuture =
                        StorageRepository.getStorageStatus(); // Retry fetching
                  });
                },
                child: const Text('Retry'),
              ),
            ],
          ),
        );
      } else if (!snapshot.hasData && snapshot.data == null) {
        // Show a message if no data is available
        return const Center(child: Text('No storage data found.'));
      }

      return Container(
        padding: const EdgeInsets.all(24.0),
        decoration: BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.circular(16.0),
          boxShadow: [
            BoxShadow(
              color: Colors.black12,
              blurRadius: 10,
              offset: const Offset(0, 5),
            ),
          ],
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Text(
                  '${snapshot.data!.occupiedSpaceGb()} GB used of ${snapshot.data!.totalSizeGb()} GB',
                  style: TextStyle(
                    fontSize: 16,
                    fontWeight: FontWeight.w500,
                    color: Color(0xFF374151), // gray-700
                  ),
                ),
                Text(
                  '${snapshot.data!.occupiedPercentageText()}%',
                  style: TextStyle(
                    fontSize: 16,
                    fontWeight: FontWeight.bold,
                    color: Color(0xFF4F46E5), // indigo-600
                  ),
                ),
              ],
            ),
            const SizedBox(height: 12),
            LinearProgressIndicator(
              value: snapshot.data!.occupiedPercentage(), // 30%
              backgroundColor: const Color(0xFFE5E7EB), // gray-200
              valueColor: const AlwaysStoppedAnimation<Color>(
                Color(0xFF6366F1),
              ), // indigo-500
              minHeight: 12,
              borderRadius: BorderRadius.circular(99.0), // rounded-full
            ),
            const SizedBox(height: 12),
          ],
        ),
      );
    },
  );
}
