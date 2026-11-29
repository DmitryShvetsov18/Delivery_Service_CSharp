using System.ComponentModel.DataAnnotations;
using DeliveryService.Domain.Models.Roles;

namespace DeliveryService.Web.Models;

public record UserRow(long Id, string Login, UserRole Role, string Title, string? Phone, bool IsActive, DateTime CreatedAtUtc)
{
    public string RoleTitle => Role switch
    {
        UserRole.Customer => "Заказчик",
        UserRole.Courier => "Курьер",
        UserRole.Support => "Сотрудник поддержки",
        UserRole.Admin => "Администратор",
        _ => Role.ToString()
    };

    public static UserRow From(SystemUser u)
    {
        var (title, phone) = u switch
        {
            Customer c => (c.Name, (string?)c.ContactPhone),
            Courier c => ($"{c.LastName} {c.FirstName}", c.ContactPhone),
            SupportEmployee s => ($"{s.LastName} {s.FirstName}", null),   // и Support, и Admin
            _ => ("", null)
        };
        return new UserRow(u.Id, u.Login, u.Role, title, phone, u.IsActive, u.CreatedAt);
    }
}
public class CreateUserViewModel
{
    [Display(Name = "Роль")]
    public UserRole Role { get; set; } = UserRole.Customer;

    [Display(Name = "Логин")]
    [Required(ErrorMessage = "Введите логин")]
    [StringLength(64, MinimumLength = 3, ErrorMessage = "Логин: от 3 до 64 символов")]
    [RegularExpression(@"^[A-Za-z0-9._\-]+$", ErrorMessage = "Логин: латинские буквы, цифры, точка, подчёркивание, дефис")]
    public string Login { get; set; } = "";

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Введите пароль")]
    [StringLength(64, MinimumLength = 8, ErrorMessage = "Пароль: от 8 до 64 символов")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Повторите пароль")]
    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    [Display(Name = "Название компании")]
    [StringLength(200)]
    public string? CompanyName { get; set; }

    [Display(Name = "Адрес отправки")]
    public string? PickupAddress { get; set; }

    [Display(Name = "Фамилия")]
    [StringLength(100)]
    public string? LastName { get; set; }

    [Display(Name = "Имя")]
    [StringLength(100)]
    public string? FirstName { get; set; }

    [Display(Name = "Отчество")]
    [StringLength(100)]
    public string? MiddleName { get; set; }

    [Display(Name = "Телефон")]
    [StringLength(20)]
    public string? ContactPhone { get; set; }

    [Display(Name = "Длина кузова, см")]
    public decimal? LengthCm { get; set; }

    [Display(Name = "Ширина кузова, см")]
    public decimal? WidthCm { get; set; }

    [Display(Name = "Высота кузова, см")]
    public decimal? HeightCm { get; set; }

    [Display(Name = "Грузоподъёмность, кг")]
    public decimal? CapacityKg { get; set; }
}