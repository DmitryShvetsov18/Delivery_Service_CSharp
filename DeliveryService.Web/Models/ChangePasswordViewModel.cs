using System.ComponentModel.DataAnnotations;

namespace DeliveryService.Web.Models;

public class ChangePasswordViewModel
{
    [Display(Name = "Текущий пароль")]
    [Required(ErrorMessage = "Введите текущий пароль")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [Display(Name = "Новый пароль")]
    [Required(ErrorMessage = "Введите новый пароль")]
    [StringLength(64, MinimumLength = 8, ErrorMessage = "Пароль: от 8 до 64 символов")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Display(Name = "Повторите новый пароль")]
    [Compare(nameof(NewPassword), ErrorMessage = "Пароли не совпадают")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}