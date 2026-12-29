using System.ComponentModel.DataAnnotations;

namespace InventoryMvcApp.Models;

public class Borrower
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(30)]
    [Display(Name = "ID number")]
    public string IdNumber { get; set; } = string.Empty;

    public List<BorrowRecord> BorrowRecords { get; set; } = [];
}
