using System.ComponentModel.DataAnnotations;

namespace DeliveryService.Web.Models;

public class EditDeliveryViewModel
{
    public long Id { get; set; }

    public uint Version { get; set; }

    [Required(ErrorMessage = "Введите адрес доставки")]
    public string DeliveryAddress { get; set; } = "";

    [Required(ErrorMessage = "Введите фамилию"), StringLength(100)]
    public string RecipientLastName { get; set; } = "";

    [Required(ErrorMessage = "Введите имя"), StringLength(100)]
    public string RecipientFirstName { get; set; } = "";

    [StringLength(100)]
    public string? RecipientMiddleName { get; set; }

    [Required(ErrorMessage = "Введите телефон")]
    [StringLength(20)]
    [RegularExpression(@"^\+?[0-9\s\-()]{5,20}$", ErrorMessage = "Телефон: цифры, пробелы, +, -, скобки")]
    public string RecipientPhone { get; set; } = "";
}