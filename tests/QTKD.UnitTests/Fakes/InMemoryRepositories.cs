using QTKD.Api.Entities;
using QTKD.Api.Repositories;

namespace QTKD.UnitTests.Fakes;

public class FakeCustomerRepository : ICustomerRepository
{
    private readonly List<Customer> _customers = [];
    private int _nextId = 1;

    public void Seed(params Customer[] customers)
    {
        foreach (var c in customers)
        {
            if (c.Id == 0)
            {
                c.Id = _nextId++;
            }
            else if (c.Id >= _nextId)
            {
                _nextId = c.Id + 1;
            }

            _customers.Add(c);
        }
    }

    public Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Customer>>(_customers.OrderBy(c => c.Id).ToList());

    public Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_customers.FirstOrDefault(c => c.Id == id));

    public Task<Customer> AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        if (customer.Id == 0)
        {
            customer.Id = _nextId++;
        }

        _customers.Add(customer);
        return Task.FromResult(customer);
    }

    public Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}

public class FakeContractRepository : IContractRepository
{
    private readonly List<Contract> _contracts = [];
    private int _nextId = 1;

    public int UpdateCallCount { get; private set; }

    public void Seed(params Contract[] contracts)
    {
        foreach (var c in contracts)
        {
            if (c.Id == 0)
            {
                c.Id = _nextId++;
            }
            else if (c.Id >= _nextId)
            {
                _nextId = c.Id + 1;
            }

            _contracts.Add(c);
        }
    }

    public Task<IReadOnlyList<Contract>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Contract>>(_contracts.OrderBy(c => c.Id).ToList());

    public Task<Contract?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_contracts.FirstOrDefault(c => c.Id == id));

    public Task<Contract?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_contracts.FirstOrDefault(c => c.Id == id));

    public Task<bool> ContractNoExistsAsync(
        string contractNo,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var exists = _contracts.Any(c =>
            c.ContractNo == contractNo && (!excludeId.HasValue || c.Id != excludeId.Value));
        return Task.FromResult(exists);
    }

    public Task<Contract> AddAsync(Contract contract, CancellationToken cancellationToken = default)
    {
        if (contract.Id == 0)
        {
            contract.Id = _nextId++;
        }

        _contracts.Add(contract);
        return Task.FromResult(contract);
    }

    public Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default)
    {
        UpdateCallCount++;
        return Task.CompletedTask;
    }
}

public class FakePriceListRepository : IPriceListRepository
{
    private readonly List<PriceList> _priceLists = [];
    private readonly List<PriceItem> _priceItems = [];
    private int _nextListId = 1;
    private int _nextItemId = 1;

    public Task<IReadOnlyList<PriceList>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PriceList>>(_priceLists.OrderBy(p => p.Id).ToList());

    public Task<PriceList?> GetByIdWithItemsAsync(int id, CancellationToken cancellationToken = default)
    {
        var list = _priceLists.FirstOrDefault(p => p.Id == id);
        if (list is not null)
        {
            list.Items = _priceItems.Where(i => i.PriceListId == id).ToList();
        }

        return Task.FromResult(list);
    }

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_priceLists.Any(p => p.Id == id));

    public Task<PriceList> AddPriceListAsync(PriceList priceList, CancellationToken cancellationToken = default)
    {
        if (priceList.Id == 0)
        {
            priceList.Id = _nextListId++;
        }

        _priceLists.Add(priceList);
        return Task.FromResult(priceList);
    }

    public Task<IReadOnlyList<PriceItem>> GetItemsByPriceListIdAsync(
        int priceListId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PriceItem>>(_priceItems.Where(i => i.PriceListId == priceListId).ToList());

    public Task<bool> ServiceCodeExistsAsync(
        int priceListId,
        string serviceCode,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_priceItems.Any(i => i.PriceListId == priceListId && i.ServiceCode == serviceCode));

    public Task<PriceItem> AddPriceItemAsync(PriceItem item, CancellationToken cancellationToken = default)
    {
        if (item.Id == 0)
        {
            item.Id = _nextItemId++;
        }

        _priceItems.Add(item);
        return Task.FromResult(item);
    }
}
