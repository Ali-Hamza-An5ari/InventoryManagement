namespace Inventory.Web.Domain;

public enum MovementType: byte
{
    [Display(Name = "In (goods received)")]
    In = 1,

    [Display(Name = "Out (goods issued)")]
    Out = 2
}
