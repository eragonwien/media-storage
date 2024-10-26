namespace PictureStorageSync.MobileApp.Pages.Main;

using System.Collections.Specialized;

public partial class MainPage : ContentPage, IDisposable
{
    private readonly MainPageViewModel viewModel;
    private readonly CancellationTokenSource cancellationTokenSource;
    private bool disposedValue;

    public MainPage(MainPageViewModel viewModel)
    {
        this.InitializeComponent();
        this.BindingContext = this.viewModel = viewModel;
        this.cancellationTokenSource = new CancellationTokenSource();

        this.viewModel.UploadsCollectionChanged = UploadsCollectionChanged;
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args) => await this.viewModel.OnNavigatedToAsync(this.cancellationTokenSource.Token);

    protected override async void OnAppearing()
    {
        this.cancellationTokenSource.TryReset();
        await this.viewModel.OnAppearingAsync(this.cancellationTokenSource.Token);
    }

    protected override void OnDisappearing() => this.cancellationTokenSource.Cancel();

    protected virtual void Dispose(bool disposing)
    {
        if (!this.disposedValue)
        {
            if (disposing)
            {
                this.cancellationTokenSource?.Dispose();
            }

            this.disposedValue = true;
        }
    }

    public void Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        this.Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    private void UploadsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewStartingIndex == 0)
        {
            // Scroll to the top (first item)
            this.UploadsCollectionView.ScrollTo(0, position: ScrollToPosition.Start);
        }
    }
}
