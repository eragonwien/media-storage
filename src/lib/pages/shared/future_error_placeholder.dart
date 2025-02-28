import 'package:flutter/material.dart';

class FutureErrorPlaceholder extends StatelessWidget {
  const FutureErrorPlaceholder({super.key});

  @override
  Widget build(BuildContext context) {
    return Expanded(
      child: Center(
        child: Column(
          children: [Icon(Icons.warning), Text('Error loading data')],
        ),
      ),
    );
  }
}
