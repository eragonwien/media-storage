import 'package:flutter/material.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_app_bar.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_storage_status.dart';

import 'dashboard_page_categories.dart';

class DashboardPage extends StatefulWidget {
  const DashboardPage({super.key});

  @override
  State<DashboardPage> createState() => _DashboardPageState();
}

class _DashboardPageState extends State<DashboardPage> {
  @override
  Widget build(BuildContext context) => RefreshIndicator(
    onRefresh: () async {
      await Future.delayed(Duration(seconds: 2));
    },
    child: SingleChildScrollView(
      child: Padding(
        padding: const EdgeInsets.all(8.0),
        child: Column(
          children: [
            DashboardPageAppBar(),
            DashboardPageStorageStatus(),
            DashboardPageCategoriesBody(),
          ],
        ),
      ),
    ),
  );
}
