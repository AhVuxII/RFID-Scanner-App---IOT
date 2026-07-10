#if ANDROID
using System;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.Content;
using Android;

namespace SampleApp_Bluetooth
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        const int BLUETOOTH_PERMISSION_REQUEST_CODE = 1001;
        private Action<bool> _onRequestPermissionsResult;

        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
        }

        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
        {
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);

            if (requestCode == BLUETOOTH_PERMISSION_REQUEST_CODE)
            {
                if (grantResults.Length > 0 && grantResults[0] == Permission.Granted)
                {
                    _onRequestPermissionsResult?.Invoke(true);
                    _onRequestPermissionsResult = null;
                }
                else
                {
                    _onRequestPermissionsResult?.Invoke(false);
                    _onRequestPermissionsResult = null;
                }
            }
        }

        internal void CheckBTPermission(Action<bool> onRequestPermissionsResult)
        {
            _onRequestPermissionsResult = onRequestPermissionsResult;

            if (Build.VERSION.SdkInt <= BuildVersionCodes.R)
            {
                _onRequestPermissionsResult?.Invoke(true);
                _onRequestPermissionsResult = null;
            }
            else
            {
                if (ContextCompat.CheckSelfPermission(this, Manifest.Permission.BluetoothConnect) == (int)Permission.Granted)
                {
                    _onRequestPermissionsResult?.Invoke(true);
                    _onRequestPermissionsResult = null;
                }
                else
                {
                    var permissions = new string[] { Manifest.Permission.BluetoothConnect, Manifest.Permission.BluetoothScan };
                    RequestPermissions(permissions, BLUETOOTH_PERMISSION_REQUEST_CODE);
                }
            }
        }
    }
}
#endif

