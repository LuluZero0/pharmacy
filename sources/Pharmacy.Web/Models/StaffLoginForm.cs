namespace Pharmacy.Web.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Данные входа сотрудника.</summary>
public sealed class StaffLoginForm
{
    [Required, Display(Name = "Логин")]
    public string Username { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Display(Name = "Пароль")]
    public string Password { get; set; } = string.Empty;
}
