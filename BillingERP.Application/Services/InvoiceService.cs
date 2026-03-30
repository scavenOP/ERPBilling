using BillingERP.Core.Entities;
using BillingERP.Core.Enums;
using BillingERP.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace BillingERP.Application.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IUnitOfWork _uow;
    private readonly IStoreProfileService _storeProfileService;
    private readonly ILogger<InvoiceService> _logger;

    public InvoiceService(IUnitOfWork uow, IStoreProfileService storeProfileService, ILogger<InvoiceService> logger)
    {
        _uow = uow;
        _storeProfileService = storeProfileService;
        _logger = logger;
    }

    public async Task<Invoice> GenerateFromSaleAsync(Guid salesOrderId)
    {
        var order = await _uow.Repository<SalesOrder>().GetByIdAsync(salesOrderId)
            ?? throw new InvalidOperationException("Sales order not found.");

        var orderItems = await _uow.Repository<SalesOrderItem>().GetAsync(i => i.SalesOrderId == salesOrderId);

        var invoice = new Invoice
        {
            InvoiceNumber = await GenerateInvoiceNumberAsync(),
            InvoiceDate = DateTime.UtcNow,
            SalesOrderId = salesOrderId,
            CustomerId = order.CustomerId,
            CustomerName = order.CustomerName,
            CustomerPhone = order.CustomerPhone,
            Status = order.PaymentStatus == PaymentStatus.Completed ? InvoiceStatus.Paid : InvoiceStatus.Issued,
            SubTotal = order.SubTotal,
            TaxTotal = order.TaxAmount,
            DiscountTotal = order.DiscountAmount,
            RoundOff = order.RoundOff,
            GrandTotal = order.GrandTotal,
            PaidAmount = order.PaidAmount,
            DueAmount = order.DueAmount,
            IsGSTInvoice = true
        };

        if (order.CustomerId.HasValue)
        {
            var customer = await _uow.Repository<Customer>().GetByIdAsync(order.CustomerId.Value);
            if (customer != null)
            {
                invoice.CustomerGSTIN = customer.GSTIN;
                invoice.CustomerAddress = customer.Address;
            }
        }

        foreach (var item in orderItems)
        {
            var invoiceItem = new InvoiceItem
            {
                InvoiceId = invoice.Id,
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                HSNCode = item.HSNCode,
                SKU = item.ProductSKU,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                DiscountType = item.DiscountType,
                DiscountValue = item.DiscountValue,
                DiscountAmount = item.DiscountAmount,
                TaxableAmount = (item.UnitPrice * item.Quantity) - item.DiscountAmount,
                TaxType = item.TaxType,
                TaxRate = item.TaxRate,
                CGSTRate = item.TaxRate / 2,
                CGSTAmount = item.CGSTAmount,
                SGSTRate = item.TaxRate / 2,
                SGSTAmount = item.SGSTAmount,
                IGSTRate = item.TaxType == TaxType.IGST ? item.TaxRate : 0,
                IGSTAmount = item.IGSTAmount,
                TotalTax = item.TaxAmount,
                LineTotal = item.LineTotal,
                SortOrder = item.SortOrder
            };
            invoice.Items.Add(invoiceItem);
        }

        invoice.CGSTTotal = invoice.Items.Sum(i => i.CGSTAmount);
        invoice.SGSTTotal = invoice.Items.Sum(i => i.SGSTAmount);
        invoice.IGSTTotal = invoice.Items.Sum(i => i.IGSTAmount);

        invoice.AmountInWords = ConvertToWords(invoice.GrandTotal);

        await _uow.Repository<Invoice>().AddAsync(invoice);
        await _storeProfileService.IncrementInvoiceCounterAsync();
        await _uow.SaveChangesAsync();

        _logger.LogInformation("Invoice generated: {InvoiceNumber}", invoice.InvoiceNumber);
        return invoice;
    }

    public async Task<Invoice?> GetByIdAsync(Guid id)
        => await _uow.Repository<Invoice>().GetByIdAsync(id);

    public async Task<Invoice?> GetByNumberAsync(string invoiceNumber)
        => await _uow.Repository<Invoice>().FirstOrDefaultAsync(i => i.InvoiceNumber == invoiceNumber);

    public async Task<IReadOnlyList<Invoice>> GetInvoicesAsync(DateTime? from, DateTime? to, InvoiceStatus? status = null, int page = 1, int pageSize = 50)
    {
        return await _uow.Repository<Invoice>().GetPagedAsync(page, pageSize,
            i => (!from.HasValue || i.InvoiceDate >= from.Value) &&
                 (!to.HasValue || i.InvoiceDate <= to.Value) &&
                 (!status.HasValue || i.Status == status.Value),
            i => i.InvoiceDate, descending: true);
    }

    public async Task<Invoice> UpdateAsync(Invoice invoice)
    {
        await _uow.Repository<Invoice>().UpdateAsync(invoice);
        await _uow.SaveChangesAsync();
        return invoice;
    }

    public async Task CancelInvoiceAsync(Guid id, string reason)
    {
        var invoice = await _uow.Repository<Invoice>().GetByIdAsync(id)
            ?? throw new InvalidOperationException("Invoice not found.");
        invoice.Status = InvoiceStatus.Cancelled;
        invoice.Notes = $"{invoice.Notes}\nCancelled: {reason}";
        await _uow.Repository<Invoice>().UpdateAsync(invoice);
        await _uow.SaveChangesAsync();
    }

    public async Task<string> GenerateInvoiceNumberAsync()
    {
        var profile = await _storeProfileService.GetAsync();
        var prefix = profile?.InvoicePrefix ?? "INV";
        var fy = GetFinancialYear(profile?.FinancialYearStartMonth ?? 4);
        var next = profile?.NextInvoiceNumber ?? 1;
        return $"{prefix}/{fy}/{next:D6}";
    }

    public async Task MarkAsPaidAsync(Guid id)
    {
        var invoice = await _uow.Repository<Invoice>().GetByIdAsync(id)
            ?? throw new InvalidOperationException("Invoice not found.");
        invoice.Status = InvoiceStatus.Paid;
        invoice.PaidAmount = invoice.GrandTotal;
        invoice.DueAmount = 0;
        await _uow.Repository<Invoice>().UpdateAsync(invoice);
        await _uow.SaveChangesAsync();
    }

    public Task<byte[]> GeneratePdfAsync(Guid id)
    {
        // PDF generation placeholder — integrate a library like QuestPDF or iTextSharp
        return Task.FromResult(Array.Empty<byte>());
    }

    public async Task<string> GenerateThermalPrintDataAsync(Guid id)
    {
        var invoice = await _uow.Repository<Invoice>().GetByIdAsync(id)
            ?? throw new InvalidOperationException("Invoice not found.");

        var items = await _uow.Repository<InvoiceItem>().GetAsync(i => i.InvoiceId == id);
        var profile = await _storeProfileService.GetAsync();

        var lines = new List<string>
        {
            profile?.StoreName ?? "STORE",
            profile?.Address ?? "",
            $"Ph: {profile?.Phone}",
            profile?.GSTIN != null ? $"GSTIN: {profile.GSTIN}" : "",
            new string('-', 42),
            $"Invoice: {invoice.InvoiceNumber}",
            $"Date: {invoice.InvoiceDate:dd/MM/yyyy HH:mm}",
            invoice.CustomerName != null ? $"Customer: {invoice.CustomerName}" : "",
            invoice.CustomerGSTIN != null ? $"GSTIN: {invoice.CustomerGSTIN}" : "",
            new string('-', 42),
            "Item              Qty   Rate    Amount",
            new string('-', 42)
        };

        foreach (var item in items)
        {
            var name = item.ProductName.Length > 18 ? item.ProductName[..18] : item.ProductName.PadRight(18);
            lines.Add($"{name}{item.Quantity,5:F1}{item.UnitPrice,7:F2}{item.LineTotal,9:F2}");
            if (item.DiscountAmount > 0)
                lines.Add($"  Disc: -{item.DiscountAmount:F2}");
        }

        lines.Add(new string('-', 42));
        lines.Add($"{"Sub Total:",-30}{invoice.SubTotal,12:F2}");
        if (invoice.CGSTTotal > 0) lines.Add($"{"CGST:",-30}{invoice.CGSTTotal,12:F2}");
        if (invoice.SGSTTotal > 0) lines.Add($"{"SGST:",-30}{invoice.SGSTTotal,12:F2}");
        if (invoice.IGSTTotal > 0) lines.Add($"{"IGST:",-30}{invoice.IGSTTotal,12:F2}");
        if (invoice.DiscountTotal > 0) lines.Add($"{"Discount:",-30}{-invoice.DiscountTotal,12:F2}");
        if (invoice.RoundOff != 0) lines.Add($"{"Round Off:",-30}{invoice.RoundOff,12:F2}");
        lines.Add(new string('=', 42));
        lines.Add($"{"GRAND TOTAL:",-30}{invoice.GrandTotal,12:F2}");
        lines.Add(new string('=', 42));
        if (invoice.AmountInWords != null) lines.Add($"Rs. {invoice.AmountInWords}");
        lines.Add("");
        lines.Add(profile?.FooterMessage ?? "Thank you for your business!");
        if (profile?.UPIId != null) lines.Add($"UPI: {profile.UPIId}");

        return string.Join("\n", lines.Where(l => !string.IsNullOrEmpty(l)));
    }

    public async Task<Invoice> CreateCreditNoteAsync(Guid originalInvoiceId, List<InvoiceItem> returnItems, string reason)
    {
        var original = await _uow.Repository<Invoice>().GetByIdAsync(originalInvoiceId)
            ?? throw new InvalidOperationException("Original invoice not found.");

        var creditNote = new Invoice
        {
            InvoiceNumber = await GenerateInvoiceNumberAsync(),
            InvoiceDate = DateTime.UtcNow,
            CustomerId = original.CustomerId,
            CustomerName = original.CustomerName,
            Status = InvoiceStatus.Issued,
            Notes = $"Credit Note for {original.InvoiceNumber}. Reason: {reason}",
            Items = returnItems
        };

        creditNote.SubTotal = -returnItems.Sum(i => i.TaxableAmount);
        creditNote.TaxTotal = -returnItems.Sum(i => i.TotalTax);
        creditNote.GrandTotal = creditNote.SubTotal + creditNote.TaxTotal;

        await _uow.Repository<Invoice>().AddAsync(creditNote);
        await _uow.SaveChangesAsync();
        return creditNote;
    }

    private static string GetFinancialYear(int startMonth)
    {
        var now = DateTime.UtcNow;
        var yearStart = now.Month >= startMonth ? now.Year : now.Year - 1;
        var yearEnd = yearStart + 1;
        return $"{yearStart % 100:D2}-{yearEnd % 100:D2}";
    }

    private static string ConvertToWords(decimal amount)
    {
        var rupees = (long)Math.Floor(amount);
        var paise = (int)((amount - rupees) * 100);

        var result = NumberToWords(rupees) + " Rupees";
        if (paise > 0)
            result += " and " + NumberToWords(paise) + " Paise";
        result += " Only";
        return result;
    }

    private static string NumberToWords(long number)
    {
        if (number == 0) return "Zero";

        var ones = new[] { "", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine",
            "Ten", "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen" };
        var tens = new[] { "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety" };

        if (number < 20) return ones[number];
        if (number < 100) return tens[number / 10] + (number % 10 > 0 ? " " + ones[number % 10] : "");
        if (number < 1000) return ones[number / 100] + " Hundred" + (number % 100 > 0 ? " and " + NumberToWords(number % 100) : "");
        if (number < 100000) return NumberToWords(number / 1000) + " Thousand" + (number % 1000 > 0 ? " " + NumberToWords(number % 1000) : "");
        if (number < 10000000) return NumberToWords(number / 100000) + " Lakh" + (number % 100000 > 0 ? " " + NumberToWords(number % 100000) : "");
        return NumberToWords(number / 10000000) + " Crore" + (number % 10000000 > 0 ? " " + NumberToWords(number % 10000000) : "");
    }
}
