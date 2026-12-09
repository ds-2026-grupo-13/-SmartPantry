using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using SmartPantry.Products; //Se agrega para que el DbContext pueda reconocer la entidad Product
using SmartPantry.Pantry;
using SmartPantry.Metrics;
using SmartPantry.Preferences;

namespace SmartPantry.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ConnectionStringName("Default")]
public class SmartPantryDbContext :
    AbpDbContext<SmartPantryDbContext>,
    ITenantManagementDbContext,
    IIdentityDbContext
{
    /* Add DbSet properties for your Aggregate Roots / Entities here. */


    #region Entities from the modules

    /* Notice: We only implemented IIdentityProDbContext and ISaasDbContext
     * and replaced them for this DbContext. This allows you to perform JOIN
     * queries for the entities of these modules over the repositories easily. You
     * typically don't need that for other modules. But, if you need, you can
     * implement the DbContext interface of the needed module and use ReplaceDbContext
     * attribute just like IIdentityProDbContext and ISaasDbContext.
     *
     * More info: Replacing a DbContext of a module ensures that the related module
     * uses this DbContext on runtime. Otherwise, it will use its own DbContext class.
     */

    // Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }
    public DbSet<Product> Products { get; set; } //Se agrega el DbSet para la entidad Product, se agrega la tabla Products en la base de datos
    public DbSet<PantryItem> PantryItems { get; set; }
    public DbSet<ExpirationWarning> ExpirationWarnings { get; set; }
    public DbSet<ExternalApiMetricLog> ExternalApiMetricLogs { get; set; }
    public DbSet<UserDietaryPreference> UserDietaryPreferences { get; set; }
    // Tenant Management
    public DbSet<Tenant> Tenants { get; set; }
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; }

    #endregion

    public SmartPantryDbContext(DbContextOptions<SmartPantryDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureFeatureManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureTenantManagement();
        builder.ConfigureBlobStoring();

        builder.Entity<Product>(b =>
        {
            b.ToTable("AppProducts");
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(ProductConsts.MaxNameLength);
            b.Property(x => x.Brand).IsRequired().HasMaxLength(ProductConsts.MaxBrandLength);
            b.Property(x => x.Barcode).IsRequired().HasMaxLength(ProductConsts.MaxBarcodeLength);
            b.Property(x => x.Categories).HasMaxLength(ProductConsts.MaxCategoriesLength).IsRequired(false);
            b.Property(x => x.IngredientsText).HasMaxLength(ProductConsts.MaxIngredientsTextLength).IsRequired(false);
            b.Property(x => x.ImageUrl).HasMaxLength(ProductConsts.MaxImageUrlLength).IsRequired(false);
            b.Property(x => x.NutriScore).HasMaxLength(ProductConsts.MaxNutriScoreLength).IsRequired(false);
            b.Property(x => x.NovaGroup).IsRequired(false);
            b.Property(x => x.Allergens)
                .HasMaxLength(ProductConsts.MaxAllergensLength)
                .HasConversion(
                    v => string.Join(',', v),
                    v => string.IsNullOrEmpty(v)
                        ? new List<string>()
                        : v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
                    new ValueComparer<List<string>>(
                        (a, c) => a!.SequenceEqual(c!),
                        v => v.Aggregate(0, (hash, s) => HashCode.Combine(hash, s.GetHashCode())),
                        v => v.ToList()));

            // RF-08 / RN-04: un único producto interno por código de barras.
            b.HasIndex(x => x.Barcode).IsUnique();
        });

        builder.Entity<PantryItem>(b =>
        {
            b.ToTable("AppPantryItems");
            b.ConfigureByConvention();
            b.Property(x => x.OwnerId).IsRequired();
            b.Property(x => x.ProductId).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.ExpirationDate).IsRequired(false);
            b.Property(x => x.Quantity).HasColumnType("decimal(18,2)").IsRequired(false);
            b.Property(x => x.Unit).HasMaxLength(PantryItemConsts.MaxUnitLength).IsRequired(false);
            b.Property(x => x.Notes).HasMaxLength(PantryItemConsts.MaxNotesLength).IsRequired(false);

            b.HasIndex(x => x.OwnerId);
            b.HasIndex(x => x.ProductId);
        });

        builder.Entity<ExpirationWarning>(b =>
        {
            b.ToTable("AppExpirationWarnings");
            b.ConfigureByConvention();
            b.Property(x => x.PantryItemId).IsRequired();
            b.Property(x => x.WarningType).IsRequired();
            b.Property(x => x.IsActive).IsRequired();
            b.Property(x => x.ExpirationDate).IsRequired(false);
            b.Property(x => x.LastEvaluatedAt).IsRequired();
            b.Property(x => x.Message).HasMaxLength(ExpirationWarningConsts.MaxMessageLength);

            // Requisito clave del TP: Índice único para evitar duplicados en la base de datos
            b.HasIndex(x => new { x.PantryItemId, x.WarningType }).IsUnique();
        });
        builder.Entity<ExternalApiMetricLog>(b =>
        {
            b.ToTable("AppExternalApiMetricLogs");
            b.ConfigureByConvention();
            b.Property(x => x.OccurredAtUtc).IsRequired();
            b.Property(x => x.Provider).IsRequired().HasMaxLength(ExternalApiMetricLogConsts.MaxProviderLength);
            b.Property(x => x.QueryType).IsRequired();
            b.Property(x => x.DurationMs).IsRequired();
            b.Property(x => x.Outcome).IsRequired();
            b.Property(x => x.HttpStatusCode).IsRequired(false);
            b.Property(x => x.ErrorCategory).HasMaxLength(ExternalApiMetricLogConsts.MaxErrorCategoryLength).IsRequired(false);

            b.HasIndex(x => x.OccurredAtUtc);
            b.HasIndex(x => x.QueryType);
            b.HasIndex(x => x.Outcome);
        });

        builder.Entity<UserDietaryPreference>(b =>
        {
            b.ToTable("AppUserDietaryPreferences");
            b.ConfigureByConvention();

            b.Property(x => x.OwnerId).IsRequired();
            b.Property(x => x.ShowAlertsOnScreen).IsRequired();
            b.Property(x => x.WatchedTermsValue)
                .IsRequired()
                .HasMaxLength(DietaryPreferenceConsts.MaxWatchedTermsValueLength);

            // WatchedTerms se calcula a partir de WatchedTermsValue: no es una columna
            b.Ignore(x => x.WatchedTerms);

            // RF-03: una sola fila de preferencias por usuario, garantizado por la base
            b.HasIndex(x => x.OwnerId).IsUnique();
        });
    }
}
