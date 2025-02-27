import 'package:path/path.dart';
import 'package:sqflite/sqflite.dart';

class DatabaseConnector {
  static Future<Database> connect() async {
    return await openDatabase(
      join(await getDatabasesPath(), 'media_storage.db'),
      onCreate: (db, version) {
        return db.execute(
          'CREATE TABLE uploads(id INT PRIMARY KEY, name TEXT, path TEXT, extension TEXT)',
        );
      },
      version: 1,
    );
  }
}
