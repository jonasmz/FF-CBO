namespace BuenaOnda.Application.Identity;

/// <summary>Datos del empleado que se da de alta junto con un usuario.</summary>
public sealed record NewEmployeeData(string? EmployeeCode, string FirstName, string LastName, string? Phone);
