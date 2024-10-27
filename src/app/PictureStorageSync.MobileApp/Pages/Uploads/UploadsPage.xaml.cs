namespace PictureStorageSync.MobileApp.Pages.Uploads;

public partial class UploadsPage : ContentPage, IDisposable
{
    private readonly UploadsPageViewModel viewModel;
    private CancellationTokenSource cancellationTokenSource;
    private bool disposedValue;

    public UploadsPage(UploadsPageViewModel viewModel)
    {
        this.InitializeComponent();
        this.BindingContext = this.viewModel = viewModel;
        this.cancellationTokenSource = new CancellationTokenSource();
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args) => await this.viewModel.OnNavigatedToAsync(this.cancellationTokenSource.Token);

    protected override void OnAppearing() => this.cancellationTokenSource = new CancellationTokenSource();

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
}
