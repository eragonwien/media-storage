import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_bottom_navigation_bar.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_floating_action_button.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_recent_uploads.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_searchbar.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_settings_button.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_storage_status.dart';
import 'package:media_storage/services/upload_service.dart';

import 'dashboard_page_categories.dart';

class DashboardPage extends StatefulWidget {
  const DashboardPage({super.key});

  @override
  State<DashboardPage> createState() => _DashboardPageState();
}

class _DashboardPageState extends State<DashboardPage> {
  final ImagePicker imagePicker = ImagePicker();
  final UploadService uploadService = UploadService();

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('My Files'),
        automaticallyImplyLeading: false,
        actions: [DashboardPageSettingsButton()],
      ),
      body: DashboardPageBody(),
      floatingActionButton: DashboardPageFloatingActionButton(
        imagePicker: imagePicker,
        uploadService: uploadService,
      ),
      bottomNavigationBar: DashboardPageBottomNavigationBar(),
    );
  }
}

class DashboardPageBody extends StatelessWidget {
  const DashboardPageBody({super.key});

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      child: Padding(
        padding: const EdgeInsets.all(8.0),
        child: Column(
          spacing: 8.0,
          children: [
            DashboardBodySearchBar(),
            DashboardPageStorageStatus(),
            DashboardPageRecentUploadsTitle(),
            DashboardPageRecentUploadsBody(),
            DashboardPageCategoriesTitle(),
            DashboardPageCategoriesBody(),
          ],
        ),
      ),
    );
  }
}
