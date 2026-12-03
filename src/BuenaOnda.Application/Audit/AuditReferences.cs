using System.Text.Json;

namespace BuenaOnda.Application.Audit;

/// <summary>Entidad a la que se refiere un evento sin ser su sujeto.</summary>
public sealed record AuditReference(string EntityType, long EntityId);

/// <summary>
/// Vínculos entre eventos. Un evento refiere a otras entidades con campos como <c>saleId</c> o
/// <c>discountId</c> en sus valores o metadatos; este mapa dice a qué tipo de entidad auditada apunta cada
/// campo.
/// </summary>
public static class AuditReferences
{
    private static readonly Dictionary<string, string> TypeByField = new(StringComparer.Ordinal)
    {
        ["saleId"] = "sale",
        ["discountId"] = "discount",
        ["adjustmentId"] = "sale_adjustment",
        ["refundId"] = "sale_refund",
        ["cashRegisterSessionId"] = "cash_register_session",
        ["sessionId"] = "cash_register_session",
        ["paymentMethodId"] = "payment_method",
        ["employeeId"] = "employee",
        ["tableId"] = "dining_table",
        ["ingredientId"] = "ingredient",
        ["menuItemId"] = "menu_item",
        ["categoryId"] = "category",
        ["supplierId"] = "supplier",
        ["purchaseOrderId"] = "purchase_order",
        ["openedByUserId"] = "user",
        ["closedByUserId"] = "user",
        ["userId"] = "user",
    };

    /// <summary>Campos que apuntan a entidades de ese tipo.</summary>
    public static IReadOnlyList<string> FieldsFor(string entityType) =>
        [.. TypeByField.Where(pair => pair.Value == entityType).Select(pair => pair.Key)];

    /// <summary>Entidades referidas por el evento, sin repetir y sin su propio sujeto.</summary>
    public static IReadOnlyList<AuditReference> Of(AuditEventRecord audit)
    {
        var found = new List<AuditReference>();

        foreach (var values in new JsonElement?[] { audit.NewValues, audit.OldValues, audit.Metadata })
        {
            if (values is not { ValueKind: JsonValueKind.Object } obj)
            {
                continue;
            }

            foreach (var property in obj.EnumerateObject())
            {
                if (TypeByField.TryGetValue(property.Name, out var type)
                    && property.Value.ValueKind == JsonValueKind.Number
                    && property.Value.TryGetInt64(out var id)
                    && !(type == audit.EntityType && id == audit.EntityId))
                {
                    var reference = new AuditReference(type, id);

                    if (!found.Contains(reference))
                    {
                        found.Add(reference);
                    }
                }
            }
        }

        return found;
    }
}
