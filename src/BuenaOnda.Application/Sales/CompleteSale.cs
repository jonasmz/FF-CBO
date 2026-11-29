using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Cash;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Completa una venta en una sola transacción: la marca, asienta su total y sus ajustes confirmados en la caja
/// abierta y consume el stock según las recetas vigentes.
/// </summary>
public sealed class CompleteSale(
    ISaleRepository sales,
    ICashSessionRepository sessions,
    ICashLedger cashLedger,
    IRecipeRepository recipes,
    IStockLedger stockLedger,
    ICurrentUser currentUser,
    IUserAdministration users,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<SaleDetails>> ExecuteAsync(
        long saleId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("Completar requiere un usuario autenticado.");
                var account = await users.FindAsync(userId, token);

                // Se bloquea siempre en este orden: venta, caja, productos e ingredientes.
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var open = await sessions.FindOpenAsync(token);

                if (open is null)
                {
                    return CashErrors.SessionRequired;
                }

                var session = await sessions.LockAsync(open.Id, token)
                    ?? throw new InvalidOperationException("La sesión de caja abierta ya no existe.");

                // Bloqueadas: las recetas no cambian mientras se consumen.
                var sold = new List<Recipe>();

                foreach (var menuItemId in sale.Items.Select(item => item.MenuItemId).Distinct().Order())
                {
                    sold.Add(await recipes.LockAsync(menuItemId, token));
                }

                var ingredients = await stockLedger.LockManyAsync(
                    [.. sold.SelectMany(recipe => recipe.Items).Select(item => item.IngredientId)], token);
                var oldValues = SaleAudit.Completion(sale, ingredients);

                var completed = sale.Complete(
                    session, sold, ingredients, userId, account?.EmployeeId, timeProvider.GetUtcNow());

                if (completed.IsFailure)
                {
                    return completed.Error;
                }

                var completion = completed.Value;

                await sales.SaveAsync(sale, token);
                await cashLedger.AddAsync(completion.CashEntry, token);

                foreach (var entry in completion.AdjustmentEntries)
                {
                    await cashLedger.AddAsync(entry, token);
                }

                var recorded = await stockLedger.RecordAsync(completion.StockMovements, token);

                if (recorded.IsFailure)
                {
                    return recorded.Error;
                }

                audit.Write(SaleAudit.OnSale(SaleAudit.Completed, saleId) with
                {
                    OldValues = oldValues,
                    NewValues = SaleAudit.Completion(sale, ingredients, completion),
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);
}
