import 'package:flutter/material.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_categories.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_recent_uploads.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_storage_chart.dart';
import 'package:media_storage/pages/dashboard/models/dashboard_page_data.dart';
import 'package:media_storage/pages/dashboard/services/dash_board_page_service.dart';
import 'package:media_storage/pages/shared/widgets/centered_circular_progress_indicator.dart';
import 'package:media_storage/pages/shared/widgets/future_error_placeholder.dart';
import 'package:media_storage/pages/shared/widgets/loading_button.dart';

class DashboardPage extends StatefulWidget {
  const DashboardPage({super.key});

  @override
  State<DashboardPage> createState() => _DashboardPageState();
}

class _DashboardPageState extends State<DashboardPage> {
  late Future<DashboardPageData> dataFuture;

  @override
  void initState() {
    super.initState();
    dataFuture = loadData();
  }

  @override
  Widget build(BuildContext context) => RefreshIndicator(
    onRefresh: () => refreshData(),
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
                    categories: snapshot.data!.categories,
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
            error: snapshot.error,
            action: LoadingButton(
              onPressed: () => refreshData(),
              icon: Icon(Icons.refresh),
              label: Text('Try again'),
            ),
          );
        }

        return CenteredCircularProgressIndicator();
      },
    ),
  );

  Future<void> refreshData() async {
    {
      setState(() {
        dataFuture = loadData();
      });
    }
  }

  Future<DashboardPageData> loadData() => DashboardPageService.get();
}
