using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Administration;

internal sealed class EmployeeRepository(BuenaOndaDbContext dbContext) : IEmployeeRepository
{
    public async Task<Page<Employee>> ListAsync(
        bool onlyActive,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Set<Employee>().AsNoTracking();

        if (onlyActive)
        {
            query = query.Where(employee => employee.IsActive);
        }

        var total = await query.CountAsync(cancellationToken);
        var employees = await query
            .OrderBy(employee => employee.LastName)
            .ThenBy(employee => employee.FirstName)
            .ThenBy(employee => employee.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new Page<Employee>(employees, total);
    }

    public Task<Employee?> FindAsync(long id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Employee>().SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

    public async Task<Employee?> FindForAssignmentAsync(long id, CancellationToken cancellationToken = default)
    {
        // El bloqueo va aparte: SELECT * no trae la columna xmin que usa la versión.
        await dbContext.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM employees WHERE id = {id} FOR NO KEY UPDATE",
            cancellationToken);

        // Consulta posterior al bloqueo: ve lo que confirmaron las transacciones anteriores.
        return await FindAsync(id, cancellationToken);
    }

    public Task<bool> IsCodeTakenAsync(
        string employeeCode,
        long? exceptId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Set<Employee>().AnyAsync(
            employee => employee.EmployeeCode == employeeCode && employee.Id != exceptId,
            cancellationToken);

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        dbContext.Add(employee);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
