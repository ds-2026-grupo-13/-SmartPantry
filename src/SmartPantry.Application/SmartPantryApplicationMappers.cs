using System.Linq;
using SmartPantry.Products;
using Volo.Abp.Mapperly;

namespace SmartPantry;

// Implementación manual de mapeos requerida por ABP.
public class SmartPantryApplicationMappers : MapperBase<Product, ProductDto>
{
    public override ProductDto Map(Product source)
    {
        if (source == null) return null!;
        var destination = new ProductDto();
        Map(source, destination);
        return destination;
    }

    public override void Map(Product source, ProductDto destination)
    {
        if (source == null || destination == null) return;
        destination.Id = source.Id;
        destination.Name = source.Name;
        destination.Brand = source.Brand;
        destination.Barcode = source.Barcode;
        destination.Categories = source.Categories;
        destination.IngredientsText = source.IngredientsText;
        destination.Allergens = source.Allergens.ToList();
        destination.ImageUrl = source.ImageUrl;
        destination.NutriScore = source.NutriScore;
        destination.NovaGroup = source.NovaGroup;
    }

    // Mapeo para aplicar valores de UpdateProductDto sobre una entidad existente
    public void Map(UpdateProductDto source, Product destination)
    {
        if (source == null || destination == null) return;
        destination.SetName(source.Name);
        destination.SetBrand(source.Brand);
        destination.SetBarcode(source.Barcode);
        destination.SetDetails(
            source.Categories,
            source.IngredientsText,
            source.Allergens,
            source.ImageUrl,
            source.NutriScore,
            source.NovaGroup);
    }
}
