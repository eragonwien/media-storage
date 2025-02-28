import 'package:flutter/material.dart';
import 'package:logger/logger.dart';
import 'package:media_storage/pages/shared/future_error_placeholder.dart';
import 'package:media_storage/services/backend_service.dart';
import 'package:media_storage/services/category_service.dart';
import 'package:pie_chart/pie_chart.dart';

class DashboardPageStorageStatus extends StatelessWidget {
  DashboardPageStorageStatus({super.key});

  final logger = Logger(printer: PrettyPrinter());
  final backendService = BackendService();
  final categoryService = CategoryService();

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: FutureBuilder(
        future: backendService.getStorageStatuses(),
        builder: (context, snapshot) {
          if (snapshot.hasData) {
            var storageStatuses = Map.fromEntries(
              snapshot.data!.map(
                (e) => MapEntry(
                  categoryService.get(e.categoryType).name,
                  e.sizePercentage,
                ),
              ),
            );

            return Card(
              child: Column(
                spacing: 8.0,
                children: [
                  Text(
                    'Total Storage',
                    style: Theme.of(context).textTheme.headlineMedium,
                  ),
                  Text('153GB user from 256GB'),
                  SizedBox(height: 20.0),
                  Padding(
                    padding: const EdgeInsets.all(10.0),
                    child: PieChart(
                      dataMap: storageStatuses,
                      chartType: ChartType.ring,
                      chartValuesOptions: ChartValuesOptions(
                        decimalPlaces: 2,
                        showChartValuesInPercentage: true,
                        showChartValuesOutside: true,
                      ),
                    ),
                  ),
                ],
              ),
            );
          }

          if (snapshot.hasError) {
            logger.e(
              'Error on loading server storage status',
              error: snapshot.error,
            );

            return FutureErrorPlaceholder();
          }

          return CircularProgressIndicator();
        },
      ),
    );
  }
}
