namespace PictureStorageSync.MobileApp.Pages.Main;

public partial class MainPage : ContentPage
{
    private readonly MainPageViewModel viewModel;

    public MainPage(MainPageViewModel viewModel)
    {
        this.InitializeComponent();

        this.BindingContext = this.viewModel = viewModel;
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args) => await this.viewModel.OnNavigatedToAsync();
}
