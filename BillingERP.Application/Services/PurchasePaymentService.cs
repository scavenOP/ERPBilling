using BillingERP.Core.Entities;
using BillingERP.Core.Enums;
using BillingERP.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace BillingERP.Application.Services;

public class PurchaseService : IPurchaseService
{
    private readonly IUnitOfWork _uow;
    private readonly IProductService _productService;
    private readonly ILogger<PurchaseService> _logger;

    public PurchaseService(IUnitOfWork uow, IProductService productService, ILogger<PurchaseService> logger)
    {
        _uow = uow;
        _productService = productService;
        _logger = logger;
    }

    public async Task<PurchaseOrder> CreateAsync(PurchaseOrder po)
    {
        if (string.IsNullOrWhiteSpace(po.PONumber))
            po.PONumber = await GeneratePONumberAsync();

        CalculateTotals(po);
        await _uow.Repository<PurchaseOrder>().AddAsync(po);
        await _uow.SaveChangesAsync();
        _logger.LogInformation("PO created: {PONumber}", po.PONumber);
        return po;
    }

    public async Task<PurchaseOrder?> GetByIdAsync(Guid id)
        => await _uow.Repository<PurchaseOrder>().GetByIdAsync(id);

    public async Task<IReadOnlyList<PurchaseOrder>> GetAllAsync(DateTime? from, DateTime? to, PurchaseOrderStatus? status = null, int page = 1, int pageSize = 50)
    {
        return await _uow.Repository<PurchaseOrder>().GetPagedAsync(page, pageSize,
            po => (!from.HasValue || po.OrderDate >= from.Value) &&
                  (!to.HasValue || po.OrderDate <= to.Value) &&
                  (!status.HasValue || po.Status == status.Value),
            po => po.OrderDate, descending: true);
    }

    public async Task<PurchaseOrder> UpdateAsync(PurchaseOrder po)
    {
        CalculateTotals(po);
        await _uow.Repository<PurchaseOrder>().UpdateAsync(po);
        await _uow.SaveChangesAsync();
        return po;
    }

    public async Task ReceiveStockAsync(Guid poId, List<PurchaseOrderItem> receivedItems)
    {
        await _uow.BeginTransactionAsync();
        try
        {
            var po = await _uow.Repository<PurchaseOrder>().GetByIdAsync(poId)
                ?? throw new InvalidOperationException("PO not found.");

            var existingItems = await _uow.Repository<PurchaseOrderItem>().GetAsync(i => i.PurchaseOrderId == poId);
            bool allReceived = true;

            foreach (var received in receivedItems)
            {
                var existing = existingItems.FirstOrDefault(i => i.ProductId == received.ProductId);
                if (existing != null)
                {
                    existing.ReceivedQuantity += received.ReceivedQuantity;
                    await _uow.Repository<PurchaseOrderItem>().UpdateAsync(existing);

                    await _productService.UpdateStockAsync(
                        received.ProductId, received.ReceivedQuantity,
                        StockMovementType.Purchase, po.PONumber);

                    if (existing.ReceivedQuantity < existing.Quantity) allReceived = false;
                }
            }

            po.Status = allReceived ? PurchaseOrderStatus.Received : PurchaseOrderStatus.PartiallyReceived;
            await _uow.Repository<PurchaseOrder>().UpdateAsync(po);
            await _uow.SaveChangesAsync();
            await _uow.CommitTransactionAsync();
        }
        catch
        {
            await _uow.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task CancelAsync(Guid id, string reason)
    {
        var po = await _uow.Repository<PurchaseOrder>().GetByIdAsync(id)
            ?? throw new InvalidOperationException("PO not found.");
        po.Status = PurchaseOrderStatus.Cancelled;
        po.Notes = $"{po.Notes}\nCancelled: {reason}";
        await _uow.Repository<PurchaseOrder>().UpdateAsync(po);
        await _uow.SaveChangesAsync();
    }

    public async Task<string> GeneratePONumberAsync()
    {
        var today = DateTime.UtcNow.ToString("yyyyMMdd");
        var count = await _uow.Repository<PurchaseOrder>().CountAsync(
            po => po.OrderDate.Date == DateTime.UtcNow.Date);
        return $"PO-{today}-{(count + 1):D4}";
    }

    private static void CalculateTotals(PurchaseOrder po)
    {
        decimal subTotal = 0, taxTotal = 0, discountTotal = 0;
        foreach (var item in po.Items)
        {
            var lineSubtotal = item.UnitCost * item.Quantity;
            item.TaxAmount = lineSubtotal * item.TaxRate / 100m;
            item.LineTotal = lineSubtotal + item.TaxAmount - item.DiscountAmount;
            subTotal += lineSubtotal;
            taxTotal += item.TaxAmount;
            discountTotal += item.DiscountAmount;
        }
        po.SubTotal = subTotal;
        po.TaxAmount = taxTotal;
        po.DiscountAmount = discountTotal;
        po.GrandTotal = subTotal + taxTotal - discountTotal + po.ShippingCost;
        po.DueAmount = po.GrandTotal - po.PaidAmount;
    }
}

public class PaymentService : IPaymentService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(IUnitOfWork uow, ILogger<PaymentService> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<Payment> RecordPaymentAsync(Payment payment)
    {
        if (string.IsNullOrWhiteSpace(payment.PaymentNumber))
            payment.PaymentNumber = await GeneratePaymentNumberAsync();

        payment.Status = PaymentStatus.Completed;
        await _uow.Repository<Payment>().AddAsync(payment);

        if (payment.InvoiceId.HasValue)
        {
            var invoice = await _uow.Repository<Invoice>().GetByIdAsync(payment.InvoiceId.Value);
            if (invoice != null)
            {
                invoice.PaidAmount += payment.Amount;
                invoice.DueAmount = invoice.GrandTotal - invoice.PaidAmount;
                invoice.Status = invoice.DueAmount <= 0 ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
                await _uow.Repository<Invoice>().UpdateAsync(invoice);
            }
        }

        if (payment.CustomerId.HasValue && !payment.IsRefund)
        {
            var customer = await _uow.Repository<Customer>().GetByIdAsync(payment.CustomerId.Value);
            if (customer != null)
            {
                customer.OutstandingBalance -= payment.Amount;
                await _uow.Repository<Customer>().UpdateAsync(customer);
            }
        }

        await _uow.SaveChangesAsync();
        _logger.LogInformation("Payment recorded: {PaymentNumber} Amount: {Amount}", payment.PaymentNumber, payment.Amount);
        return payment;
    }

    public async Task<IReadOnlyList<Payment>> GetPaymentsAsync(DateTime? from, DateTime? to, PaymentMethod? method = null, int page = 1, int pageSize = 50)
    {
        return await _uow.Repository<Payment>().GetPagedAsync(page, pageSize,
            p => (!from.HasValue || p.PaymentDate >= from.Value) &&
                 (!to.HasValue || p.PaymentDate <= to.Value) &&
                 (!method.HasValue || p.Method == method.Value),
            p => p.PaymentDate, descending: true);
    }

    public async Task<Payment?> GetByIdAsync(Guid id) => await _uow.Repository<Payment>().GetByIdAsync(id);

    public async Task<Payment> ProcessRefundAsync(Guid paymentId, decimal amount, string reason)
    {
        var original = await _uow.Repository<Payment>().GetByIdAsync(paymentId)
            ?? throw new InvalidOperationException("Payment not found.");

        var refund = new Payment
        {
            PaymentNumber = await GeneratePaymentNumberAsync(),
            PaymentDate = DateTime.UtcNow,
            Method = original.Method,
            Status = PaymentStatus.Refunded,
            Amount = amount,
            IsRefund = true,
            OriginalPaymentId = paymentId,
            CustomerId = original.CustomerId,
            InvoiceId = original.InvoiceId,
            Notes = $"Refund for {original.PaymentNumber}. Reason: {reason}"
        };

        await _uow.Repository<Payment>().AddAsync(refund);
        await _uow.SaveChangesAsync();
        return refund;
    }

    public async Task<decimal> GetTotalCollectedAsync(DateTime from, DateTime to, PaymentMethod? method = null)
    {
        return await _uow.Repository<Payment>().SumAsync(
            p => p.PaymentDate >= from && p.PaymentDate <= to &&
                 p.Status == PaymentStatus.Completed && !p.IsRefund &&
                 (!method.HasValue || p.Method == method.Value),
            p => p.Amount);
    }

    public async Task<string> GeneratePaymentNumberAsync()
    {
        var today = DateTime.UtcNow.ToString("yyyyMMdd");
        var count = await _uow.Repository<Payment>().CountAsync(
            p => p.PaymentDate.Date == DateTime.UtcNow.Date);
        return $"PAY-{today}-{(count + 1):D4}";
    }
}
