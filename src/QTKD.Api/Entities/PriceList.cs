namespace QTKD.Api.Entities;

public class PriceList
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<PriceItem> Items { get; set; } = new List<PriceItem>();
}
