import 'package:flutter/material.dart';

import '../logger.dart';

class FutureErrorPlaceholder extends StatelessWidget {
  const FutureErrorPlaceholder({
    super.key,
    required this.message,
    this.error,
    this.action,
  });

  final String message;
  final Object? error;
  final Widget? action;

  @override
  Widget build(BuildContext context) {
    logger.e(message, error: error);

    return Center(
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        spacing: 8.0,
        children: [
          Icon(Icons.error_outline, size: 100, color: Colors.red),
          Text(message),
          Container(child: action),
        ],
      ),
    );
  }
}
