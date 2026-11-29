using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Inventory;

namespace BuenaOnda.Api.Inventory;

/// <summary>
/// Receta completa de un producto; con <c>items</c> vacío queda sin receta.
/// </summary>
public sealed record SetRecipeRequest(
    [Required(ErrorMessage = "Los ingredientes son obligatorios.")]
    IReadOnlyList<RecipeItemRequest> Items) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // El JSON admite elementos null aunque el tipo no los declare.
        if (Items is not null && Items.Any(item => item is null))
        {
            yield return new ValidationResult(
                "La lista de ingredientes no admite elementos vacíos.", [nameof(Items)]);
        }
    }
}

/// <summary>Ingrediente de la receta; <c>quantityRequired</c> está en su unidad base.</summary>
public sealed record RecipeItemRequest(
    [Required(ErrorMessage = "El ingrediente es obligatorio.")]
    long? IngredientId,
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(typeof(decimal), "0.0001", "9999999999.9999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "La cantidad debe estar entre 0,0001 y 9999999999,9999.")]
    decimal? QuantityRequired);

/// <summary>Receta de un producto; <c>items</c> vacío indica que no consume stock.</summary>
public sealed record RecipeResponse(long MenuItemId, IReadOnlyList<RecipeItemResponse> Items)
{
    internal static RecipeResponse From(RecipeDetails recipe) => new(
        recipe.MenuItemId,
        [.. recipe.Items.Select(item => new RecipeItemResponse(item.IngredientId, item.QuantityRequired))]);
}

/// <summary>Ingrediente de una receta; <c>quantityRequired</c> está en su unidad base.</summary>
public sealed record RecipeItemResponse(long IngredientId, decimal QuantityRequired);
