import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/pages/dashboard/models/dashboard_page_data.dart';
import 'package:media_storage/pages/shared/extensions.dart';
import 'package:pie_chart/pie_chart.dart';

class DashboardPageStorageChart extends StatelessWidget {
  const DashboardPageStorageChart({super.key, required this.categories});

  final List<DashboardPageCategory> categories;

  @override
  Widget build(BuildContext context) {
    final totalSpace = categories
        .map((e) => e.size)
        .reduce((value, element) => value + element);
    final chartData = Map.fromEntries(
      categories.map((e) => MapEntry(e.name, e.size / totalSpace)),
    );
    final unoccupiedSpace =
        categories
            .where((element) => element.type == CategoryType.unoccupied)
            .single
            .size;
    final occupiedSpace = totalSpace - unoccupiedSpace;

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
              Text(
                '${occupiedSpace.toDisplaySize()} used from ${totalSpace.toDisplaySize()}',
              ),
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
