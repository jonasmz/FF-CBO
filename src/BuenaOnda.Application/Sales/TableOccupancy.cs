namespace BuenaOnda.Application.Sales;

/// <summary>Mesa y, si está ocupada, su venta abierta.</summary>
public sealed record TableOccupancy(
    long TableId,
    int TableNumber,
    string? Name,
    short Capacity,
    bool IsActive,
    long? OpenSaleId);
