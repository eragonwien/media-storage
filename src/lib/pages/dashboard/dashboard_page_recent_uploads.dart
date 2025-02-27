import 'package:flutter/material.dart';
import 'package:logger/logger.dart';
import 'package:media_storage/services/backend_service.dart';

import '../../data/backend/uploads.dart';
import '../../models/ui/upload.dart';

class DashboardPageRecentUploads extends StatelessWidget {
  const DashboardPageRecentUploads({super.key});
  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.all(8.0),
        child: Column(
          mainAxisSize: MainAxisSize.max,
          children: [
            DashboardPageRecentUploadsTitle(),
            DashboardPageRecentUploadsBody(),
          ],
        ),
      ),
    );
  }
}

class DashboardPageRecentUploadsTitle extends StatelessWidget {
  const DashboardPageRecentUploadsTitle({super.key});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final textTheme = theme.textTheme;
    final logger = Logger(printer: PrettyPrinter());

    return Padding(
      padding: const EdgeInsets.all(8.0),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text('Recently uploaded', style: textTheme.headlineMedium),
          TextButton(
            onPressed: () => logger.i('Recently uploaded - all button pressed'),
            child: Row(
              children: [
                Text('View all'),
                SizedBox(width: 10.0),
                Icon(Icons.arrow_forward),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class DashboardPageRecentUploadsBody extends StatelessWidget {
  const DashboardPageRecentUploadsBody({super.key});

  @override
  Widget build(BuildContext context) {
    var logger = Logger();
    var backendService = BackendService();

    return SizedBox(
      height: 120,
      child: FutureBuilder(
        future: backendService.list(10),
        builder: (context, snapshot) {
          if (snapshot.hasData) {
            return ListView.builder(
              itemCount: uploads.length,
              scrollDirection: Axis.horizontal,
              shrinkWrap: true,
              itemBuilder: (context, index) {
                var upload = Upload.fromBackendResponse(
                  uploads.elementAt(index),
                );

                return DashboardPageRecentUploadsBodyItem(
                  upload: upload,
                  logger: logger,
                  index: index,
                );
              },
            );
          } else {
            return Placeholder();
          }
        },
      ),
    );
  }
}

class DashboardPageRecentUploadsBodyItem extends StatelessWidget {
  const DashboardPageRecentUploadsBodyItem({
    super.key,
    required this.upload,
    required this.logger,
    required this.index,
  });

  final Upload upload;
  final Logger logger;
  final int index;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: 300,
      child: Card(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(10.0, 5.0, 0.0, 5.0),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Column(
                mainAxisAlignment: MainAxisAlignment.center,
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  SizedBox(
                    height: 30,
                    width: 30,
                    child: FittedBox(
                      fit: BoxFit.cover,
                      child: Icon(upload.category.icon),
                    ),
                  ),
                  SizedBox(height: 5.0),
                  Text(upload.name),
                  Text('${upload.category.name} - ${upload.size} MB'),
                ],
              ),
              Container(
                alignment: Alignment.topRight,
                child: IconButton(
                  onPressed:
                      () => logger.i('Recently uploaded - item $index pressed'),
                  icon: Icon(Icons.more_vert),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
