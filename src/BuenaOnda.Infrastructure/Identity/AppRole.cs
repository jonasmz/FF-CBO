using Microsoft.AspNetCore.Identity;

namespace BuenaOnda.Infrastructure.Identity;

public sealed class AppRole : IdentityRole<long>
{
    public AppRole()
    {
    }

    public AppRole(string name)
        : base(name)
    {
    }
}
