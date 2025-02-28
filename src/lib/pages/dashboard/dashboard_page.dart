import 'package:flutter/material.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_floating_action_button.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_recent_uploads.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_searchbar.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_settings_button.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_storage_status.dart';

import 'dashboard_page_categories.dart';

class DashboardPage extends StatefulWidget {
  const DashboardPage({super.key});

  @override
  State<DashboardPage> createState() => _DashboardPageState();
}

class _DashboardPageState extends State<DashboardPage> {
  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('My Files'),
        automaticallyImplyLeading: false,
        actions: [DashboardPageSettingsButton()],
      ),
      body: DashboardPageBody(),
      floatingActionButton: DashboardPageFloatingActionButton(),
    );
  }
}

class DashboardPageBody extends StatelessWidget {
  const DashboardPageBody({super.key});

  @override
  Widget build(BuildContext context) {
    return RefreshIndicator(
      onRefresh: () async {
        await Future.delayed(Duration(seconds: 2));
      },
      child: SingleChildScrollView(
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
      ),
    );
  }
}
