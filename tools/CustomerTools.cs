using System.ComponentModel;
using Microsoft.EntityFrameworkCore;

public sealed class CustomerTools(DbContextOptions<InsuranceDbContext> options)
{
    [Description("Find customers by name, city or customer number. Filters are combined; with none, returns all customers.")]
    public async Task<List<CustomerResult>> FindCustomers(
        [Description("Full or partial name")] string? name = null,
        [Description("City, for example Manchester")] string? city = null,
        [Description("Customer number, for example CUS-1001")] string? customerNumber = null)
    {
        await using var db = new InsuranceDbContext(options);
        IQueryable<Customer> query = db.Customers;

        if (!string.IsNullOrWhiteSpace(name))
        {
            query = query.Where(c => c.FullName.Contains(name));
        }
        if (!string.IsNullOrWhiteSpace(city))
        {
            query = query.Where(c => c.City == city);
        }
        if (!string.IsNullOrWhiteSpace(customerNumber))
        {
            query = query.Where(c => c.CustomerNumber == customerNumber);
        }

        return await query.OrderBy(c => c.CustomerNumber).Select(CustomerResult.FromCustomer).ToListAsync();
    }
}
