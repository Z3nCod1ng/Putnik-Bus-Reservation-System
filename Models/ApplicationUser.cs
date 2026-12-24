using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace AutobuskeKarte.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(80)]
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public int? CarrierId { get; set; }
    public Carrier? Carrier { get; set; }
}
