using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Administration;

namespace BuenaOnda.Application.Administration;

public interface IEmployeeRepository
{
    /// <summary>Empleados ordenados por apellido y nombre.</summary>
    Task<Page<Employee>> ListAsync(bool onlyActive, PageRequest page, CancellationToken cancellationToken = default);

    Task<Employee?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Como <see cref="FindAsync"/>, para asignarlo a una operación: hasta que termine la transacción en
    /// curso, ninguna otra puede modificarlo ni asignarlo.
    /// </summary>
    Task<Employee?> FindForAssignmentAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Si otro empleado, distinto de <paramref name="exceptId"/>, ya usa el código.</summary>
    Task<bool> IsCodeTakenAsync(
        string employeeCode,
        long? exceptId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el empleado de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(Employee employee, CancellationToken cancellationToken = default);
}
