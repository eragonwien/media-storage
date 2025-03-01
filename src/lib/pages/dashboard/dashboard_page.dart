import 'package:flutter/material.dart';
import 'package:media_storage/models/ui/dashboard_page_data.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_categories.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_recent_uploads.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_storage_chart.dart';
import 'package:media_storage/pages/shared/centered_circular_progress_indicator.dart';
import 'package:media_storage/pages/shared/future_error_placeholder.dart';
import 'package:media_storage/services/backend_service.dart';

class DashboardPage extends StatefulWidget {
  const DashboardPage({super.key});

  @override
  State<DashboardPage> createState() => _DashboardPageState();
}

class _DashboardPageState extends State<DashboardPage> {
  final backendService = BackendService();
  late Future<DashboardPageData> dataFuture;

  @override
  void initState() {
    super.initState();
    dataFuture = loadData();
  }

  @override
  Widget build(BuildContext context) => RefreshIndicator(
    onRefresh: () async {
      setState(() {
        dataFuture = loadData();
      });
    },
    child: FutureBuilder(
      future: dataFuture,
      builder: (context, snapshot) {
        if (snapshot.hasData) {
          return SingleChildScrollView(
            child: Padding(
              padding: const EdgeInsets.all(8.0),
              child: Column(
                spacing: 8.0,
                children: [
                  DashboardPageStorageChart(
                    chartData: snapshot.data!.storageChartMap,
                  ),
                  DashboardPageRecentUploads(
                    uploads: snapshot.data!.recentUploads,
                  ),
                  DashboardPageCategories(
                    categories: snapshot.data!.categories,
                  ),
                ],
              ),
            ),
          );
        }

        if (snapshot.hasError) {
          return FutureErrorPlaceholder(
            message: 'Unable to load dashboard data',
          );
        }

        return CenteredCircularProgressIndicator();
      },
    ),
  );

  Future<DashboardPageData> loadData() => backendService.getDashboardData();
}
