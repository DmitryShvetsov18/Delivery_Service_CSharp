using System.ComponentModel.DataAnnotations;

namespace DeliveryService.Web.Models;

public class VehicleViewModel
{
    [Display(Name = "Длина кузова, см")]
    [Range(1, 1000, ErrorMessage = "Длина: от 1 до 1000 см")]
    public decimal LengthCm { get; set; }

    [Display(Name = "Ширина кузова, см")]
    [Range(1, 1000, ErrorMessage = "Ширина: от 1 до 1000 см")]
    public decimal WidthCm { get; set; }

    [Display(Name = "Высота кузова, см")]
    [Range(1, 1000, ErrorMessage = "Высота: от 1 до 1000 см")]
    public decimal HeightCm { get; set; }

    [Display(Name = "Грузоподъёмность, кг")]
    [Range(1, 5000, ErrorMessage = "Грузоподъёмность: от 1 до 5000 кг")]
    public decimal CapacityKg { get; set; }
}