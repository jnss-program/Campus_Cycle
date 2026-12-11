
using System;

static class Branding
{
    public static void ShowConnectedTreeLogo()
    {
        try { Console.Clear(); } catch { }

        ConsoleColor originalColor = Console.ForegroundColor;
        ConsoleColor originalBackground = Console.BackgroundColor;
        try
        {
            Console.WriteLine();
            const string campus = " C A M P U S ";
            const string cycle = "  C Y C L E";
            int logoWidth = campus.Length + cycle.Length;
            Console.Write(new string(' ', Math.Max(0, (GetConsoleWidth() - logoWidth) / 2)));
            Console.ForegroundColor = ConsoleColor.White;
            Console.BackgroundColor = ConsoleColor.Green;
            Console.Write(campus);
            Console.BackgroundColor = originalBackground;
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(cycle);
            Console.WriteLine();

            WriteCentered("CAMPUS SECOND-HAND MARKETPLACE", ConsoleColor.White);
            WriteCentered("Pass it on. Find your next.", ConsoleColor.DarkGray);
            Console.WriteLine();
        }
        finally
        {
            Console.ForegroundColor = originalColor;
            Console.BackgroundColor = originalBackground;
        }
    }

    static void WriteCentered(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        int padding = Math.Max(0, (GetConsoleWidth() - text.Length) / 2);
        Console.WriteLine(new string(' ', padding) + text);
    }

    static int GetConsoleWidth()
    {
        try { return Console.WindowWidth; }
        catch { return 80; }
    }
}
