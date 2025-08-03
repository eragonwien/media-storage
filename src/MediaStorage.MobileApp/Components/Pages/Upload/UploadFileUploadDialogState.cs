namespace MediaStorage.MobileApp.Components.Pages.Upload;
internal sealed class UploadFileUploadDialogState
{
    public string Message { get; set; } = "Processing...";
    public double Progress { get; set; }
    public bool IsCompleted { get; set; }

    // Use an event to notify the UI when the state changes.
    public event Action? OnChange;

    public void UpdateState(string message, double progress, bool isCompleted)
    {
        this.Message = message;
        this.Progress = progress;
        this.IsCompleted = isCompleted;
        this.OnChange?.Invoke(); // Trigger the event to re-render the UI
    }
}
