package dev.eragonwien.mediastorage.ui.navigation

import androidx.compose.foundation.border
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.AccountCircle
import androidx.compose.material.icons.filled.PhotoLibrary
import androidx.compose.material.icons.filled.Settings
import androidx.compose.material.icons.filled.Sync
import androidx.compose.material.icons.outlined.AccountCircle
import androidx.compose.material.icons.outlined.PhotoLibrary
import androidx.compose.material.icons.outlined.Settings
import androidx.compose.material.icons.outlined.Sync
import androidx.compose.material3.Badge
import androidx.compose.material3.BadgedBox
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.NavigationBar
import androidx.compose.material3.NavigationBarItem
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.unit.dp
import androidx.lifecycle.viewmodel.compose.viewModel
import coil.compose.AsyncImage
import dev.eragonwien.mediastorage.ui.auth.LoginScreen
import dev.eragonwien.mediastorage.ui.auth.LoginViewModel
import dev.eragonwien.mediastorage.ui.gallery.GalleryScreen
import dev.eragonwien.mediastorage.ui.settings.SettingsScreen
import dev.eragonwien.mediastorage.ui.sync.SyncScreen
import dev.eragonwien.mediastorage.ui.sync.SyncViewModel

enum class AppDestination(
    val title: String,
    val selectedIcon: ImageVector,
    val unselectedIcon: ImageVector
) {
    GALLERY("Gallery", Icons.Filled.PhotoLibrary, Icons.Outlined.PhotoLibrary),
    SYNC("Sync", Icons.Filled.Sync, Icons.Outlined.Sync),
    SETTINGS("Settings", Icons.Filled.Settings, Icons.Outlined.Settings),
    ACCOUNT("Account", Icons.Filled.AccountCircle, Icons.Outlined.AccountCircle)
}

@Composable
fun MainAppScaffold(
    loginViewModel: LoginViewModel = viewModel(),
    syncViewModel: SyncViewModel = viewModel()
) {
    val authProfile by loginViewModel.authProfile.collectAsState()
    val activeSyncState by syncViewModel.activeSyncState.collectAsState()

    var currentDestination by rememberSaveable { mutableStateOf(AppDestination.GALLERY) }

    // If user is not authenticated, show LoginScreen first
    if (!authProfile.isAuthenticated) {
        LoginScreen(
            viewModel = loginViewModel,
            onNavigateToGallery = { currentDestination = AppDestination.GALLERY }
        )
        return
    }

    Scaffold(
        modifier = Modifier.fillMaxSize(),
        bottomBar = {
            NavigationBar {
                AppDestination.entries.forEach { destination ->
                    val isSelected = currentDestination == destination
                    val icon = if (isSelected) destination.selectedIcon else destination.unselectedIcon

                    NavigationBarItem(
                        selected = isSelected,
                        onClick = { currentDestination = destination },
                        label = { Text(destination.title) },
                        icon = {
                            if (destination == AppDestination.SYNC && activeSyncState.isRunning) {
                                BadgedBox(
                                    badge = {
                                        Badge {
                                            Text("${activeSyncState.progressPercent}%")
                                        }
                                    }
                                ) {
                                    Icon(imageVector = icon, contentDescription = destination.title)
                                }
                            } else if (destination == AppDestination.ACCOUNT && !authProfile.photoUrl.isNullOrBlank()) {
                                AsyncImage(
                                    model = authProfile.photoUrl,
                                    contentDescription = "User Avatar",
                                    contentScale = ContentScale.Crop,
                                    modifier = Modifier
                                        .size(24.dp)
                                        .clip(CircleShape)
                                        .border(
                                            width = if (isSelected) 2.dp else 0.dp,
                                            color = MaterialTheme.colorScheme.primary,
                                            shape = CircleShape
                                        )
                                )
                            } else {
                                Icon(imageVector = icon, contentDescription = destination.title)
                            }
                        }
                    )
                }
            }
        }
    ) { innerPadding ->
        Box(
            modifier = Modifier
                .fillMaxSize()
                .padding(innerPadding)
        ) {
            when (currentDestination) {
                AppDestination.GALLERY -> {
                    GalleryScreen()
                }
                AppDestination.SYNC -> {
                    SyncScreen(viewModel = syncViewModel)
                }
                AppDestination.SETTINGS -> {
                    SettingsScreen()
                }
                AppDestination.ACCOUNT -> {
                    LoginScreen(
                        viewModel = loginViewModel,
                        onNavigateToGallery = { currentDestination = AppDestination.GALLERY }
                    )
                }
            }
        }
    }
}
