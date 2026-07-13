using SampleApp_Bluetooth.Services;

namespace SampleApp_Bluetooth
{
    public partial class LoginPage : ContentPage
    {
        private readonly DatabaseService _dbService;

        public LoginPage(DatabaseService dbService)
        {
            InitializeComponent();
            _dbService = dbService;
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            var username = entUsername.Text?.Trim();
            var password = entPassword.Text?.Trim();

            // Validate input
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                lblError.Text = "Vui lòng nhập đầy đủ tài khoản và mật khẩu.";
                lblError.IsVisible = true;
                return;
            }

            // Disable button to prevent double-tap
            btnLogin.IsEnabled = false;
            btnLogin.Text = "Đang đăng nhập...";

            try
            {
                var user = await _dbService.LoginAsync(username, password);

                if (user != null)
                {
                    // Đăng nhập thành công → chuyển sang MainPage
                    lblError.IsVisible = false;

                    // Lấy IRfidService và OdooApiService từ DI
                    var rfidService = Handler?.MauiContext?.Services.GetService<IRfidService>();
                    var odooService = Handler?.MauiContext?.Services.GetService<OdooApiService>();
                    if (rfidService != null && odooService != null)
                    {
                        var mainPage = new MainPage(rfidService, _dbService, odooService);
                        Application.Current!.Windows[0].Page = new NavigationPage(mainPage);
                    }
                }
                else
                {
                    lblError.Text = "Sai tài khoản hoặc mật khẩu!";
                    lblError.IsVisible = true;
                }
            }
            catch (Exception ex)
            {
                lblError.Text = $"Lỗi: {ex.Message}";
                lblError.IsVisible = true;
            }
            finally
            {
                btnLogin.IsEnabled = true;
                btnLogin.Text = "ĐĂNG NHẬP";
            }
        }
    }
}
