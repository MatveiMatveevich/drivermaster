namespace DriverMaster.Services;

public static class SizeFormatter
{
    public static string Format(long bytes)
    {
        if (bytes < 0) return "Неизвестно";
        var mb = bytes / 1024d / 1024d;
        return mb < 1024d
            ? $"{mb:0.#} МБ"
            : $"{mb / 1024d:0.##} ГБ";
    }
}
