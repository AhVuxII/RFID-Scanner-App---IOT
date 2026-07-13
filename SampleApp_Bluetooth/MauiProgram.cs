using Microsoft.Extensions.Logging;
using SampleApp_Bluetooth.Services;

namespace SampleApp_Bluetooth
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // Đăng ký SQLite Database Service
            builder.Services.AddSingleton<DatabaseService>();

            // Đăng ký Odoo API Service
            builder.Services.AddSingleton<OdooApiService>();

            // Đăng ký RfidService cho Android (kết nối Bluetooth)
            // Tham khảo: RFIDLibraryUtility.cs - quy trình khởi tạo SDK
#if ANDROID
            builder.Services.AddSingleton<IRfidService, SampleApp_Bluetooth.Platforms.Android.RfidService>();
#elif WINDOWS
            builder.Services.AddSingleton<IRfidService, SampleApp_Bluetooth.Platforms.Windows.WindowsRfidService>();
#endif
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<MainPage>();

            return builder.Build();
        }
    }
}
