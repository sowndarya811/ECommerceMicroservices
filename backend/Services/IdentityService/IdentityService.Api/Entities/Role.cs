
namespace IdentityService.Api.Entities;

public class Role
{
    public int RoleId { get; set; }

    public string RoleName { get; set; } = string.Empty;

    // One role can belong to many users
    public ICollection<User> Users { get; set; }
        = new List<User>();
}
