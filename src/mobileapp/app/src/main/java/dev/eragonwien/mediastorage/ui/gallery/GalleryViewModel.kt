package dev.eragonwien.mediastorage.ui.gallery

import android.app.Application
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import dev.eragonwien.mediastorage.MediaStorageApp
import dev.eragonwien.mediastorage.proto.MediaItemDto
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import java.text.SimpleDateFormat
import java.util.Calendar
import java.util.Date
import java.util.Locale

enum class MediaFilter(val label: String, val mimePrefix: String?) {
    ALL("All", null),
    PHOTOS("Photos", "image/"),
    VIDEOS("Videos", "video/")
}

data class DateGroup(
    val title: String,
    val items: List<MediaItemDto>
)

data class GalleryUiState(
    val items: List<MediaItemDto> = emptyList(),
    val groupedItems: List<DateGroup> = emptyList(),
    val isLoading: Boolean = false,
    val isRefreshing: Boolean = false,
    val hasMore: Boolean = false,
    val nextCursor: String = "",
    val filter: MediaFilter = MediaFilter.ALL,
    val selectedItem: MediaItemDto? = null,
    val errorMessage: String? = null
)

class GalleryViewModel(application: Application) : AndroidViewModel(application) {

    private val app = application as MediaStorageApp
    private val remoteDataSource = app.mediaRemoteDataSource

    private val _uiState = MutableStateFlow(GalleryUiState())
    val uiState: StateFlow<GalleryUiState> = _uiState.asStateFlow()

    init {
        loadFeed(reset = true)
    }

    fun setFilter(filter: MediaFilter) {
        if (_uiState.value.filter == filter) return
        _uiState.value = _uiState.value.copy(filter = filter)
        loadFeed(reset = true)
    }

    fun refresh() {
        loadFeed(reset = true, isRefresh = true)
    }

    fun loadMore() {
        val state = _uiState.value
        if (state.isLoading || !state.hasMore || state.nextCursor.isBlank()) return
        loadFeed(reset = false)
    }

    private fun loadFeed(reset: Boolean, isRefresh: Boolean = false) {
        viewModelScope.launch {
            val currentFilter = _uiState.value.filter
            val cursor = if (reset) null else _uiState.value.nextCursor

            _uiState.value = _uiState.value.copy(
                isLoading = !isRefresh,
                isRefreshing = isRefresh,
                errorMessage = null
            )

            val result = remoteDataSource.getMediaFeed(
                pageSize = 60,
                cursor = cursor,
                filterMimePrefix = currentFilter.mimePrefix
            )

            result.onSuccess { response ->
                val newItems = if (reset) {
                    response.itemsList
                } else {
                    val existingIds = _uiState.value.items.map { it.id }.toSet()
                    _uiState.value.items + response.itemsList.filterNot { it.id in existingIds }
                }

                val grouped = groupItemsByCreationDate(newItems)

                _uiState.value = _uiState.value.copy(
                    items = newItems,
                    groupedItems = grouped,
                    isLoading = false,
                    isRefreshing = false,
                    hasMore = response.hasMore,
                    nextCursor = response.nextCursor,
                    errorMessage = null
                )
            }.onFailure { error ->
                _uiState.value = _uiState.value.copy(
                    isLoading = false,
                    isRefreshing = false,
                    errorMessage = error.message ?: "Failed to retrieve media feed"
                )
            }
        }
    }

    fun openDetail(item: MediaItemDto) {
        _uiState.value = _uiState.value.copy(selectedItem = item)
    }

    fun closeDetail() {
        _uiState.value = _uiState.value.copy(selectedItem = null)
    }

    private fun groupItemsByCreationDate(items: List<MediaItemDto>): List<DateGroup> {
        val today = Calendar.getInstance()
        val yesterday = Calendar.getInstance().apply { add(Calendar.DATE, -1) }

        val dayFormat = SimpleDateFormat("yyyyMMdd", Locale.getDefault())
        val todayStr = dayFormat.format(today.time)
        val yesterdayStr = dayFormat.format(yesterday.time)

        val fullDateFormat = SimpleDateFormat("EEEE, MMMM d, yyyy", Locale.getDefault())
        val monthYearFormat = SimpleDateFormat("MMMM yyyy", Locale.getDefault())

        val groups = LinkedHashMap<String, MutableList<MediaItemDto>>()

        for (item in items) {
            val itemDate = Date(item.creationDateUtc)
            val itemDayStr = dayFormat.format(itemDate)

            val header = when (itemDayStr) {
                todayStr -> "Today"
                yesterdayStr -> "Yesterday"
                else -> {
                    val itemCal = Calendar.getInstance().apply { time = itemDate }
                    if (itemCal.get(Calendar.YEAR) == today.get(Calendar.YEAR)) {
                        fullDateFormat.format(itemDate)
                    } else {
                        fullDateFormat.format(itemDate)
                    }
                }
            }

            groups.getOrPut(header) { mutableListOf() }.add(item)
        }

        return groups.map { (title, list) -> DateGroup(title, list) }
    }
}
