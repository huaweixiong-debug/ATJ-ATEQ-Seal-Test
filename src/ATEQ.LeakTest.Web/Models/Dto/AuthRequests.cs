namespace ATEQ.LeakTest.Web.Models.Dto;

public class LoginRequest
{
    public string? OperatorId { get; set; }
    public string? OperatorName { get; set; }
    public string Password { get; set; } = string.Empty;
}
