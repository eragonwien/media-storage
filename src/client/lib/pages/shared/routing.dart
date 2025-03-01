import 'package:flutter/material.dart';

class Routing {
  static void push(BuildContext context, WidgetBuilder builder) =>
      Navigator.push(context, MaterialPageRoute(builder: builder));
}
