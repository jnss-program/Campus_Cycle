
using System;

class Request : MarketplacePost
{
    public string RequesterId { get; set; }
    public double MaxBudget { get; set; }
    public string Notes { get; set; }
    public string Status { get; set; }
    public DateTime DatePosted { get; set; }

    protected override string SearchDetails { get { return Notes; } }
}
