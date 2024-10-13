namespace PictureStorageSync.MobileApp.Pages.Main;

public partial class MainPage : ContentPage
{
    public MainPage(MainPageViewModel viewModel)
    {
        this.InitializeComponent();

        this.BindingContext = viewModel;
    }
}
