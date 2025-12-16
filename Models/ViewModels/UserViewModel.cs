using System.Collections.Generic;

namespace GasicLPGMvc.Models.ViewModels
{
    public class UserListItem
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string RoleName { get; set; } = "";
    }

    // Hindi na kailangan sa UI ngayon, pero ok lang iwan for future.
    public class UserEditViewModel
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public int RoleId { get; set; }
        public string Password { get; set; } = "";
        public string ConfirmPassword { get; set; } = "";
        public List<RoleItem> Roles { get; set; } = new();
    }

    public class RoleItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }
}
