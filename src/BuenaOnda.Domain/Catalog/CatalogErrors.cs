using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Catalog;

public static class CatalogErrors
{
    public static readonly DomainError CategoryNotFound = DomainError.NotFound(
        "categories.not_found",
        "La categoría no existe.");

    public static readonly DomainError CategoryModified = DomainError.Conflict(
        "categories.modified",
        "La categoría cambió desde que se leyó. Vuelva a consultarla e intente de nuevo.");

    public static readonly DomainError CategoryNameTaken = DomainError.Conflict(
        "categories.name_taken",
        "Ya existe una categoría con ese nombre.");

    public static readonly DomainError InvalidCategoryName = DomainError.Validation(
        "categories.invalid_name",
        $"El nombre es obligatorio y no puede superar los {Category.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidCategoryDescription = DomainError.Validation(
        "categories.invalid_description",
        $"La descripción no puede superar los {Category.DescriptionMaxLength} caracteres.");
}
