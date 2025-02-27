import 'package:flutter/material.dart';
import 'package:media_storage/data/ui/storage_status.dart';
import 'package:pie_chart/pie_chart.dart';

class DashboardPageStorageStatus extends StatelessWidget {
  const DashboardPageStorageStatus({super.key});

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: Card(
        child: Padding(
          padding: const EdgeInsets.all(16.0),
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
        ),
      ),
    );
  }
}
