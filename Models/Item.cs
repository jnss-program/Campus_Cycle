
using System;

class Item : MarketplacePost
{
    public string ListingType { get; set; }
    public string OwnerId { get; set; }
    public string Condition { get; set; }
    public string Description { get; set; }
    public double Price { get; set; }
    public int Quantity { get; set; }
    public int ReserveLimit { get; set; }
    public string MeetupSpot { get; set; }
    public string MeetupDetails { get; set; }
    public string TradeDetails { get; set; }
    public DateTime DatePosted { get; set; }

    protected override string SearchDetails { get { return (Description ?? "") + " " + (TradeDetails ?? ""); } }
}
