import 'package:flutter/material.dart';

class AppState extends ChangeNotifier {
  var loading = false;

  setLoading(bool value) {
    loading = value;
    notifyListeners();
  }
}
