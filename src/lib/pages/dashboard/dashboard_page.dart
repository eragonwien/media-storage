import 'package:flutter/material.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_categories.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_recent_uploads.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_searchbar.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_storage_status.dart';
import 'package:media_storage/pages/settings_page.dart';

class DashboardPage extends StatelessWidget {
  const DashboardPage({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('My Files'),
        automaticallyImplyLeading: false,
        actions: [DashboardPageSettingsButton()],
      ),
      body: DashboardPageBody(),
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

class DashboardPageSettingsButton extends StatelessWidget {
  const DashboardPageSettingsButton({super.key});

  @override
  Widget build(BuildContext context) {
    return IconButton(
      onPressed: () {
        Navigator.push(
          context,
          MaterialPageRoute(builder: (context) => SettingsPage()),
        );
      },
      icon: Icon(Icons.settings),
    );
  }
}
