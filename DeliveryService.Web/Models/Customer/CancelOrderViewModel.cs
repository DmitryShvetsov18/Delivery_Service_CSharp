using System.ComponentModel.DataAnnotations;

namespace DeliveryService.Web.Models;

public class CancelOrderViewModel
{
    public long Id { get; set; }

    public uint Version { get; set; }

    public string ExternalNumber { get; set; } = "";
    public bool InDelivery { get; set; }

    [Required(ErrorMessage = "Укажите причину отмены")]
    [StringLength(500, ErrorMessage = "Не более 500 символов")]
    public string Reason { get; set; } = "";
}