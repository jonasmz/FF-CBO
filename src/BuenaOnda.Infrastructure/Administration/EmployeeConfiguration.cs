using BuenaOnda.Domain.Administration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Administration;

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("employees");

        builder.Property(employee => employee.EmployeeCode).HasMaxLength(Employee.CodeMaxLength);
        builder.Property(employee => employee.FirstName).HasMaxLength(Employee.NameMaxLength);
        builder.Property(employee => employee.LastName).HasMaxLength(Employee.NameMaxLength);
        builder.Property(employee => employee.Phone).HasMaxLength(Employee.PhoneMaxLength);
        builder.Property(employee => employee.IsActive).HasDefaultValue(true).ValueGeneratedNever();
        builder.Property(employee => employee.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(employee => employee.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(employee => employee.Version).IsRowVersion();

        // En la migración se crea como restricción: Fluent API no admite una única sobre una columna opcional.
        builder.HasIndex(employee => employee.EmployeeCode)
            .IsUnique()
            .HasDatabaseName("uq_employees_employee_code");
    }
}
