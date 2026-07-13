namespace SampleApp_Bluetooth
{
    public static class Constants
    {
        public const string DatabaseFilename = "RfidTaskManager.db3";

        public static string DatabasePath =>
            Path.Combine(FileSystem.AppDataDirectory, DatabaseFilename);
    }
}
