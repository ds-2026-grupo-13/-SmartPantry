using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using SmartPantry.Pantry;
using SmartPantry.Products;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using Xunit;

namespace SmartPantry.Alerts;

public class ExpirationAlertAppService_Tests : SmartPantryApplicationTestBase<ExpirationAlertTestModule>
{
    // Usuario simulado por FakeCurrentPrincipalAccessor (proyecto TestBase)
    private static readonly Guid CurrentUserId = Guid.Parse("2e701e62-0953-4dd3-910b-dc6cc93ccb0d");

    private readonly IExpirationAlertAppService _appService;
    private readonly IRepository<PantryItem, Guid> _pantryItemRepository;
    private readonly IRepository<ExpirationWarning, Guid> _warningRepository;
    private readonly IRepository<Product, Guid> _productRepository;
    private readonly DateTime _today;

    public ExpirationAlertAppService_Tests()
    {
        _appService = GetRequiredService<IExpirationAlertAppService>();
        _pantryItemRepository = GetRequiredService<IRepository<PantryItem, Guid>>();
        _warningRepository = GetRequiredService<IRepository<ExpirationWarning, Guid>>();
        _productRepository = GetRequiredService<IRepository<Product, Guid>>();

        // Se usa el mismo reloj que el AppService para que los días calculados coincidan
        _today = GetRequiredService<IClock>().Now.Date;
    }

    private async Task<PantryItem> CreateItemWithWarningAsync(
        Guid ownerId, string productName, int daysToExpire,
        PantryItemStatus status = PantryItemStatus.Active, bool warningActive = true)
    {
        var product = await _productRepository.InsertAsync(
            new Product(Guid.NewGuid(), productName, "Marca", Guid.NewGuid().ToString("N")[..13]));

        var expiration = _today.AddDays(daysToExpire);
        var item = await _pantryItemRepository.InsertAsync(
            new PantryItem(Guid.NewGuid(), ownerId, product.Id, expiration, status));

        await _warningRepository.InsertAsync(new ExpirationWarning(
            Guid.NewGuid(), item.Id, WarningType.Expiration, expiration, _today, "Vence pronto", warningActive));

        return item;
    }

    [Fact]
    public async Task Should_List_Only_Active_Alerts_Of_Current_User_With_Product_Name()
    {
        var mine = await CreateItemWithWarningAsync(CurrentUserId, "Yogur", 2);
        var otherUser = await CreateItemWithWarningAsync(Guid.NewGuid(), "Queso", 1);
        var inactive = await CreateItemWithWarningAsync(CurrentUserId, "Pan", 1, warningActive: false);

        var result = await _appService.GetListAsync();

        result.Items.Count.ShouldBe(1);
        result.Items[0].PantryItemId.ShouldBe(mine.Id);
        result.Items[0].ProductName.ShouldBe("Yogur");
        result.Items.ShouldNotContain(x => x.PantryItemId == otherUser.Id);
        result.Items.ShouldNotContain(x => x.PantryItemId == inactive.Id);
    }

    [Fact]
    public async Task Should_Not_List_Alerts_Of_Consumed_Items()
    {
        await CreateItemWithWarningAsync(CurrentUserId, "Leche", 1, PantryItemStatus.Consumed);

        var result = await _appService.GetListAsync();

        result.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Calculate_Days_And_Expired_Flag_Ordered_By_Urgency()
    {
        await CreateItemWithWarningAsync(CurrentUserId, "Jamón", 3);
        await CreateItemWithWarningAsync(CurrentUserId, "Crema", -1);

        var result = await _appService.GetListAsync();

        result.Items.Select(x => x.ProductName).ShouldBe(new[] { "Crema", "Jamón" });

        result.Items[0].IsExpired.ShouldBeTrue();
        result.Items[0].DaysUntilExpiration.ShouldBe(-1);

        result.Items[1].IsExpired.ShouldBeFalse();
        result.Items[1].DaysUntilExpiration.ShouldBe(3);
    }

    [Fact]
    public async Task Should_Return_Empty_List_When_User_Has_No_Items()
    {
        var result = await _appService.GetListAsync();

        result.Items.ShouldBeEmpty();
    }
}