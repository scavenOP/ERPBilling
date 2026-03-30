namespace BillingERP.UI.Services;

public class RazorpayResult
{
    public bool Success { get; set; }
    public bool WasDismissed { get; set; }
    public string PaymentId { get; set; } = "";
    public string OrderId { get; set; } = "";
    public string Signature { get; set; } = "";
    public string ErrorCode { get; set; } = "";
    public string ErrorDescription { get; set; } = "";
    public string ErrorReason { get; set; } = "";

    public static RazorpayResult Succeeded(string paymentId, string orderId, string signature)
        => new() { Success = true, PaymentId = paymentId, OrderId = orderId, Signature = signature };

    public static RazorpayResult Failed(string code, string description, string reason)
        => new() { Success = false, ErrorCode = code, ErrorDescription = description, ErrorReason = reason };

    public static RazorpayResult Dismissed()
        => new() { Success = false, WasDismissed = true };
}
