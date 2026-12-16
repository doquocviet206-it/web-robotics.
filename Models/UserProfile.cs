using System.ComponentModel.DataAnnotations;
using web_robotics.Data;

namespace web_robotics.Models;

public sealed class UserProfile
{
    [Key]
    public int AccountId { get; set; }

    [Display(Name = "Họ và tên"), StringLength(80, ErrorMessage = "Họ và tên tối đa 80 ký tự.")]
    public string? DisplayName { get; set; }

    [Display(Name = "Email liên hệ"), EmailAddress(ErrorMessage = "Địa chỉ email chưa hợp lệ."), StringLength(254)]
    public string? ContactEmail { get; set; }

    [Display(Name = "Số điện thoại"), Phone(ErrorMessage = "Số điện thoại chưa hợp lệ."), StringLength(25)]
    public string? Phone { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    [Display(Name = "Chức vụ"), StringLength(100)]
    public string? JobTitle { get; set; }

    [Display(Name = "Đơn vị công tác"), StringLength(200)]
    public string? Organization { get; set; }

    [Display(Name = "Giới thiệu bản thân"), StringLength(2000)]
    public string? Biography { get; set; }

    public byte[]? Avatar { get; set; }
    [StringLength(20)] public string? AvatarType { get; set; }
}