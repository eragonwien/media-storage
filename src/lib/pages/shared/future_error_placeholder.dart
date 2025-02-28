import 'package:flutter/material.dart';
import 'package:logger/logger.dart';

class FutureErrorPlaceholder extends StatelessWidget {
  FutureErrorPlaceholder({super.key, required this.message, this.error});

  final String message;
  final Object? error;
  final logger = Logger(printer: PrettyPrinter());

  @override
  Widget build(BuildContext context) {
    logger.e(message, error: error);

    return Center(
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          Icon(Icons.error_outline, size: 100, color: Colors.red),
          Text(message),
        ],
      ),
    );
  }
}
