using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.Pantry;
using SmartPantry.Products;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.Alerts;

/// <summary>
/// Lista las alertas de vencimiento que genera el worker (TP08) para la despensa del usuario actual (RF-13 / HU-04).
/// ExpirationWarning no tiene OwnerId: la pertenencia se resuelve siempre a través de PantryItem.OwnerId.
/// </summary>
[Authorize]
public class ExpirationAlertAppService : SmartPantryAppService, IExpirationAlertAppService
{
    private readonly IRepository<PantryItem, Guid> _pantryItemRepository;
    private readonly IRepository<ExpirationWarning, Guid> _warningRepository;
    private readonly IRepository<Product, Guid> _productRepository;

    public ExpirationAlertAppService(
        IRepository<PantryItem, Guid> pantryItemRepository,
        IRepository<ExpirationWarning, Guid> warningRepository,
        IRepository<Product, Guid> productRepository)
    {
        _pantryItemRepository = pantryItemRepository;
        _warningRepository = warningRepository;
        _productRepository = productRepository;
    }

    public async Task<ListResultDto<ExpirationAlertDto>> GetListAsync()
    {
        var currentUserId = CurrentUser.GetId();

        // 1. Solo los ítems ACTIVOS del usuario actual (los consumidos no generan alertas)
        var myActiveItems = await _pantryItemRepository.GetListAsync(
            x => x.OwnerId == currentUserId && x.Status == PantryItemStatus.Active);

        if (myActiveItems.Count == 0)
        {
            return new ListResultDto<ExpirationAlertDto>(new List<ExpirationAlertDto>());
        }

        // 2. Las advertencias activas que pertenecen a esos ítems
        var itemIds = myActiveItems.Select(x => x.Id).ToList();
        var warnings = await _warningRepository.GetListAsync(
            x => x.IsActive && itemIds.Contains(x.PantryItemId));

        // 3. Los productos, para mostrar nombre y marca
        var productIds = myActiveItems.Select(x => x.ProductId).Distinct().ToList();
        var products = await _productRepository.GetListAsync(x => productIds.Contains(x.Id));

        var itemMap = myActiveItems.ToDictionary(x => x.Id);
        var productMap = products.ToDictionary(x => x.Id);
        var today = Clock.Now.Date;

        var alerts = warnings
            .Select(warning =>
            {
                var item = itemMap[warning.PantryItemId];
                productMap.TryGetValue(item.ProductId, out var product);
                var expiration = warning.ExpirationDate ?? item.ExpirationDate;

                return new ExpirationAlertDto
                {
                    Id = warning.Id,
                    PantryItemId = item.Id,
                    ProductName = product?.Name ?? string.Empty,
                    ProductBrand = product?.Brand ?? string.Empty,
                    ExpirationDate = expiration,
                    DaysUntilExpiration = expiration.HasValue ? (expiration.Value.Date - today).Days : null,
                    IsExpired = expiration.HasValue && expiration.Value.Date < today,
                    Message = warning.Message,
                    LastEvaluatedAt = warning.LastEvaluatedAt
                };
            })
            .OrderBy(x => x.ExpirationDate ?? DateTime.MaxValue) // la más urgente primero
            .ToList();

        return new ListResultDto<ExpirationAlertDto>(alerts);
    }
}