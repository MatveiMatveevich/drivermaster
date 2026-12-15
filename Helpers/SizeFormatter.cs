namespace DriverMaster.Helpers;

public static class SizeFormatter
{
    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0) return "Неизвестно";
        double mb = bytes / (1024.0 * 1024.0);
        if (mb < 1024)
            return $"{mb:F1} МБ";
        double gb = mb / 1024.0;
        return $"{gb:F2} ГБ";
    }
}
