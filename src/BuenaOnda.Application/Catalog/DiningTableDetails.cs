using System.Globalization;
using BuenaOnda.Domain.Catalog;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Datos de una mesa.
/// </summary>
public sealed record DiningTableDetails(
    long Id,
    int TableNumber,
    string? Name,
    int Capacity,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    /// <param name="table">Mesa ya guardada.</param>
    public static DiningTableDetails From(DiningTable table) => new(
        table.Id,
        table.TableNumber,
        table.Name,
        table.Capacity,
        table.IsActive,
        table.CreatedAt,
        table.UpdatedAt,
        table.Version.ToString(CultureInfo.InvariantCulture));
}
