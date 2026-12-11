using System;

abstract class MarketplacePost
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Category { get; set; }
    public bool IsRemoved { get; set; }

    protected abstract string SearchDetails { get; }

    public bool MatchesKeyword(string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword)) return true;

        string searchableText = (Name ?? "") + " " + (Category ?? "") + " " + (SearchDetails ?? "");
        string[] words = keyword.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        foreach (string word in words)
            if (searchableText.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0) return false;
        return true;
    }
}
