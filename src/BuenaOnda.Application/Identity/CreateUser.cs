using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Da de alta un usuario. Si el administrador define la contraseña queda lista para usarse; si no, se le envía
/// el enlace para definirla. Opcionalmente da de alta, en la misma operación, el empleado que queda vinculado.
/// </summary>
public sealed class CreateUser(
    IUserAdministration users,
    IEmployeeRepository employees,
    IIdentityService identity,
    IEmailSender emailSender,
    PasswordResetSettings settings,
    IRestaurantSettingsRepository restaurant,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<UserAccount>> ExecuteAsync(
        string email,
        Role role,
        string? password = null,
        NewEmployeeData? employee = null,
        CancellationToken cancellationToken = default)
    {
        var result = await unitOfWork.ExecuteAsync(
            async token =>
            {
                Employee? newEmployee = null;

                if (employee is not null)
                {
                    var built = Employee.Create(
                        employee.EmployeeCode, employee.FirstName, employee.LastName, employee.Phone,
                        timeProvider.GetUtcNow());

                    if (built.IsFailure)
                    {
                        return built.Error;
                    }

                    newEmployee = built.Value;

                    if (newEmployee.EmployeeCode is { } code && await employees.IsCodeTakenAsync(code, cancellationToken: token))
                    {
                        return AdministrationErrors.EmployeeCodeTaken;
                    }
                }

                var created = await users.CreateAsync(email, role, password, token);

                if (created.IsFailure)
                {
                    return created;
                }

                var account = created.Value;
                audit.Write(IdentityAudit.OnUser(IdentityAudit.UserCreated, account.Id) with
                {
                    NewValues = IdentityAudit.Values(account),
                });

                if (newEmployee is not null)
                {
                    await employees.AddAsync(newEmployee, token);
                    audit.Write(AdministrationAudit.OnEmployee(AdministrationAudit.EmployeeCreated, newEmployee.Id) with
                    {
                        NewValues = AdministrationAudit.Values(newEmployee),
                    });

                    account = await users.SetEmployeeAsync(account.Id, newEmployee.Id, token);
                    audit.Write(new AuditEntry(AdministrationAudit.UserEmployeeLinked, IdentityAudit.UserEntity, account.Id.Value)
                    {
                        OldValues = new Dictionary<string, object?> { ["employeeId"] = null },
                        NewValues = new Dictionary<string, object?> { ["employeeId"] = newEmployee.Id },
                    });
                }

                return Result<UserAccount>.Success(account);
            },
            cancellationToken);

        if (result.IsFailure || password is not null)
        {
            return result;
        }

        // El correo sale solo cuando el alta ya quedó confirmada.
        var invitation = await identity.CreatePasswordResetAsync(result.Value.Email, cancellationToken);

        if (invitation is not null)
        {
            var name = (await restaurant.GetAsync(cancellationToken)).Name;
            await emailSender.SendAsync(InvitationEmail.Create(invitation, settings, name), cancellationToken);
        }

        return result;
    }
}
