import 'package:flutter/material.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_categories.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_recent_uploads.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_storage_chart.dart';
import 'package:media_storage/pages/dashboard/models/dashboard_page_data.dart';
import 'package:media_storage/pages/dashboard/services/dash_board_page_service.dart';

class DashboardPage extends StatefulWidget {
  const DashboardPage({super.key});

  @override
  State<DashboardPage> createState() => _DashboardPageState();
}

class _DashboardPageState extends State<DashboardPage> {
  DashboardPageData? data;
  bool loading = false;

  @override
  void initState() {
    super.initState();
    loadData();
  }

  @override
  Widget build(BuildContext context) => RefreshIndicator(
    onRefresh: onRefresh,
    child: DashboardPageBody(data: data),
  );

  Future<void> onRefresh() async {
    // Wait at least 1s.
    await Future.wait([loadData(), Future.delayed(Duration(seconds: 1))]);
  }

  Future<void> loadData() async {
    if (loading) return;

    setState(() => loading = true);

    final data = await DashboardPageService.get();

    setState(() => this.data = data);
    setState(() => loading = true);
  }
}

class DashboardPageBody extends StatelessWidget {
  const DashboardPageBody({super.key, required this.data});

  final DashboardPageData? data;

  @override
  Widget build(BuildContext context) {
    if (data == null) return Center(child: CircularProgressIndicator());

    return SingleChildScrollView(
      child: Padding(
        padding: const EdgeInsets.all(8.0),
        child: Column(
          spacing: 8.0,
          children: [
            DashboardPageStorageChart(categories: data!.categories),
            DashboardPageRecentUploads(uploads: data!.recentUploads),
            DashboardPageCategories(categories: data!.categories),
          ],
        ),
      ),
    );
  }
}
