using System.ComponentModel.DataAnnotations;

namespace DeliveryService.Web.Models;

public class ReturnToQueueViewModel
{
    public long Id { get; set; }

    public uint Version { get; set; }

    public string ExternalNumber { get; set; } = "";
    public string? CourierName { get; set; }

    [Required(ErrorMessage = "Укажите причину возврата")]
    [StringLength(500, ErrorMessage = "Не более 500 символов")]
    public string Reason { get; set; } = "";
}