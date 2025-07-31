namespace PictureStorageSync.MobileApp.Pages.Uploads;
public partial class UploadsPage : ContentPage
{
    private readonly UploadsPageViewModel viewModel;

    public UploadsPage(UploadsPageViewModel viewModel)
    {
        this.InitializeComponent();
        this.BindingContext = this.viewModel = viewModel;
    }

    protected override async void OnAppearing() => await this.viewModel.OnAppearingAsync();

    protected override void OnDisappearing() => this.viewModel.OnDisappearing();
}
