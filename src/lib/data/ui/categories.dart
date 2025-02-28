import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/models/ui/category.dart';

final documentsCategory = Category(
  id: 1,
  name: 'Documents',
  type: CategoryType.document,
  icon: Icons.description,
  itemCount: 156,
  size: .6,
);

final musicsCategory = Category(
  id: 2,
  name: 'Musics',
  type: CategoryType.music,
  icon: Icons.music_note,
  itemCount: 156,
  size: 4.6,
);

final videosCategory = Category(
  id: 3,
  name: 'Videos',
  type: CategoryType.video,
  icon: Icons.movie,
  itemCount: 156,
  size: 15.9,
);

final imagesCategory = Category(
  id: 4,
  name: 'Images',
  type: CategoryType.image,
  icon: Icons.image,
  itemCount: 156,
  size: 3.2,
);

final unoccupiedCategory = Category(
  id: 5,
  name: 'Unoccupied',
  type: CategoryType.unoccupied,
  icon: Icons.folder,
  itemCount: 156,
  size: 1.2,
);

final categories = <Category>[
  documentsCategory,
  musicsCategory,
  videosCategory,
  imagesCategory,
];
