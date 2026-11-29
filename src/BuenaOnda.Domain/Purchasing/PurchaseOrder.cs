using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Domain.Purchasing;

/// <summary>Ingrediente, cantidad y precio que se piden en una línea de compra.</summary>
public sealed record PurchaseLine(Ingredient Ingredient, decimal Quantity, decimal UnitPrice);

/// <summary>
/// Orden de compra con sus líneas. Solo en borrador admite cambios (RN-06-02).
/// </summary>
public sealed class PurchaseOrder : Entity<long>
{
    public const int OrderNumberMaxLength = 50;
    public const int NotesMaxLength = 1000;

    /// <summary>Mayor importe, de línea o de orden, que admite la persistencia.</summary>
    public const decimal MaxAmount = 999_999_999_999.99m;

    private readonly List<PurchaseOrderItem> _items = [];

    // Para reconstruirla desde la persistencia.
    private PurchaseOrder()
    {
    }

    public long SupplierId { get; private set; }

    /// <summary>Número opcional y único (RN-06-06).</summary>
    public string? OrderNumber { get; private set; }

    public DateOnly OrderDate { get; private set; }

    public PurchaseOrderStatus Status { get; private set; }

    /// <summary>Suma de los totales de línea (RN-06-05).</summary>
    public Money TotalAmount { get; private set; }

    public string? Notes { get; private set; }

    public UserId CreatedByUserId { get; private set; }

    /// <summary>Fecha de recepción; solo la tiene una orden recibida.</summary>
    public DateTimeOffset? ReceivedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Líneas en el orden en que se cargaron, que es el de sus identificadores.</summary>
    public IReadOnlyList<PurchaseOrderItem> Items => [.. _items.OrderBy(item => item.Id)];

    /// <summary>Orden nueva, en borrador. Puede no tener líneas todavía.</summary>
    /// <remarks>
    /// Los textos se recortan, y cantidades y precios se redondean a cuatro decimales. No admite ingredientes
    /// inactivos (RN-05-12).
    /// </remarks>
    public static Result<PurchaseOrder> Create(
        Supplier supplier,
        string? orderNumber,
        DateOnly orderDate,
        string? notes,
        IReadOnlyCollection<PurchaseLine> lines,
        UserId createdByUserId,
        DateTimeOffset now)
    {
        var order = new PurchaseOrder
        {
            Status = PurchaseOrderStatus.Draft,
            CreatedByUserId = createdByUserId,
            CreatedAt = now,
        };
        var applied = order.Update(supplier, orderNumber, orderDate, notes, lines, now);

        if (applied.IsFailure)
        {
            return applied.Error;
        }

        return order;
    }

    /// <summary>
    /// Reemplaza la cabecera y las líneas de un borrador. Devuelve <c>false</c> si no cambió nada, y en ese
    /// caso conserva las líneas y la fecha de modificación.
    /// </summary>
    /// <remarks>Aplica las mismas reglas que <see cref="Create"/>.</remarks>
    public Result<bool> Update(
        Supplier supplier,
        string? orderNumber,
        DateOnly orderDate,
        string? notes,
        IReadOnlyCollection<PurchaseLine> lines,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(supplier);
        ArgumentNullException.ThrowIfNull(lines);

        if (Status != PurchaseOrderStatus.Draft)
        {
            return PurchasingErrors.PurchaseOrderNotDraft;
        }

        var newOrderNumber = Optional(orderNumber);
        var newNotes = Optional(notes);

        if (newOrderNumber?.Length > OrderNumberMaxLength)
        {
            return PurchasingErrors.InvalidOrderNumber;
        }

        if (newNotes?.Length > NotesMaxLength)
        {
            return PurchasingErrors.InvalidNotes;
        }

        var newItems = new List<PurchaseOrderItem>(lines.Count);
        var total = 0m;

        foreach (var line in lines)
        {
            var item = CreateItem(line, now);

            if (item.IsFailure)
            {
                return item.Error;
            }

            newItems.Add(item.Value);
            total += item.Value.LineTotalAmount.Amount;

            if (total > MaxAmount)
            {
                return PurchasingErrors.PurchaseAmountOutOfRange;
            }
        }

        if (supplier.Id == SupplierId
            && newOrderNumber == OrderNumber
            && orderDate == OrderDate
            && newNotes == Notes
            && Items.Select(Content).SequenceEqual(newItems.Select(Content)))
        {
            return false;
        }

        SupplierId = supplier.Id;
        OrderNumber = newOrderNumber;
        OrderDate = orderDate;
        Notes = newNotes;
        TotalAmount = Money.From(total);
        _items.Clear();
        _items.AddRange(newItems);
        UpdatedAt = now;
        return true;
    }

    /// <summary>
    /// Pasa un borrador a pedida. Necesita líneas y un proveedor activo (RN-06-03), con todos sus
    /// ingredientes activos (RN-05-12).
    /// </summary>
    /// <param name="supplier">Proveedor de la orden.</param>
    /// <param name="ingredients">Ingredientes de las líneas, con sus datos vigentes.</param>
    /// <param name="now">Fecha de la transición.</param>
    public Result Order(Supplier supplier, IReadOnlyCollection<Ingredient> ingredients, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(supplier);
        ArgumentNullException.ThrowIfNull(ingredients);

        if (supplier.Id != SupplierId)
        {
            throw new ArgumentException("El proveedor es de otra orden.", nameof(supplier));
        }

        if (Status != PurchaseOrderStatus.Draft)
        {
            return PurchasingErrors.InvalidPurchaseOrderTransition;
        }

        if (_items.Count == 0)
        {
            return PurchasingErrors.EmptyPurchaseOrder;
        }

        if (!supplier.IsActive)
        {
            return PurchasingErrors.SupplierInactive;
        }

        var active = ingredients.Where(ingredient => ingredient.IsActive).Select(ingredient => ingredient.Id)
            .ToHashSet();

        if (!_items.All(item => active.Contains(item.IngredientId)))
        {
            return InventoryErrors.IngredientInactive;
        }

        Status = PurchaseOrderStatus.Ordered;
        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>
    /// Recibe completa una orden pedida (RN-06-07) y devuelve un movimiento de compra por línea (RN-06-08),
    /// que quien llama debe registrar. Cada ingrediente toma como costo el precio de compra (RN-06-09); si la
    /// orden lo repite, queda el de la última línea. Se reciben también los ingredientes desactivados después
    /// de pedirlos (RN-06-12).
    /// </summary>
    /// <param name="ingredients">Ingredientes de las líneas, con sus datos vigentes.</param>
    /// <param name="userId">Usuario que recibe.</param>
    /// <param name="employeeId">Empleado vinculado con el usuario, si tiene.</param>
    /// <param name="now">Fecha de la recepción.</param>
    public Result<IReadOnlyList<StockMovement>> Receive(
        IReadOnlyCollection<Ingredient> ingredients,
        UserId userId,
        long? employeeId,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(ingredients);

        if (Status != PurchaseOrderStatus.Ordered)
        {
            return Result<IReadOnlyList<StockMovement>>.Failure(
                PurchasingErrors.InvalidPurchaseOrderTransition);
        }

        var byId = ingredients.ToDictionary(ingredient => ingredient.Id);
        var movements = new List<StockMovement>(_items.Count);

        // En el orden de los identificadores: el costo final es el de la línea de mayor id.
        foreach (var item in Items)
        {
            byId[item.IngredientId].ApplyPurchasePrice(item.UnitPrice, now);
            movements.Add(StockMovement.Purchase(item, userId, employeeId, now));
        }

        Status = PurchaseOrderStatus.Received;
        ReceivedAt = now;
        UpdatedAt = now;
        return Result<IReadOnlyList<StockMovement>>.Success(movements);
    }

    /// <summary>Anula un borrador o una orden pedida (RN-06-01).</summary>
    public Result Cancel(DateTimeOffset now)
    {
        if (Status is not (PurchaseOrderStatus.Draft or PurchaseOrderStatus.Ordered))
        {
            return PurchasingErrors.InvalidPurchaseOrderTransition;
        }

        Status = PurchaseOrderStatus.Cancelled;
        UpdatedAt = now;
        return Result.Success();
    }

    private static Result<PurchaseOrderItem> CreateItem(PurchaseLine line, DateTimeOffset now)
    {
        var (ingredient, quantity, unitPrice) = line;

        if (quantity is <= 0 or > StockMovement.MaxQuantity || Quantity.From(quantity) == Quantity.Zero)
        {
            return PurchasingErrors.InvalidPurchaseQuantity;
        }

        if (unitPrice is < 0 or > Ingredient.MaxUnitPrice)
        {
            return PurchasingErrors.InvalidPurchasePrice;
        }

        if (!ingredient.IsActive)
        {
            return InventoryErrors.IngredientInactive;
        }

        var roundedQuantity = Quantity.From(quantity);
        var roundedPrice = Math.Round(unitPrice, Ingredient.UnitPriceDecimals, MidpointRounding.AwayFromZero);
        var lineTotal = Money.From(roundedQuantity.Value * roundedPrice);

        if (lineTotal.Amount > MaxAmount)
        {
            return PurchasingErrors.PurchaseAmountOutOfRange;
        }

        return new PurchaseOrderItem(ingredient.Id, roundedQuantity, roundedPrice, lineTotal, now);
    }

    private static (long, Quantity, decimal) Content(PurchaseOrderItem item) =>
        (item.IngredientId, item.Quantity, item.UnitPrice);

    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
