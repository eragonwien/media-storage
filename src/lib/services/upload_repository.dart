import 'dart:math';

import 'package:logger/logger.dart';
import 'package:media_storage/services/database.dart';

import '../models/entities/upload.dart';

class UploadRepository {
  final logger = Logger(printer: PrettyPrinter());
  static final random = Random();

  Future<void> add(Upload upload) async {
    final db = await DatabaseConnector.connect();

    await db.insert('uploads', upload.toMap());
  }

  Future<void> remove(Upload upload) async {
    final db = await DatabaseConnector.connect();

    await db.delete('uploads', where: 'Id=${upload.id}');
  }

  Future<Upload?> getPending() async {
    final db = await DatabaseConnector.connect();

    var query = await db.query('uploads', orderBy: 'id ASC', limit: 1);

    return Upload.fromMap(query.firstOrNull);
  }
}
