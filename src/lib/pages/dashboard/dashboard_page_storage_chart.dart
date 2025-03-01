import 'package:flutter/material.dart';
import 'package:logger/logger.dart';
import 'package:media_storage/data/ui/categories.dart';
import 'package:media_storage/services/backend_service.dart';
import 'package:media_storage/services/category_service.dart';
import 'package:pie_chart/pie_chart.dart';

class DashboardPageStorageChart extends StatelessWidget {
  DashboardPageStorageChart({super.key, required this.chartData});

  final logger = Logger(printer: PrettyPrinter());
  final backendService = BackendService();
  final categoryService = CategoryService();
  final Map<String, double> chartData;

  @override
  Widget build(BuildContext context) {
    final totalSpace = chartData.values.reduce(
      (value, element) => value + element,
    );
    final occupiedSpace = totalSpace - chartData[unoccupiedCategory.name]!;

    return SafeArea(
      child: Card(
        child: Padding(
          padding: const EdgeInsets.all(8.0),
          child: Column(
            spacing: 8.0,
            children: [
              Text(
                'Server Storage',
                style: Theme.of(context).textTheme.headlineMedium,
              ),
              Text('$occupiedSpace GB used from $totalSpace GB'),
              SizedBox(height: 20.0),
              Padding(
                padding: const EdgeInsets.all(10.0),
                child: PieChart(
                  dataMap: chartData,
                  chartType: ChartType.ring,
                  chartValuesOptions: ChartValuesOptions(
                    decimalPlaces: 2,
                    showChartValuesInPercentage: true,
                    showChartValuesOutside: false,
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
