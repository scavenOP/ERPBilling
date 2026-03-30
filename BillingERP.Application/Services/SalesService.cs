using BillingERP.Core.Entities;
using BillingERP.Core.Enums;
using BillingERP.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace BillingERP.Application.Services;

public class SalesService : ISalesService
{
    private readonly IUnitOfWork _uow;
    private readonly IProductService _productService;
    private readonly ILogger<SalesService> _logger;

    public SalesService(IUnitOfWork uow, IProductService productService, ILogger<SalesService> logger)
    {
        _uow = uow;
        _productService = productService;
        _logger = logger;
    }

    public async Task<SalesOrder> CreateSaleAsync(SalesOrder order)
    {
        await _uow.BeginTransactionAsync();
        try
        {
            if (string.IsNullOrWhiteSpace(order.OrderNumber))
                order.OrderNumber = await GenerateOrderNumberAsync();

            CalculateOrderTotals(order);

            await _uow.Repository<SalesOrder>().AddAsync(order);

            foreach (var item in order.Items)
            {
                await _productService.UpdateStockAsync(
                    item.ProductId, item.Quantity,
                    StockMovementType.Sale, order.OrderNumber);
            }

            if (order.PaidAmount >= order.GrandTotal)
            {
                order.PaymentStatus = PaymentStatus.Completed;
                order.Status = OrderStatus.Confirmed;
                order.ChangeAmount = order.PaidAmount - order.GrandTotal;
                order.DueAmount = 0;
            }
            else if (order.PaidAmount > 0)
            {
                order.PaymentStatus = PaymentStatus.PartiallyPaid;
                order.DueAmount = order.GrandTotal - order.PaidAmount;
                order.Status = OrderStatus.Confirmed;
            }
            else
            {
                order.DueAmount = order.GrandTotal;
            }

            if (order.CustomerId.HasValue && order.DueAmount > 0)
            {
                var customer = await _uow.Repository<Customer>().GetByIdAsync(order.CustomerId.Value);
                if (customer != null)
                {
                    customer.OutstandingBalance += order.DueAmount;
                    await _uow.Repository<Customer>().UpdateAsync(customer);
                }
            }

            await _uow.SaveChangesAsync();
            await _uow.CommitTransactionAsync();

            _logger.LogInformation("Sale created: {OrderNumber}, Total: {Total}", order.OrderNumber, order.GrandTotal);
            return order;
        }
        catch
        {
            await _uow.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<SalesOrder?> GetSaleByIdAsync(Guid id)
        => await _uow.Repository<SalesOrder>().GetByIdAsync(id);

    public async Task<SalesOrder?> GetSaleByNumberAsync(string orderNumber)
        => await _uow.Repository<SalesOrder>().FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

    public async Task<IReadOnlyList<SalesOrder>> GetSalesAsync(DateTime? from, DateTime? to, int page = 1, int pageSize = 50)
    {
        return await _uow.Repository<SalesOrder>().GetPagedAsync(page, pageSize,
            o => (!from.HasValue || o.OrderDate >= from.Value) &&
                 (!to.HasValue || o.OrderDate <= to.Value),
            o => o.OrderDate, descending: true);
    }

    public async Task<IReadOnlyList<SalesOrder>> GetSalesByCustomerAsync(Guid customerId, int page = 1, int pageSize = 50)
        => await _uow.Repository<SalesOrder>().GetPagedAsync(page, pageSize,
            o => o.CustomerId == customerId, o => o.OrderDate, descending: true);

    public async Task<SalesOrder> UpdateSaleAsync(SalesOrder order)
    {
        order.UpdatedAt = DateTime.UtcNow;
        CalculateOrderTotals(order);
        await _uow.Repository<SalesOrder>().UpdateAsync(order);
        await _uow.SaveChangesAsync();
        return order;
    }

    public async Task CancelSaleAsync(Guid id, string reason)
    {
        await _uow.BeginTransactionAsync();
        try
        {
            var order = await _uow.Repository<SalesOrder>().GetByIdAsync(id)
                ?? throw new InvalidOperationException("Order not found.");

            order.Status = OrderStatus.Cancelled;
            order.Notes = $"{order.Notes}\nCancelled: {reason}";

            var items = await _uow.Repository<SalesOrderItem>().GetAsync(i => i.SalesOrderId == id);
            foreach (var item in items)
            {
                await _productService.UpdateStockAsync(item.ProductId, item.Quantity, StockMovementType.Return, $"Cancel-{order.OrderNumber}");
            }

            if (order.CustomerId.HasValue && order.DueAmount > 0)
            {
                var customer = await _uow.Repository<Customer>().GetByIdAsync(order.CustomerId.Value);
                if (customer != null)
                {
                    customer.OutstandingBalance -= order.DueAmount;
                    await _uow.Repository<Customer>().UpdateAsync(customer);
                }
            }

            await _uow.Repository<SalesOrder>().UpdateAsync(order);
            await _uow.SaveChangesAsync();
            await _uow.CommitTransactionAsync();
        }
        catch
        {
            await _uow.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<SalesOrder> ProcessReturnAsync(Guid orderId, List<SalesOrderItem> returnItems, string reason)
    {
        await _uow.BeginTransactionAsync();
        try
        {
            var original = await _uow.Repository<SalesOrder>().GetByIdAsync(orderId)
                ?? throw new InvalidOperationException("Order not found.");

            var returnOrder = new SalesOrder
            {
                OrderNumber = await GenerateOrderNumberAsync(),
                OrderDate = DateTime.UtcNow,
                CustomerId = original.CustomerId,
                CustomerName = original.CustomerName,
                Status = OrderStatus.Returned,
                PaymentMethod = original.PaymentMethod,
                Notes = $"Return for {original.OrderNumber}. Reason: {reason}",
                CashierId = original.CashierId
            };

            foreach (var item in returnItems)
            {
                item.SalesOrderId = returnOrder.Id;
                returnOrder.Items.Add(item);
                await _productService.UpdateStockAsync(item.ProductId, item.Quantity, StockMovementType.Return, returnOrder.OrderNumber);
            }

            CalculateOrderTotals(returnOrder);
            returnOrder.GrandTotal = -returnOrder.GrandTotal;

            await _uow.Repository<SalesOrder>().AddAsync(returnOrder);
            await _uow.SaveChangesAsync();
            await _uow.CommitTransactionAsync();

            return returnOrder;
        }
        catch
        {
            await _uow.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<string> GenerateOrderNumberAsync()
    {
        var today = DateTime.UtcNow.ToString("yyyyMMdd");
        var count = await _uow.Repository<SalesOrder>().CountAsync(
            o => o.OrderDate.Date == DateTime.UtcNow.Date);
        return $"SO-{today}-{(count + 1):D4}";
    }

    public async Task<SalesSummary> GetSalesSummaryAsync(DateTime from, DateTime to)
    {
        var orders = await _uow.Repository<SalesOrder>().GetAsync(
            o => o.OrderDate >= from && o.OrderDate <= to &&
                 o.Status != OrderStatus.Cancelled);

        var orderIds = orders.Select(o => o.Id).ToHashSet();
        var items = await _uow.Repository<SalesOrderItem>().GetAsync(
            i => orderIds.Contains(i.SalesOrderId));

        return new SalesSummary
        {
            TotalSales = orders.Sum(o => o.GrandTotal),
            TotalCost = items.Sum(i => i.CostPrice * i.Quantity),
            GrossProfit = orders.Sum(o => o.GrandTotal) - items.Sum(i => i.CostPrice * i.Quantity),
            TotalTax = orders.Sum(o => o.TaxAmount),
            TotalDiscount = orders.Sum(o => o.DiscountAmount),
            TotalTransactions = orders.Count,
            AverageOrderValue = orders.Count > 0 ? orders.Average(o => o.GrandTotal) : 0,
            CashSales = orders.Where(o => o.PaymentMethod == PaymentMethod.Cash).Sum(o => o.GrandTotal),
            UPISales = orders.Where(o => o.PaymentMethod == PaymentMethod.UPI).Sum(o => o.GrandTotal),
            CardSales = orders.Where(o => o.PaymentMethod == PaymentMethod.CreditCard || o.PaymentMethod == PaymentMethod.DebitCard).Sum(o => o.GrandTotal),
            CreditSales = orders.Where(o => o.PaymentMethod == PaymentMethod.Credit).Sum(o => o.GrandTotal)
        };
    }

    public async Task<IReadOnlyList<SalesOrder>> GetPendingOrdersAsync()
        => await _uow.Repository<SalesOrder>().GetAsync(
            o => o.Status == OrderStatus.OnHold,
            o => o.Items);

    public async Task HoldOrderAsync(Guid id)
    {
        var order = await _uow.Repository<SalesOrder>().GetByIdAsync(id)
            ?? throw new InvalidOperationException("Order not found.");
        order.Status = OrderStatus.OnHold;
        await _uow.Repository<SalesOrder>().UpdateAsync(order);
        await _uow.SaveChangesAsync();
    }

    public async Task ResumeOrderAsync(Guid id)
    {
        var order = await _uow.Repository<SalesOrder>().GetByIdAsync(id)
            ?? throw new InvalidOperationException("Order not found.");
        order.Status = OrderStatus.Draft;
        await _uow.Repository<SalesOrder>().UpdateAsync(order);
        await _uow.SaveChangesAsync();
    }

    private static void CalculateOrderTotals(SalesOrder order)
    {
        decimal subTotal = 0, taxTotal = 0, discountTotal = 0;

        foreach (var item in order.Items)
        {
            var lineSubtotal = item.UnitPrice * item.Quantity;

            item.DiscountAmount = item.DiscountType switch
            {
                DiscountType.Percentage => lineSubtotal * item.DiscountValue / 100m,
                DiscountType.FixedAmount => item.DiscountValue,
                _ => 0
            };

            var taxableAmount = lineSubtotal - item.DiscountAmount;
            item.TaxAmount = taxableAmount * item.TaxRate / 100m;

            if (item.TaxType is TaxType.GST or TaxType.CGST or TaxType.SGST)
            {
                item.CGSTAmount = item.TaxAmount / 2;
                item.SGSTAmount = item.TaxAmount / 2;
                item.IGSTAmount = 0;
            }
            else if (item.TaxType == TaxType.IGST)
            {
                item.IGSTAmount = item.TaxAmount;
                item.CGSTAmount = 0;
                item.SGSTAmount = 0;
            }

            item.LineTotal = taxableAmount + item.TaxAmount;

            subTotal += taxableAmount;
            taxTotal += item.TaxAmount;
            discountTotal += item.DiscountAmount;
        }

        order.SubTotal = subTotal;
        order.TaxAmount = taxTotal;
        order.DiscountAmount = discountTotal;

        var orderDiscount = order.DiscountType switch
        {
            DiscountType.Percentage => (subTotal + taxTotal) * order.DiscountValue / 100m,
            DiscountType.FixedAmount => order.DiscountValue,
            _ => 0m
        };
        order.DiscountAmount += orderDiscount;

        var total = subTotal + taxTotal - orderDiscount;
        order.RoundOff = Math.Round(total) - total;
        order.GrandTotal = Math.Round(total + order.RoundOff, 2);
    }
}
