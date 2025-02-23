import 'package:media_storage/data/categories.dart';
import 'package:media_storage/models/upload.dart';

final uploads = <Upload>[
  Upload(
    1,
    'document_1.xls',
    42,
    UploadCategory(
      documentsCategory.id,
      documentsCategory.name,
      documentsCategory.icon,
    ),
  ),
  Upload(
    2,
    'document_2.xls',
    42,
    UploadCategory(
      documentsCategory.id,
      documentsCategory.name,
      documentsCategory.icon,
    ),
  ),
  Upload(
    3,
    'document_3.xls',
    42,
    UploadCategory(
      documentsCategory.id,
      documentsCategory.name,
      documentsCategory.icon,
    ),
  ),
  Upload(
    4,
    'music_1.xls',
    42,
    UploadCategory(musicsCategory.id, musicsCategory.name, musicsCategory.icon),
  ),
  Upload(
    5,
    'music_2.xls',
    42,
    UploadCategory(musicsCategory.id, musicsCategory.name, musicsCategory.icon),
  ),
  Upload(
    6,
    'music_3.xls',
    42,
    UploadCategory(musicsCategory.id, musicsCategory.name, musicsCategory.icon),
  ),
];
