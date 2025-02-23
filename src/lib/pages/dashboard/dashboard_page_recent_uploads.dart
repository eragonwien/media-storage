import 'package:flutter/material.dart';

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

    return Padding(
      padding: const EdgeInsets.all(8.0),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text('Recently uploaded', style: textTheme.headlineMedium),
          TextButton(
            onPressed: () => print('pressed'),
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
    return SizedBox(
      height: 120,
      child: ListView.builder(
        itemCount: 20,
        scrollDirection: Axis.horizontal,
        shrinkWrap: true,
        itemBuilder:
            (context, index) => SizedBox(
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
                              child: Icon(Icons.description),
                            ),
                          ),
                          SizedBox(height: 5.0),
                          Text('ITEM $index'),
                          Text('Document - 1.3 MB'),
                        ],
                      ),
                      Container(
                        alignment: Alignment.topRight,
                        child: IconButton(
                          onPressed: () => print('PRESSED'),
                          icon: Icon(Icons.more_vert),
                        ),
                      ),
                    ],
                  ),
                ),
              ),
            ),
      ),
    );
  }
}
