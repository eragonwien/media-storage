import 'package:media_storage/models/ui/category.dart';

class Upload {
  final int id;
  final String name;
  final double size;
  final Category category;

  Upload({
    required this.id,
    required this.name,
    required this.size,
    required this.category,
  });
}
