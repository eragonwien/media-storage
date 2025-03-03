import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/models/ui/category.dart';

final documentsCategory = Category(
  id: 1,
  name: 'Documents',
  type: CategoryType.document,
  icon: Icons.description,
  color: Colors.red,
);

final musicsCategory = Category(
  id: 2,
  name: 'Musics',
  type: CategoryType.audio,
  icon: Icons.music_note,
  color: Colors.blue,
);

final videosCategory = Category(
  id: 3,
  name: 'Videos',
  type: CategoryType.video,
  icon: Icons.movie,
  color: Colors.green,
);

final imagesCategory = Category(
  id: 4,
  name: 'Images',
  type: CategoryType.image,
  icon: Icons.image,
  color: Colors.orange,
);

final unoccupiedCategory = Category(
  id: 5,
  name: 'Unoccupied',
  type: CategoryType.unoccupied,
  icon: Icons.folder,
  color: Colors.grey,
);

final categories = <Category>[
  documentsCategory,
  musicsCategory,
  videosCategory,
  imagesCategory,
];
