using System.ComponentModel.DataAnnotations;

namespace web_robotics.Models;

public sealed class LabContactForm
{
    [Required(ErrorMessage = "Hãy nhập họ và tên."), StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Hãy nhập email."), EmailAddress(ErrorMessage = "Email chưa hợp lệ."), StringLength(254)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Hãy nhập nội dung."), StringLength(2000, MinimumLength = 10, ErrorMessage = "Nhập nội dung từ 10 đến 2.000 ký tự.")]
    public string Message { get; set; } = "";
}
