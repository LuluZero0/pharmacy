namespace Pharmacy.Domain;

/// <summary>Состояние срока годности партии с учётом остатка.</summary>
public enum BatchExpiryStatus
{
    Expired,
    ExpiringSoon,
    Current,
    Empty
}
