using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace SmartPantry.Products;

[Authorize]
public class ProductAppService :
    CrudAppService<
        Product,
        ProductDto,
        Guid,
        PagedAndSortedResultRequestDto,
        CreateProductDto,
        UpdateProductDto>,
    IProductAppService
{
    private readonly IRepository<Product, Guid> _productRepository;

    public ProductAppService(IRepository<Product, Guid> repository)
        : base(repository)
    {
        _productRepository = repository;
    }

    public override async Task<ProductDto> CreateAsync(CreateProductDto input)
    {
        var product = new Product(
            GuidGenerator.Create(),
            input.Name,
            input.Brand,
            input.Barcode
        );

        // RF-08 / RN-04: si ya existe un producto con el mismo código de barras se reutiliza
        // en lugar de duplicarlo, completando solo los metadatos que le falten.
        var existing = await _productRepository.FindAsync(p => p.Barcode == product.Barcode);
        if (existing != null)
        {
            ApplyMissingDetails(existing, input);
            await _productRepository.UpdateAsync(existing, autoSave: true);
            return ObjectMapper.Map<Product, ProductDto>(existing);
        }

        product.SetDetails(
            input.Categories,
            input.IngredientsText,
            input.Allergens,
            input.ImageUrl,
            input.NutriScore,
            input.NovaGroup);

        await _productRepository.InsertAsync(product, autoSave: true);

        return ObjectMapper.Map<Product, ProductDto>(product);
    }

    private static void ApplyMissingDetails(Product product, CreateProductDto input)
    {
        product.SetDetails(
            string.IsNullOrWhiteSpace(product.Categories) ? input.Categories : product.Categories,
            string.IsNullOrWhiteSpace(product.IngredientsText) ? input.IngredientsText : product.IngredientsText,
            product.Allergens.Count == 0 ? input.Allergens : product.Allergens,
            string.IsNullOrWhiteSpace(product.ImageUrl) ? input.ImageUrl : product.ImageUrl,
            string.IsNullOrWhiteSpace(product.NutriScore) ? input.NutriScore : product.NutriScore,
            product.NovaGroup ?? input.NovaGroup);
    }

    public override async Task<ProductDto> UpdateAsync(Guid id, UpdateProductDto input)
    {
        var product = await _productRepository.GetAsync(id);

        product.SetName(input.Name);
        product.SetBrand(input.Brand);
        product.SetBarcode(input.Barcode);

        // RN-04: no se permite que dos productos distintos compartan código de barras.
        var duplicate = await _productRepository.FindAsync(p => p.Barcode == product.Barcode && p.Id != product.Id);
        if (duplicate != null)
        {
            throw new BusinessException(SmartPantryDomainErrorCodes.DuplicateProductBarcode)
                .WithData("Barcode", product.Barcode);
        }

        product.SetDetails(
            input.Categories,
            input.IngredientsText,
            input.Allergens,
            input.ImageUrl,
            input.NutriScore,
            input.NovaGroup);

        await _productRepository.UpdateAsync(product, autoSave: true);

        return ObjectMapper.Map<Product, ProductDto>(product);
    }

    public override async Task<PagedResultDto<ProductDto>> GetListAsync(PagedAndSortedResultRequestDto input)
    {
        var all = await _productRepository.GetListAsync();
        var ordered = all.OrderBy(p => p.Name).ThenBy(p => p.Barcode).ToList();
        var total = ordered.Count;
        var maxResultCount = input.MaxResultCount > 0 ? input.MaxResultCount : 10;

        var items = ordered
            .Skip(input.SkipCount)
            .Take(maxResultCount)
            .Select(p => ObjectMapper.Map<Product, ProductDto>(p))
            .ToList();

        return new PagedResultDto<ProductDto>(total, items);
    }

    public override async Task DeleteAsync(Guid id)
    {
        await _productRepository.DeleteAsync(id, autoSave: true);
    }
}
