using System;
using Volo.Abp.Application.Dtos;

namespace SmartPantry.Alerts;

/// <summary>Alerta de vencimiento activa de un ítem de la despensa del usuario actual (RF-13).</summary>
public class ExpirationAlertDto : EntityDto<Guid>
{
    public Guid PantryItemId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductBrand { get; set; } = string.Empty;
    public DateTime? ExpirationDate { get; set; }

    /// <summary>Días que faltan para vencer (negativo si ya venció).</summary>
    public int? DaysUntilExpiration { get; set; }

    public bool IsExpired { get; set; }
    public string? Message { get; set; }
    public DateTime LastEvaluatedAt { get; set; }
}