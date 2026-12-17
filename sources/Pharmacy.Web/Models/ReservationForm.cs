namespace Pharmacy.Web.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Поля формы бронирования.</summary>
public sealed class ReservationForm
{
    [Required, StringLength(120, MinimumLength = 2)]
    [Display(Name = "Ваше имя")]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(20), RegularExpression(@"^\+?(?=(?:[ ()-]*[0-9]){10,15}[ ()-]*$)[0-9 ()-]+$", ErrorMessage = "Укажите телефон из 10–15 цифр.")]
    [Display(Name = "Телефон")]
    public string Phone { get; set; } = string.Empty;

    [Range(1, 20)]
    [Display(Name = "Количество упаковок")]
    public int Quantity { get; set; } = 1;

    [Range(typeof(bool), "true", "true", ErrorMessage = "Подтвердите согласие на обработку контактов для брони.")]
    public bool Consent { get; set; }
}
