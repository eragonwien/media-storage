import 'package:flutter/material.dart';

import '../logger.dart';

class FutureErrorPlaceholder extends StatelessWidget {
  const FutureErrorPlaceholder({
    super.key,
    required this.message,
    this.error,
    this.tryAgain,
  });

  final String message;
  final Object? error;
  final Function()? tryAgain;

  @override
  Widget build(BuildContext context) {
    logger.e(message, error: error);

    return Center(
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          Icon(Icons.error_outline, size: 100, color: Colors.red),
          Text(message),
          Visibility(
            visible: tryAgain != null,
            maintainSize: true,
            child: ElevatedButton(
              onPressed: tryAgain,
              child: Text('Try again'),
            ),
          ),
        ],
      ),
    );
  }
}
