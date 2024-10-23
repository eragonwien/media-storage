namespace PictureStorageSync.MobileApp.Pages.Main;

public partial class MainPage : ContentPage
{
    private readonly MainPageViewModel viewModel;

    public MainPage(MainPageViewModel viewModel)
    {
        this.InitializeComponent();

        this.BindingContext = this.viewModel = viewModel;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args) => this.viewModel.OnNavigatedTo();
}
