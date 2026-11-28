using System.ComponentModel.DataAnnotations;

namespace HotelCRM.GUI.Inputs;

/// <summary>
/// Fields of the gift form on frm204. First layer of checks; <c>Reward</c> checks again and its message is
/// shown in the same form.
/// </summary>
public sealed class RewardInput
{
    /// <summary>Gift being edited; null when adding a new one.</summary>
    public int? RewardId { get; set; }

    /// <summary>Name of the gift.</summary>
    [Required(ErrorMessage = "Nhập tên quà.")]
    [StringLength(100, ErrorMessage = "Tên quà tối đa 100 ký tự.")]
    public string? Name { get; set; }

    /// <summary>Points for one unit.</summary>
    [Required(ErrorMessage = "Nhập điểm quy đổi.")]
    [Range(1, 1_000_000, ErrorMessage = "Điểm quy đổi phải từ 1 đến 1.000.000.")]
    public int? PointsCost { get; set; }

    /// <summary>Stored name of the minimum tier (Standard, Silver, Gold, VIP).</summary>
    [Required(ErrorMessage = "Chọn hạng tối thiểu.")]
    public string? MinTier { get; set; }

    /// <summary>Units in stock.</summary>
    [Required(ErrorMessage = "Nhập số lượng.")]
    [Range(0, 100_000, ErrorMessage = "Số lượng phải từ 0 đến 100.000.")]
    public int? Quantity { get; set; }

    /// <summary>Whether the gift is offered.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Go back to the default gift icon (ignored when a new picture is chosen).</summary>
    public bool RemoveImage { get; set; }
}
