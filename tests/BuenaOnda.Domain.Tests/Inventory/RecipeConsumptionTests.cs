using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Domain.Tests.Inventory;

public class RecipeConsumptionTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Consumption_multiplies_each_recipe_quantity_by_the_units()
    {
        var bread = Ingredient.Create("Pan", "u", 100m, Now).Value;
        var meat = Ingredient.Create("Carne", "g", 10m, Now).Value;
        // El identificador lo asigna la persistencia; aquí se fija a mano.
        SetId(bread, 1);
        SetId(meat, 2);
        var recipe = Recipe.Create(1, [new RecipeLine(bread, 1m), new RecipeLine(meat, 150m)], Now).Value;

        var consumption = recipe.ConsumptionFor(2m);

        Assert.Equal(
            [new IngredientConsumption(1, Quantity.From(2m)), new IngredientConsumption(2, Quantity.From(300m))],
            consumption);
    }

    private static void SetId(Ingredient ingredient, long id) =>
        typeof(Ingredient).BaseType!.GetProperty(nameof(Ingredient.Id))!.SetValue(ingredient, id);
}
