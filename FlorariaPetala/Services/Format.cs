using System.Globalization;

namespace FlorariaPetala.Services;

public static class Format
{
    private static readonly CultureInfo Ro = CultureInfo.GetCultureInfo("ro-RO");

    public static string Price(decimal value) => value.ToString("N2", Ro) + " lei";

    public static string Date(DateTime utc) => utc.ToLocalTime().ToString("dd.MM.yyyy HH:mm", Ro);
}
