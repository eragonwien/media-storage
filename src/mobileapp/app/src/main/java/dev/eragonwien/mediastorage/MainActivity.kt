package dev.eragonwien.mediastorage

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import dev.eragonwien.mediastorage.ui.navigation.MainAppScaffold
import dev.eragonwien.mediastorage.ui.theme.MediaStorageTheme

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        setContent {
            MediaStorageTheme {
                MainAppScaffold()
            }
        }
    }
}
