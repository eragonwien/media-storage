import 'package:flutter/material.dart';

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
              Placeholder(fallbackHeight: 400),
            ],
          ),
        ),
      ),
    );
  }
}
