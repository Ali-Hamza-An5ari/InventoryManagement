using System.ComponentModel.DataAnnotations;

namespace Inventory.Web.Domain;

public enum MovementType
{
    [Display(Name = "In (goods received)")]
    In = 1,

    [Display(Name = "Out (goods issued)")]
    Out = 2
}
