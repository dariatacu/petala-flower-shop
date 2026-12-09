using FlorariaPetala.Models;

namespace FlorariaPetala.Services;

public static class OrderStatusExtensions
{
    public static string Label(this OrderStatus status) => status switch
    {
        OrderStatus.Plasata => "Plasată",
        OrderStatus.InPregatire => "În pregătire",
        OrderStatus.Expediata => "Expediată",
        OrderStatus.Livrata => "Livrată",
        OrderStatus.Anulata => "Anulată",
        _ => status.ToString()
    };

    public static string CssClass(this OrderStatus status) => status switch
    {
        OrderStatus.Plasata => "st-placed",
        OrderStatus.InPregatire => "st-prep",
        OrderStatus.Expediata => "st-shipped",
        OrderStatus.Livrata => "st-done",
        OrderStatus.Anulata => "st-cancel",
        _ => ""
    };

    public static string Icon(this OrderStatus status) => status switch
    {
        OrderStatus.Plasata => "bi-receipt",
        OrderStatus.InPregatire => "bi-flower2",
        OrderStatus.Expediata => "bi-truck",
        OrderStatus.Livrata => "bi-house-heart",
        OrderStatus.Anulata => "bi-x-circle",
        _ => "bi-circle"
    };
}
