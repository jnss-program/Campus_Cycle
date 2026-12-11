
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

class Program
{
    static CampusLogic logic = new CampusLogic();
    const string FormCancelled = "\0FORM_CANCELLED";

    const int TimeoutMinutes = 5;
    static DateTime lastActivity = DateTime.Now;
    static bool sessionExpired = false;

    static void Main()
    {
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
        }
        catch { }

        logic.LoadAll();

        bool running = true;
        while (running)
        {
            Branding.ShowConnectedTreeLogo();
            Console.WriteLine("1. Login");
            Console.WriteLine("0. Exit");

            string choice = Input("Choose: ");
            if (choice == "1") LoginScreen();
            else if (choice == "0") running = false;
        }
        WriteSuccess("Goodbye!");
    }

    static void ClearScreen()
    {
        try
        {
            Console.Clear();
            // Also wipe the scrollback so old screens (like the chart) don't show above the new one.
            if (!Console.IsOutputRedirected) Console.Write("\u001b[3J\u001b[H");
        }
        catch
        {
            if (!Console.IsOutputRedirected)
            {
                try { Console.Write("\u001b[2J\u001b[H"); }
                catch { Console.WriteLine(); }
            }
        }
    }

    static void WriteInColor(string text, ConsoleColor color)
    {
        ConsoleColor originalColor = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = color;
            Console.WriteLine(text);
        }
        finally
        {
            Console.ForegroundColor = originalColor;
        }
    }

    static void WriteColored(string text, ConsoleColor color)
    {
        ConsoleColor originalColor = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = color;
            Console.Write(text);
        }
        finally
        {
            Console.ForegroundColor = originalColor;
        }
    }

    static void WriteStars(int filled, int total = 5)
    {
        if (filled < 0) filled = 0;
        if (filled > total) filled = total;
        if (filled > 0) WriteColored(new string('★', filled), ConsoleColor.Yellow);
        if (filled < total) WriteColored(new string('☆', total - filled), ConsoleColor.DarkGray);
    }

    static void WriteRatingLine(string label, double average, int count)
    {
        Console.Write("  " + label.PadRight(9) + ": ");
        if (count == 0)
        {
            WriteInColor("Not rated yet", ConsoleColor.DarkGray);
            return;
        }
        int stars = (int)Math.Round(average, MidpointRounding.AwayFromZero);
        WriteStars(stars);
        Console.WriteLine("  " + average.ToString("0.0", CultureInfo.InvariantCulture) + "/5 ("
            + count + (count == 1 ? " rating)" : " ratings)"));
    }

    static void WriteProfileSection(string title)
    {
        Console.WriteLine();
        WriteInColor("  " + title, ConsoleColor.Green);
        WriteInColor("  " + new string('─', 56), ConsoleColor.DarkGray);
    }

    static void WriteHeading(string title)
    {
        WriteInColor("--- " + title + " ---", ConsoleColor.Green);
    }

    static void WriteSuccess(string message)
    {
        WriteInColor(message, ConsoleColor.Green);
    }

    static void WriteError(string message)
    {
        WriteInColor(message, ConsoleColor.Red);
    }

    static string Input(string prompt)
    {
        Console.Write(prompt);
        string text = Console.ReadLine();
        if (text == null) Environment.Exit(0);

        bool loggedIn = (logic.CurrentUser != null || logic.IsAdmin);
        if (loggedIn && (DateTime.Now - lastActivity).TotalMinutes > TimeoutMinutes)
            sessionExpired = true;

        lastActivity = DateTime.Now;
        return text.Trim();
    }

    static void Pause()
    {
        Input("\nPress Enter to continue...");
    }

    static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            string text = Input(prompt);
            int number;
            if (int.TryParse(text, out number) && number >= min && number <= max)
                return number;
            WriteError("Please enter a number from " + min + " to " + max + ".");
        }
    }

    static string FormInput(string prompt)
    {
        string text = Input(prompt);
        if (text.Equals("CANCEL", StringComparison.OrdinalIgnoreCase)) return FormCancelled;
        return text;
    }

    static bool IsFormCancelled(string text)
    {
        return text == FormCancelled;
    }

    static string ReadRequiredFormText(string prompt)
    {
        while (true)
        {
            string text = FormInput(prompt);
            if (IsFormCancelled(text)) return FormCancelled;
            if (text != "") return text;
            WriteError("This field is required. Please enter a value.");
        }
    }

    static string ReadTitle(string prompt)
    {
        while (true)
        {
            string title = FormInput(prompt);
            if (IsFormCancelled(title)) return FormCancelled;
            bool hasLetter = false;
            foreach (char character in title)
                if (char.IsLetter(character)) { hasLetter = true; break; }

            if (hasLetter) return title;
            WriteError("A title must include at least one letter. Please try again.");
        }
    }

    static double ReadFormPrice(string prompt, out bool cancelled)
    {
        while (true)
        {
            string text = FormInput(prompt);
            if (IsFormCancelled(text)) { cancelled = true; return 0; }

            double number;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
                && double.IsFinite(number) && number >= 0)
            {
                cancelled = false;
                return number;
            }

            WriteError("That is not a valid price. Enter a number such as 150 or 150.50, or 0 for free.");
        }
    }

    static int ReadFormInt(string prompt, int min, int max, out bool cancelled)
    {
        while (true)
        {
            string text = FormInput(prompt);
            if (IsFormCancelled(text)) { cancelled = true; return 0; }

            int number;
            if (int.TryParse(text, out number) && number >= min && number <= max)
            {
                cancelled = false;
                return number;
            }

            WriteError("Please enter a whole number from " + min + " to " + max + ".");
        }
    }

    static string ChooseMeetupSpotForForm(out bool cancelled)
    {
        while (true)
        {
            Console.WriteLine("\nChoose a meetup spot:");
            for (int i = 0; i < logic.MeetupSpots.Count; i++)
                Console.WriteLine((i + 1) + ". " + logic.MeetupSpots[i]);

            int othersNumber = logic.MeetupSpots.Count + 1;
            Console.WriteLine(othersNumber + ". Others (type your own place)");
            Console.WriteLine("0. Cancel posting");
            string choiceText = FormInput("Spot number: ");
            if (IsFormCancelled(choiceText)) { cancelled = true; return ""; }

            int choice;
            if (!int.TryParse(choiceText, out choice) || choice < 0 || choice > othersNumber)
            {
                WriteError("Please choose a number from 0 to " + othersNumber + ".");
                continue;
            }

            if (choice == 0) { cancelled = true; return ""; }

            if (choice == othersNumber)
            {
                string place = ReadRequiredFormText("Type the meetup place: ");
                if (IsFormCancelled(place)) { cancelled = true; return ""; }
                cancelled = false;
                return place;
            }

            cancelled = false;
            return logic.MeetupSpots[choice - 1];
        }
    }

    static void CancelForm()
    {
        Console.WriteLine("\nCancelled. Nothing was saved.");
        Pause();
    }

    static double ReadOptionalPrice(string prompt, double currentValue)
    {
        while (true)
        {
            string text = Input(prompt);
            if (text == "") return currentValue;

            double number;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
                && double.IsFinite(number) && number >= 0)
                return number;

            WriteError("That is not a valid price. Enter a number such as 150 or 150.50, or press Enter to keep the current value.");
        }
    }

    static int ReadOptionalInt(string prompt, int currentValue, int min, int max)
    {
        while (true)
        {
            string text = Input(prompt);
            if (text == "") return currentValue;

            int number;
            if (int.TryParse(text, out number) && number >= min && number <= max)
                return number;

            WriteError("Please enter a whole number from " + min + " to " + max
                + ", or press Enter to keep the current value.");
        }
    }

    static double ReadOptionalMaximumPrice(string prompt)
    {
        while (true)
        {
            string text = Input(prompt);
            if (text == "") return -1;

            double number;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
                && double.IsFinite(number) && number >= 0)
                return number;

            WriteError("That is not a valid maximum price. Enter a number of 0 or more, or press Enter to skip.");
        }
    }

    static string ReadPin(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
        {
            string line = Console.ReadLine();
            if (line == null) return "";
            return line.Trim();
        }

        string pin = "";
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace)
            {
                if (pin.Length > 0) { pin = pin.Substring(0, pin.Length - 1); Console.Write("\b \b"); }
            }
            else if (key.KeyChar != '\0')
            {
                pin += key.KeyChar;
                Console.Write("*");
            }
        }
        Console.WriteLine();
        return pin;
    }

    static string PriceText(double price)
    {
        if (price == 0) return "FREE";
        return "PHP " + price.ToString("0.00", CultureInfo.InvariantCulture);
    }

    static void ShowListing(Item item, int? displayNumber = null)
    {
        int slots = logic.SlotsLeft(item);
        bool isCompleted = logic.IsListingCompleted(item);
        string status = isCompleted ? "COMPLETED" : "FULLY RESERVED";
        if (!isCompleted && slots > 0) status = slots + " slot(s) left";

        string priceLabel = item.ListingType == "Sell" ? PriceText(item.Price)
            : item.ListingType.ToUpperInvariant();
        Student owner = logic.FindStudent(item.OwnerId);
        string ownerName = owner == null ? "Campus student" : owner.Name;
        string numberLabel = displayNumber.HasValue ? "[" + displayNumber.Value + "] " : "";
        Console.WriteLine(numberLabel + item.Name + "  -  " + priceLabel + "  |  By: " + ownerName);
        Console.WriteLine("     Category: " + item.Category + " | Condition: " + item.Condition
            + " | Quantity: " + item.Quantity);
        if (item.DatePosted != DateTime.MinValue)
            Console.WriteLine("     Recorded: " + item.DatePosted.ToString("MMM yyyy", CultureInfo.InvariantCulture));
        Console.WriteLine("     " + item.Description);
        if (item.ListingType == "Trade" && !string.IsNullOrWhiteSpace(item.TradeDetails))
            Console.WriteLine("     Wants in trade: " + item.TradeDetails);
        Console.WriteLine("     Meetup spot: " + item.MeetupSpot);
        if (!string.IsNullOrWhiteSpace(item.MeetupDetails))
            Console.WriteLine("     Additional meetup details: " + item.MeetupDetails);
        if (isCompleted)
            WriteInColor("     Reserve status: " + status, ConsoleColor.Green);
        else
            Console.WriteLine("     Reserve status: " + status);
    }

    static void ShowOwnerDetails(string ownerId)
    {
        Student owner = logic.FindStudent(ownerId);
        if (owner == null) { Console.WriteLine("     Owner: (unknown)"); return; }
        Console.WriteLine("     Owner ID   : " + owner.Id);
        Console.WriteLine("     Owner name : " + owner.Name);
        Console.WriteLine("     Owner email: " + owner.Email);
    }

    static string ChooseMeetupSpot()
    {
        Console.WriteLine("\nChoose a meetup spot:");
        for (int i = 0; i < logic.MeetupSpots.Count; i++)
            Console.WriteLine((i + 1) + ". " + logic.MeetupSpots[i]);

        int othersNumber = logic.MeetupSpots.Count + 1;
        Console.WriteLine(othersNumber + ". Others (type your own place)");

        int choice = ReadInt("Spot number: ", 1, othersNumber);
        if (choice == othersNumber)
        {
            string place = "";
            while (place == "")
                place = Input("Type the meetup place: ");
            return place;
        }
        return logic.MeetupSpots[choice - 1];
    }

    static void LoginScreen()
    {
        ClearScreen();
        WriteHeading("LOGIN");
        string id = Input("Student ID: ");
        string pin = ReadPin("PIN: ");

        if (!logic.Login(id, pin))
        {
            WriteError("Wrong ID or PIN. Only students on the student list can log in.");
            Pause();
            return;
        }

        sessionExpired = false;
        lastActivity = DateTime.Now;

        if (logic.IsAdmin)
        {
            int released = logic.AutoReleaseExpired();
            if (released > 0)
            {
                Console.WriteLine("\n" + released + " expired reservation(s) (over 3 days) were automatically released.");
                Pause();
            }
            AdminMenu();
        }
        else
        {
            Console.WriteLine("\nWelcome, " + logic.CurrentUser.Name + "!");

            if (logic.CurrentUser.MustChangePin)
            {
                Console.WriteLine("You are using a temporary PIN. Please choose a new PIN now.");
                ChangePinScreen(true);
            }

            int released = logic.AutoReleaseExpired();
            if (released > 0)
                Console.WriteLine(released + " old reservation(s) (over 3 days) were released.");

            ShowLoginNotificationPreview();
            Pause();
            StudentMenu();
        }

        logic.Logout();
    }

    static void ChangePinScreen(bool forced)
    {
        bool done = false;
        while (!done)
        {
            Console.WriteLine("\n(PIN must be 4 to 6 digits)");
            string newPin = ReadPin("New PIN: ");
            string confirm = ReadPin("Confirm new PIN: ");

            string error = logic.ChangePin(newPin, confirm);
            if (error == "")
            {
                WriteSuccess("Your PIN was changed.");
                done = true;
            }
            else
            {
                WriteError("Could not change PIN: " + error);
                if (!forced)
                {
                    string again = Input("Try again? (y/n): ");
                    if (again.ToLower() != "y") done = true;
                }
            }
        }
    }

    static void ForceLogout()
    {
        ClearScreen();
        Console.WriteLine("You were logged out because of inactivity.");
        logic.Logout();
        sessionExpired = false;
        Pause();
    }

    static void StudentMenu()
    {
        bool stay = true;
        while (stay)
        {
            ClearScreen();
            WriteHeading("MAIN MENU (" + logic.CurrentUser.Name + ")");
            int activeOnMine = logic.ActiveReservationsOnMyItemsCount();
            int unreadCount = logic.UnreadNotificationCount();

            Console.WriteLine("1. Create a post");
            Console.WriteLine("2. Search / Browse marketplace");
            Console.WriteLine("3. My reserved items");
            Console.Write("4. My posted items");
            if (activeOnMine > 0) WriteColored("  [" + activeOnMine + " reserved]", ConsoleColor.Cyan);
            Console.WriteLine();
            Console.WriteLine("5. My item requests");
            Console.WriteLine("6. My activity & charts");
            Console.WriteLine("7. Account settings");
            Console.WriteLine("8. My transactions");
            Console.Write("9. Notifications");
            if (unreadCount > 0) WriteColored("  [" + unreadCount + " new]", ConsoleColor.Yellow);
            Console.WriteLine();
            Console.WriteLine("0. Logout");

            string choice = Input("Choose: ");
            if (sessionExpired) { ForceLogout(); return; }

            if (choice == "1") PostChoiceScreen();
            else if (choice == "2") BrowseScreen();
            else if (choice == "3") MyReservationsScreen();
            else if (choice == "4") MyListingsScreen();
            else if (choice == "5") MyRequestsScreen();
            else if (choice == "6") StatisticsScreen();
            else if (choice == "7") AccountSettingsScreen();
            else if (choice == "8") MyTransactionsScreen();
            else if (choice == "9") NotificationsScreen();
            else if (choice == "0") stay = false;

            if (sessionExpired) { ForceLogout(); return; }
        }
        ClearScreen();
        Console.WriteLine("You have been logged out.");
        Pause();
    }

    static void ShowLoginNotificationPreview()
    {
        List<Notification> unread = new List<Notification>();
        foreach (Notification n in logic.MyNotifications())
            if (!n.IsRead) unread.Add(n);
        if (unread.Count == 0) return;

        const int boxWidth = 64;
        string border = new string('─', boxWidth);
        Console.WriteLine();
        WriteInColor("╭" + border + "╮", ConsoleColor.Yellow);
        WriteNotificationBoxRow("NEW NOTIFICATIONS (" + unread.Count + ")", boxWidth, ConsoleColor.Yellow);
        WriteInColor("├" + border + "┤", ConsoleColor.Yellow);

        int shown = Math.Min(3, unread.Count);
        for (int i = 0; i < shown; i++)
            WriteNotificationBoxRow("• " + unread[i].Message, boxWidth, ConsoleColor.White);
        if (unread.Count > shown)
            WriteNotificationBoxRow("...and " + (unread.Count - shown) + " more (see 9. Notifications)", boxWidth, ConsoleColor.DarkGray);

        WriteInColor("╰" + border + "╯", ConsoleColor.Yellow);
    }

    static void WriteNotificationBoxRow(string content, int innerWidth, ConsoleColor textColor)
    {
        string text = "  " + (content ?? "");
        if (text.Length > innerWidth) text = text.Substring(0, innerWidth - 1) + "…";
        WriteColored("│", ConsoleColor.Yellow);
        WriteColored(text.PadRight(innerWidth), textColor);
        WriteInColor("│", ConsoleColor.Yellow);
    }

    static void NotificationsScreen()
    {
        while (true)
        {
            ClearScreen();
            List<Notification> all = logic.MyNotifications();
            List<Notification> unread = new List<Notification>();
            List<Notification> read = new List<Notification>();
            foreach (Notification n in all)
            {
                if (!n.IsRead) unread.Add(n);
                else read.Add(n);
            }

            const int boxWidth = 64;
            string border = new string('─', boxWidth);
            WriteInColor("╭" + border + "╮", ConsoleColor.Green);
            WriteProfileBoxRow("NOTIFICATIONS", boxWidth, ConsoleColor.Green);
            WriteInColor("╰" + border + "╯", ConsoleColor.Green);
            Console.WriteLine();

            if (all.Count == 0)
            {
                WriteInColor("  You have no notifications yet.", ConsoleColor.DarkGray);
                Pause();
                return;
            }

            if (unread.Count > 0)
            {
                WriteInColor("  NEW (" + unread.Count + ")", ConsoleColor.Yellow);
                WriteInColor("  " + new string('─', 62), ConsoleColor.DarkGray);
                foreach (Notification n in unread)
                {
                    Console.Write("  ");
                    WriteColored("● ", ConsoleColor.Yellow);
                    WriteColored(n.Message, ConsoleColor.White);
                    Console.WriteLine();
                    WriteInColor("    " + n.DateCreated.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), ConsoleColor.DarkGray);
                }
                Console.WriteLine();
            }

            if (read.Count > 0)
            {
                WriteInColor("  EARLIER (" + read.Count + ")", ConsoleColor.DarkGray);
                WriteInColor("  " + new string('─', 62), ConsoleColor.DarkGray);
                foreach (Notification n in read)
                {
                    Console.Write("  ");
                    WriteColored("○ ", ConsoleColor.DarkGray);
                    WriteColored(n.Message, ConsoleColor.Gray);
                    Console.WriteLine();
                    WriteInColor("    " + n.DateCreated.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), ConsoleColor.DarkGray);
                }
                Console.WriteLine();
            }

            logic.MarkAllNotificationsRead();

            string action = Input("[C] Clear all notifications   [0] Back: ").Trim();
            if (sessionExpired || action == "0" || action == "") return;
            if (action.Equals("C", StringComparison.OrdinalIgnoreCase))
            {
                string sure = Input("Clear all your notifications? (y/n): ");
                if (sure.ToLower() == "y")
                {
                    logic.ClearMyNotifications();
                    WriteSuccess("Notifications cleared.");
                    Pause();
                    return;
                }
            }
        }
    }

    static void AccountSettingsScreen()
    {
        bool stay = true;
        while (stay)
        {
            ClearScreen();
            WriteHeading("ACCOUNT SETTINGS");
            Console.WriteLine("1. Change my name");
            Console.WriteLine("2. Change my PIN");
            Console.WriteLine("0. Back");
            string choice = Input("Choose: ");
            if (sessionExpired) return;

            if (choice == "1") ChangeMyNameScreen();
            else if (choice == "2")
            {
                ClearScreen();
                ChangePinScreen(false);
                Pause();
            }
            else if (choice == "0") stay = false;
        }
    }

    static void ChangeMyNameScreen()
    {
        ClearScreen();
        WriteHeading("CHANGE MY NAME");
        Console.WriteLine("Current name: " + logic.CurrentUser.Name);
        string name = Input("New name (0 = cancel): ").Trim();
        if (sessionExpired) return;
        if (name == "0") return;

        string error = logic.ChangeCurrentUserName(name);
        if (error == "") WriteSuccess("Your name and listing owner name were updated.");
        else WriteError("Could not update your name: " + error);
        Pause();
    }

    static void PostChoiceScreen()
    {
        ClearScreen();
        WriteHeading("WHAT WOULD YOU LIKE TO POST?");
        Console.WriteLine("1. Sell an item");
        Console.WriteLine("2. Request an item");
        Console.WriteLine("3. Trade an item");
        Console.WriteLine("4. Donate an item");
        Console.WriteLine("0. Back");
        string choice = Input("Choose: ");
        if (choice == "1") PostItemScreen("Sell");
        else if (choice == "2") PostRequestScreen();
        else if (choice == "3") PostItemScreen("Trade");
        else if (choice == "4") PostItemScreen("Donate");
    }

    static void PostItemScreen(string listingType)
    {
        ClearScreen();
        WriteHeading("POST " + listingType.ToUpperInvariant());
        Console.WriteLine("Type CANCEL at any prompt to cancel posting.\n");
        string name = ReadTitle("Item name: ");
        if (IsFormCancelled(name)) { CancelForm(); return; }

        string category = ReadRequiredFormText("Category (Textbook, Calculator, Supplies, Electronics, Uniform...): ");
        if (IsFormCancelled(category)) { CancelForm(); return; }

        string condition = FormInput("Condition (New, Good, Fair, Worn): ");
        if (IsFormCancelled(condition)) { CancelForm(); return; }

        string description = FormInput("Short description: ");
        if (IsFormCancelled(description)) { CancelForm(); return; }

        bool cancelled;
        double price = 0;
        if (listingType == "Sell")
        {
            string pricePrompt = "Selling price in PHP (must be above 0): ";
            price = ReadFormPrice(pricePrompt, out cancelled);
            if (cancelled) { CancelForm(); return; }
            while (price <= 0)
            {
                WriteError("Price must be greater than PHP 0.");
                price = ReadFormPrice(pricePrompt, out cancelled);
                if (cancelled) { CancelForm(); return; }
            }
        }

        string tradeDetails = "";
        if (listingType == "Trade")
        {
            tradeDetails = ReadRequiredFormText("What do you want in exchange? ");
            if (IsFormCancelled(tradeDetails)) { CancelForm(); return; }
        }

        int quantity = ReadFormInt("Quantity (1-100): ", 1, 100, out cancelled);
        if (cancelled) { CancelForm(); return; }

        int limit = ReadFormInt("Reserve limit (1 up to the quantity): ", 1, quantity, out cancelled);
        if (cancelled) { CancelForm(); return; }

        if (logic.IsProhibited(name, category))
        {
            WriteError("\nCould not post: This item is not allowed to be sold (it is on the prohibited list).");
            Pause();
            return;
        }

        string spot = ChooseMeetupSpotForForm(out cancelled);
        if (cancelled) { CancelForm(); return; }

        string meetupDetails = FormInput("Additional meetup details (optional; e.g., Room 204, 2nd floor): ");
        if (IsFormCancelled(meetupDetails)) { CancelForm(); return; }

        string error = logic.PostItem(name, category, condition, description, price, quantity, limit, spot, meetupDetails, listingType, tradeDetails);
        if (error == "") WriteSuccess("\nYour item was posted!");
        else WriteError("\nCould not post: " + error);
        Pause();
    }

    static void WriteBrowseHeader(string listingType)
    {
        const int boxWidth = 66;
        string border = new string('─', boxWidth);
        WriteInColor("╭" + border + "╮", ConsoleColor.Green);
        WriteProfileBoxRow("SEARCH / BROWSE MARKETPLACE", boxWidth, ConsoleColor.Green);
        WriteInColor("├" + border + "┤", ConsoleColor.Green);

        WriteColored("│", ConsoleColor.Green);
        Console.Write("  ");
        int used = 2;
        used += WriteBrowseTab("[A] All", listingType == "", ConsoleColor.Green);
        Console.Write("   "); used += 3;
        used += WriteBrowseTab("[S] Sale", listingType == "Sell", ConsoleColor.DarkYellow);
        Console.Write("   "); used += 3;
        used += WriteBrowseTab("[D] Donate", listingType == "Donate", ConsoleColor.Cyan);
        Console.Write("   "); used += 3;
        used += WriteBrowseTab("[T] Trade", listingType == "Trade", ConsoleColor.Yellow);
        Console.Write("   "); used += 3;
        used += WriteBrowseTab("[R] Requests", listingType == "Request", ConsoleColor.Blue);
        if (used < boxWidth) Console.Write(new string(' ', boxWidth - used));
        WriteInColor("│", ConsoleColor.Green);

        WriteColored("│", ConsoleColor.Green);
        string tools = "  [K] Keyword   [F] More filters   [0] Back";
        WriteColored(tools.PadRight(boxWidth), ConsoleColor.Gray);
        WriteInColor("│", ConsoleColor.Green);
        WriteInColor("╰" + border + "╯", ConsoleColor.Green);
    }

    static int WriteBrowseTab(string text, bool active, ConsoleColor activeColor)
    {
        WriteColored(text, active ? activeColor : ConsoleColor.DarkGray);
        return text.Length;
    }

    static void ShowBrowseListingCard(Item item, int displayNumber)
    {
        int slots = logic.SlotsLeft(item);
        string badge = item.ListingType == "Sell" ? "SELL"
            : item.ListingType == "Donate" ? "DONATE"
            : "TRADE";
        ConsoleColor badgeColor = item.ListingType == "Sell" ? ConsoleColor.DarkYellow
            : item.ListingType == "Donate" ? ConsoleColor.Cyan
            : ConsoleColor.Yellow;
        string priceLabel = item.ListingType == "Sell" ? PriceText(item.Price) : "FREE";
        Student owner = logic.FindStudent(item.OwnerId);
        string ownerName = owner == null ? "Campus student" : owner.Name;

        WriteColored("  [" + displayNumber + "] ", ConsoleColor.White);
        WriteColored("[" + badge + "] ", badgeColor);
        WriteColored(item.Name, ConsoleColor.White);
        if (item.ListingType == "Sell") WriteColored("  •  " + priceLabel, ConsoleColor.DarkYellow);
        WriteColored("  •  By " + ownerName, ConsoleColor.DarkGray);
        Console.WriteLine();

        Console.Write("      ");
        WriteColored(item.Category + " • " + item.Condition + " • Qty " + item.Quantity + " • " + item.MeetupSpot, ConsoleColor.Gray);
        if (!string.IsNullOrWhiteSpace(item.MeetupDetails))
            WriteColored(" (" + item.MeetupDetails + ")", ConsoleColor.DarkGray);
        Console.WriteLine();

        if (!string.IsNullOrWhiteSpace(item.Description))
            WriteInColor("      " + item.Description, ConsoleColor.DarkGray);
        if (item.ListingType == "Trade" && !string.IsNullOrWhiteSpace(item.TradeDetails))
            WriteInColor("      Wants in trade: " + item.TradeDetails, ConsoleColor.Yellow);

        Console.Write("      Status: ");
        if (slots > 0) WriteInColor(slots + " slot(s) left", ConsoleColor.Green);
        else WriteInColor("FULLY RESERVED", ConsoleColor.Red);
        WriteInColor("  " + new string('─', 64), ConsoleColor.DarkGray);
    }

    static void ShowBrowseRequestCard(Request r, int displayNumber)
    {
        string budget = r.MaxBudget > 0
            ? "Max PHP " + r.MaxBudget.ToString("0.00", CultureInfo.InvariantCulture)
            : "No budget limit";
        Student who = logic.FindStudent(r.RequesterId);
        string requesterName = who == null ? "Campus student" : who.Name;

        WriteColored("  [" + displayNumber + "] ", ConsoleColor.White);
        WriteColored("[REQUEST] ", ConsoleColor.Blue);
        WriteColored(r.Name, ConsoleColor.White);
        WriteColored("  •  " + budget, ConsoleColor.Yellow);
        WriteColored("  •  By " + requesterName, ConsoleColor.DarkGray);
        Console.WriteLine();

        Console.Write("      ");
        WriteColored(r.Category + " • " + r.Status.ToUpperInvariant(), ConsoleColor.Gray);
        if (r.DatePosted != DateTime.MinValue)
            WriteColored(" • Posted " + r.DatePosted.ToString("MMM yyyy", CultureInfo.InvariantCulture), ConsoleColor.DarkGray);
        Console.WriteLine();

        if (!string.IsNullOrWhiteSpace(r.Notes))
            WriteInColor("      " + r.Notes, ConsoleColor.DarkGray);
        WriteInColor("  " + new string('─', 64), ConsoleColor.DarkGray);
    }

    static void BrowseScreen()
    {
        string listingType = "";
        string keyword = "";
        string category = "";
        string condition = "";
        double maxPrice = -1;
        while (true)
        {
            ClearScreen();
            bool includeItems = listingType != "Request";
            bool includeRequests = listingType == "" || listingType == "Request";
            List<Item> results = includeItems
                ? logic.Search(keyword, category, condition, maxPrice, false, listingType)
                : new List<Item>();
            List<Request> requestResults = includeRequests
                ? logic.SearchRequests(keyword, category)
                : new List<Request>();

            WriteBrowseHeader(listingType);

            string heading = listingType == "Sell" ? "FOR SALE"
                : listingType == "Donate" ? "DONATIONS"
                : listingType == "Trade" ? "FOR TRADE"
                : listingType == "Request" ? "POSTED REQUESTS"
                : "ALL MARKETPLACE";
            string countText = listingType == "Request"
                ? requestResults.Count + " request(s)"
                : listingType == ""
                    ? results.Count + " listing(s), " + requestResults.Count + " request(s)"
                    : results.Count + " listing(s)";
            Console.Write("  Showing: ");
            WriteColored(heading, ConsoleColor.White);
            WriteInColor("  (" + countText + ")", ConsoleColor.DarkGray);

            List<string> activeFilters = new List<string>();
            if (keyword != "") activeFilters.Add("Keyword: \"" + keyword + "\"");
            if (category != "") activeFilters.Add("Category: " + category);
            if (condition != "" && includeItems) activeFilters.Add("Condition: " + condition);
            if (maxPrice >= 0 && includeItems) activeFilters.Add("Max: " + PriceText(maxPrice));
            if (activeFilters.Count > 0)
                WriteInColor("  Active filters: " + string.Join("  •  ", activeFilters), ConsoleColor.Cyan);
            Console.WriteLine();

            int displayNumber = 1;
            if (includeItems && results.Count > 0)
            {
                bool showingFullyReserved = false;
                foreach (Item item in results)
                {
                    if (!showingFullyReserved && logic.SlotsLeft(item) <= 0)
                    {
                        Console.WriteLine();
                        WriteInColor("  FULLY RESERVED", ConsoleColor.Red);
                        WriteInColor("  " + new string('─', 64), ConsoleColor.DarkGray);
                        showingFullyReserved = true;
                    }
                    ShowBrowseListingCard(item, displayNumber++);
                }
            }

            int requestStartNumber = displayNumber;
            if (includeRequests && requestResults.Count > 0)
            {
                if (includeItems && results.Count > 0) Console.WriteLine();
                WriteInColor("  POSTED REQUESTS (" + requestResults.Count + ")", ConsoleColor.Blue);
                WriteInColor("  " + new string('─', 64), ConsoleColor.DarkGray);
                foreach (Request req in requestResults)
                    ShowBrowseRequestCard(req, displayNumber++);
            }

            int totalShown = results.Count + requestResults.Count;
            if (totalShown == 0)
                WriteInColor("  No active items or requests match this view.\n", ConsoleColor.DarkGray);

            string selection = Input("Enter number or filter (A/S/D/T/R/K/F, 0 = back): ").Trim();
            if (sessionExpired || selection == "0") return;

            if (selection.Equals("A", StringComparison.OrdinalIgnoreCase))
            {
                listingType = "";
                keyword = "";
                category = "";
                condition = "";
                maxPrice = -1;
                continue;
            }
            if (selection.Equals("S", StringComparison.OrdinalIgnoreCase))
            {
                listingType = "Sell";
                continue;
            }
            if (selection.Equals("D", StringComparison.OrdinalIgnoreCase))
            {
                listingType = "Donate";
                continue;
            }
            if (selection.Equals("T", StringComparison.OrdinalIgnoreCase))
            {
                listingType = "Trade";
                continue;
            }
            if (selection.Equals("R", StringComparison.OrdinalIgnoreCase))
            {
                listingType = "Request";
                continue;
            }
            if (selection.Equals("K", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Searches item names, categories, descriptions, trade details, and request notes.");
                keyword = Input("Keyword (Enter clears it): ").Trim();
                continue;
            }
            if (selection.Equals("F", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Press Enter to clear a filter; your keyword stays active.");
                category = Input("Category: ").Trim();
                condition = Input("Condition: ").Trim();
                maxPrice = ReadOptionalMaximumPrice("Maximum price for sale items (Enter = no limit): ");
                continue;
            }

            int pickedNumber;
            if (!int.TryParse(selection, out pickedNumber) || pickedNumber < 1 || pickedNumber > totalShown)
            {
                WriteError("Enter a number from 1 to " + totalShown + " or one of the filter letters above.");
                Pause();
                continue;
            }

            if (pickedNumber >= requestStartNumber)
            {
                Request selectedReq = requestResults[pickedNumber - requestStartNumber];
                bool reqMenu = true;
                while (reqMenu)
                {
                    ClearScreen();
                    WriteHeading("REQUEST DETAILS");
                    ShowRequest(selectedReq);
                    Student requester = logic.FindStudent(selectedReq.RequesterId);
                    if (requester != null)
                    {
                        Console.WriteLine("     Requested by: " + requester.Name + " (" + requester.Course + ")");
                        Console.WriteLine("     School email: " + requester.Email);
                    }
                    bool isOwnRequest = selectedReq.RequesterId == logic.CurrentUser.Id;
                    if (isOwnRequest)
                    {
                        WriteInColor("\n(This is your own request.)", ConsoleColor.DarkGray);
                        Console.WriteLine("\n1. View your profile");
                        Console.WriteLine("0. Back to results");
                    }
                    else
                    {
                        WriteInColor("\nHave this item? Send an offer message or contact them on Microsoft Teams.", ConsoleColor.Cyan);
                        Console.WriteLine("\n1. Offer item / Send message to requester");
                        Console.WriteLine("2. View requester profile");
                        Console.WriteLine("0. Back to results");
                    }
                    string action = Input("Choose: ");
                    if (sessionExpired) return;

                    if (!isOwnRequest && action == "1")
                    {
                        string msg = Input("\nYour message (price, condition, meetup spot; 0 = cancel): ").Trim();
                        if (sessionExpired) return;
                        if (msg == "0" || msg == "")
                        {
                            Console.WriteLine("Cancelled.");
                            Pause();
                            continue;
                        }
                        string error = logic.SendRequestOffer(selectedReq.Id, msg);
                        if (error == "")
                            WriteSuccess("\nOffer sent! " + (requester == null ? "The requester" : requester.Name)
                                + " has been notified with your message and school email.");
                        else
                            WriteError("\nCould not send offer: " + error);
                        Pause();
                    }
                    else if ((isOwnRequest && action == "1") || (!isOwnRequest && action == "2"))
                    {
                        if (requester == null) WriteError("Requester profile is unavailable.");
                        else ShowProfile(requester);
                        Pause();
                    }
                    else if (action == "0") reqMenu = false;
                    else
                    {
                        WriteError(isOwnRequest ? "Choose 1 or 0." : "Choose 1, 2, or 0.");
                        Pause();
                    }
                }
                continue;
            }

            Item selected = results[pickedNumber - 1];
            bool itemMenu = true;
            while (itemMenu)
            {
                ClearScreen();
                WriteHeading("ITEM DETAILS");
                ShowListing(selected);
                Console.WriteLine("\n1. Reserve this item");
                Console.WriteLine("2. View seller profile");
                Console.WriteLine("0. Back to results");
                string action = Input("Choose: ");
                if (sessionExpired) return;

                if (action == "1")
                {
                    string error = logic.Reserve(selected.Id);
                    if (error != "")
                    {
                        WriteError("\nCould not reserve: " + error);
                    }
                    else
                    {
                        WriteSuccess("\nReserved! Here are the owner's meetup details:");
                        ShowOwnerDetails(selected.OwnerId);
                        Console.WriteLine("     Suggested meetup spot: " + selected.MeetupSpot);
                        if (!string.IsNullOrWhiteSpace(selected.MeetupDetails))
                            Console.WriteLine("     Additional meetup details: " + selected.MeetupDetails);
                        Console.WriteLine("\nReminder: message the owner on Microsoft Teams to confirm the meetup.");
                    }
                    Pause();
                    itemMenu = false;
                }
                else if (action == "2")
                {
                    Student seller = logic.FindStudent(selected.OwnerId);
                    if (seller == null) WriteError("Seller profile is unavailable.");
                    else ShowProfile(seller);
                    Pause();
                }
                else if (action == "0") itemMenu = false;
                else
                {
                    WriteError("Choose 1, 2, or 0.");
                    Pause();
                }
            }
        }
    }

    static Reservation PickReservation(List<Reservation> reservations)
    {
        if (reservations.Count == 0)
        {
            WriteError("There are no reservations to choose.");
            Pause();
            return null;
        }

        int number = ReadInt("Enter a reservation number (0 = back): ", 0, reservations.Count);
        if (sessionExpired || number == 0) return null;
        return reservations[number - 1];
    }

    static void MyReservationsScreen()
    {
        bool stay = true;
        while (stay)
        {
            ClearScreen();
            WriteHeading("MY RESERVED ITEMS\n");
            List<Reservation> mine = logic.MyReservations();
            if (mine.Count == 0) Console.WriteLine("You have no reservations.");

            for (int index = 0; index < mine.Count; index++)
            {
                Reservation r = mine[index];
                Item item = logic.FindItem(r.ItemId);
                string itemName = "(removed item)";
                if (item != null) itemName = item.Name;
                string statusText = r.Status;
                if (r.Status == "Completed")
                {
                    string word = item == null ? "Completed" : item.ListingType == "Donate" ? "Donation completed"
                        : item.ListingType == "Trade" ? "Trade completed" : "Purchase completed";
                    statusText = word + (r.DateCompleted == DateTime.MinValue ? "" :
                        " on " + r.DateCompleted.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                }
                Console.WriteLine((index + 1) + ". " + itemName + " - " + statusText);

                if (r.Status == "Active" && item != null && !item.IsRemoved)
                {
                    ShowOwnerDetails(item.OwnerId);
                    Console.WriteLine("     Suggested meetup spot: " + item.MeetupSpot);
                    if (!string.IsNullOrWhiteSpace(item.MeetupDetails))
                        Console.WriteLine("     Additional meetup details: " + item.MeetupDetails);
                }
                Console.WriteLine();
            }

            if (mine.Count == 0)
            {
                Pause();
                return;
            }

            string action = Input("Reservation number to cancel, V to view a seller profile, or 0 to go back: ").Trim();
            if (sessionExpired) return;
            if (action == "0") { stay = false; continue; }

            if (action.Equals("V", StringComparison.OrdinalIgnoreCase))
            {
                int profileNumber = ReadInt("Reservation number for seller profile (0 = back): ", 0, mine.Count);
                if (sessionExpired || profileNumber == 0) continue;
                Item profileItem = logic.FindItem(mine[profileNumber - 1].ItemId);
                Student seller = profileItem == null ? null : logic.FindStudent(profileItem.OwnerId);
                if (seller == null) WriteError("Seller profile is unavailable.");
                else ShowProfile(seller);
                Pause();
                continue;
            }

            int number;
            if (!int.TryParse(action, out number) || number < 1 || number > mine.Count)
            {
                WriteError("Enter a reservation number, V, or 0.");
                Pause();
                continue;
            }

            Reservation selected = mine[number - 1];
            if (selected.Status != "Active")
            {
                WriteError("Only active reservations can be cancelled.");
                Pause();
                continue;
            }

            string error = logic.CancelReservation(selected.Id);
            if (error == "") WriteSuccess("Reservation cancelled.");
            else WriteError("Could not cancel: " + error);
            Pause();
        }
    }

    static void MyListingsScreen()
    {
        bool stay = true;
        while (stay)
        {
            ClearScreen();
            WriteHeading("MY POSTED ITEMS\n");
            List<Item> mine = logic.MyItemsOrdered();
            if (mine.Count == 0) Console.WriteLine("You have no listings.");
            int doneListings = 0;
            foreach (Item counted in mine) if (logic.IsListingCompleted(counted)) doneListings++;
            Console.WriteLine("Total: " + mine.Count + " | Not complete: " + (mine.Count - doneListings)
                + " | Completed: " + doneListings + "\n");

            for (int index = 0; index < mine.Count; index++)
            {
                Item item = mine[index];
                int completedCount = logic.CompletedCount(item);
                if (logic.IsListingCompleted(item))
                {
                    string doneDetails = completedCount > 0 ? ", " + completedCount + " unit(s) done" : "";
                    WriteInColor("[" + (index + 1) + "] " + item.Name + " (" + item.ListingType + ") - COMPLETED" + doneDetails,
                        ConsoleColor.Green);
                    continue;
                }
                ShowListing(item, index + 1);
                bool listingDone = logic.IsListingCompleted(item);
                WriteInColor("     Listing status: " + logic.ListingStatus(item),
                    listingDone ? ConsoleColor.Green : ConsoleColor.Yellow);
                Console.WriteLine("     Completed reservations: " + completedCount
                    + " | Quantity remaining: " + item.Quantity);
                Console.WriteLine("     Active reservations: " + logic.ActiveCount(item) + " / limit " + item.ReserveLimit);
                Console.WriteLine();
            }

            int itemNumber = ReadInt("Enter an item number to manage (0 = go back): ", 0, mine.Count);
            if (sessionExpired) return;
            if (itemNumber == 0) { stay = false; continue; }

            Item chosen = mine[itemNumber - 1];
            if (chosen == null)
            {
                WriteError("That is not one of your listings.");
                Pause();
            }
            else
            {
                ManageListing(chosen);
                if (sessionExpired) return;
            }
        }
    }

    static void ManageListing(Item item)
    {
        bool stay = true;
        while (stay && !item.IsRemoved)
        {
            ClearScreen();
            WriteHeading("MANAGE LISTING");
            ShowListing(item);

            WriteInColor("Listing status: " + logic.ListingStatus(item),
                logic.IsListingCompleted(item) ? ConsoleColor.Green : ConsoleColor.Yellow);

            Console.WriteLine("\nReservations on this listing:");
            List<Reservation> active = logic.ReservationsOnMyItem(item);
            List<Reservation> all = new List<Reservation>(active);
            all.AddRange(logic.CompletedReservationsOnMyItem(item));
            if (all.Count == 0) Console.WriteLine("  (none yet)");
            for (int index = 0; index < all.Count; index++)
            {
                Reservation r = all[index];
                Student s = logic.FindStudent(r.ReserverId);
                string who = s == null ? "Campus student" : s.Name;
                if (r.Status == "Completed")
                {
                    string state = "COMPLETED"
                        + (r.DateCompleted == DateTime.MinValue ? "" : " on " + r.DateCompleted.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                    WriteInColor("  " + (index + 1) + ". " + who + " - " + state, ConsoleColor.Green);
                }
                else
                {
                    Console.WriteLine("  " + (index + 1) + ". " + who + " - Active (waiting to be completed)");
                }
            }

            string doneWord = "Sold";
            if (item.ListingType == "Donate") doneWord = "Donation completed";
            else if (item.ListingType == "Trade") doneWord = "Trade completed";

            bool listingCompleted = logic.IsListingCompleted(item);
            string markLabel = listingCompleted ? "Mark as " + doneWord + " (already COMPLETED)"
                : active.Count > 0 ? "Mark as " + doneWord + " (complete reservation)"
                : "Mark listing as " + doneWord + " (COMPLETED)";
            Console.WriteLine("\n1. " + markLabel);
            Console.WriteLine("2. View a reserver's profile");
            Console.WriteLine("3. Cancel a reservation");
            Console.WriteLine("4. Edit this listing");
            Console.WriteLine("5. Delete this listing");
            Console.WriteLine("0. Back");

            string choice = Input("Choose: ");
            if (sessionExpired) return;

            if (choice == "1")
            {
                if (listingCompleted)
                {
                    WriteSuccess("This listing is already marked as COMPLETED.");
                    Pause();
                    continue;
                }

                if (active.Count == 0)
                {
                    string sure = Input("No active reservations on this listing. Mark \"" + item.Name
                        + "\" as " + doneWord + " (COMPLETED) and remove from search? (y/n): ");
                    if (sessionExpired) return;
                    if (sure.ToLower() == "y")
                    {
                        string error = logic.MarkItemCompleted(item);
                        if (error == "") WriteSuccess("Listing marked COMPLETED (" + doneWord + ") and removed from search.");
                        else WriteError("Could not complete: " + error);
                        Pause();
                    }
                    continue;
                }

                Reservation picked;
                if (active.Count == 1)
                {
                    picked = active[0];
                }
                else
                {
                    Console.WriteLine("\nActive reservations:");
                    for (int index = 0; index < active.Count; index++)
                    {
                        Student s = logic.FindStudent(active[index].ReserverId);
                        Console.WriteLine("  " + (index + 1) + ". " + (s == null ? "Campus student" : s.Name));
                    }
                    picked = PickReservation(active);
                    if (picked == null) continue;
                }

                string completeError = logic.CompleteReservation(picked.Id);
                if (completeError == "")
                {
                    WriteSuccess("Reservation marked COMPLETED (" + doneWord + ").");
                    if (logic.IsListingCompleted(item))
                        WriteSuccess("All units are done - this listing is now COMPLETED and removed from search.");
                    Console.WriteLine("You can rate the other student under My Transactions.");
                }
                else WriteError("Could not complete: " + completeError);
                Pause();
            }
            else if (choice == "2")
            {
                if (all.Count == 0)
                {
                    WriteError("No one has reserved this listing yet.");
                    Pause();
                    continue;
                }

                Reservation picked = all.Count == 1 ? all[0] : PickReservation(all);
                if (picked == null) continue;

                Student buyer = logic.FindStudent(picked.ReserverId);
                if (buyer == null) WriteError("Student profile is unavailable.");
                else ShowProfile(buyer);
                Pause();
            }
            else if (choice == "3")
            {
                if (active.Count == 0)
                {
                    WriteError("There are no active reservations to cancel.");
                    Pause();
                    continue;
                }

                Reservation picked;
                if (active.Count == 1)
                {
                    Student s = logic.FindStudent(active[0].ReserverId);
                    string sure = Input("Cancel reservation for " + (s == null ? "Campus student" : s.Name) + "? (y/n): ");
                    if (sessionExpired) return;
                    if (sure.ToLower() != "y") continue;
                    picked = active[0];
                }
                else
                {
                    Console.WriteLine("\nActive reservations:");
                    for (int index = 0; index < active.Count; index++)
                    {
                        Student s = logic.FindStudent(active[index].ReserverId);
                        Console.WriteLine("  " + (index + 1) + ". " + (s == null ? "Campus student" : s.Name));
                    }
                    picked = PickReservation(active);
                    if (picked == null) continue;
                }

                string error = logic.CancelReservation(picked.Id);
                if (error == "") WriteSuccess("Reservation cancelled.");
                else WriteError("Could not cancel: " + error);
                Pause();
            }
            else if (choice == "4")
            {
                EditListingScreen(item);
            }
            else if (choice == "5")
            {
                string sure = Input("Delete this listing? (y/n): ");
                if (sure.ToLower() == "y")
                {
                    logic.DeleteMyItem(item);
                    WriteSuccess("Listing deleted.");
                    Pause();
                }
            }
            else if (choice == "0")
            {
                stay = false;
            }
        }
    }

    static void EditListingScreen(Item item)
    {
        while (true)
        {
            Console.WriteLine("\n(Press Enter to keep the current value)");

            string description = Input("Description [" + item.Description + "]: ");
            if (description == "") description = item.Description;

            double price = item.ListingType == "Sell" ? ReadOptionalPrice("Price [" + item.Price + "]: ", item.Price) : 0;
            int quantity = ReadOptionalInt("Quantity [" + item.Quantity + "]: ", item.Quantity, 1, 100);
            int limit = ReadOptionalInt("Reserve limit [" + item.ReserveLimit + "]: ", item.ReserveLimit, 1, 100);

            string spot = item.MeetupSpot;
            string changeSpot = Input("Change the meetup spot? Now: " + item.MeetupSpot + " (y/n): ");
            if (changeSpot.ToLower() == "y") spot = ChooseMeetupSpot();

            string meetupDetails = item.MeetupDetails ?? "";
            string detailsInput = Input("Additional meetup details [" + meetupDetails + "] (Enter keeps; type NONE to clear): ");
            if (detailsInput.Equals("NONE", StringComparison.OrdinalIgnoreCase)) meetupDetails = "";
            else if (detailsInput != "") meetupDetails = detailsInput;

            string tradeDetails = item.TradeDetails ?? "";
            if (item.ListingType == "Trade")
            {
                string tradeInput = Input("Wanted trade [" + tradeDetails + "] (Enter keeps): ");
                if (tradeInput != "") tradeDetails = tradeInput;
            }

            string error = logic.EditItem(item, description, price, quantity, limit, spot, meetupDetails, tradeDetails);
            if (error == "")
            {
                WriteSuccess("Listing updated.");
                break;
            }

            WriteError("Could not update: " + error + " Please correct the values and try again.");
        }
        Pause();
    }

    static void PostRequestScreen()
    {
        ClearScreen();
        WriteHeading("POST A REQUEST");
        Console.WriteLine("Type CANCEL at any prompt to cancel posting.\n");
        string name = ReadTitle("Item you need: ");
        if (IsFormCancelled(name)) { CancelForm(); return; }

        string category = ReadRequiredFormText("Category: ");
        if (IsFormCancelled(category)) { CancelForm(); return; }

        bool cancelled;
        double budget = ReadFormPrice("Maximum budget in PHP (0 = no limit): ", out cancelled);
        if (cancelled) { CancelForm(); return; }

        string notes = FormInput("Notes: ");
        if (IsFormCancelled(notes)) { CancelForm(); return; }

        string error = logic.PostRequest(name, category, budget, notes);
        if (error == "") WriteSuccess("\nYour request was posted!");
        else WriteError("\nCould not post: " + error);
        Pause();
    }

    static void ShowRequest(Request r)
    {
        string budget = "no limit";
        if (r.MaxBudget > 0) budget = "PHP " + r.MaxBudget.ToString("0.00", CultureInfo.InvariantCulture);

        Console.WriteLine(r.Name + "  (" + r.Category + ")  -  " + r.Status.ToUpperInvariant());
        Console.WriteLine("     Budget: " + budget);
        Console.WriteLine("     Notes: " + r.Notes);
    }

    static void MyRequestsScreen()
    {
        bool stay = true;
        while (stay)
        {
            ClearScreen();
            WriteHeading("MY ITEM REQUESTS\n");
            List<Request> mine = logic.MyRequests();
            if (mine.Count == 0) Console.WriteLine("You have no requests.");
            for (int index = 0; index < mine.Count; index++)
            {
                Console.Write("(" + (index + 1) + ") ");
                ShowRequest(mine[index]);
                Console.WriteLine();
            }

            int number = ReadInt("Enter a number from the list to manage (0 = go back): ", 0, mine.Count);
            if (sessionExpired) return;
            if (number == 0) { stay = false; continue; }

            Request chosen = mine[number - 1];
            if (chosen.Status != "Open")
            {
                WriteError("This request is closed and can no longer be edited.");
                Pause();
                continue;
            }

            Console.WriteLine("\n1. Edit budget and notes");
            Console.WriteLine("2. Close this request");
            Console.WriteLine("0. Back");
            string choice = Input("Choose: ");
            if (sessionExpired) return;

            if (choice == "1")
            {
                double budget = ReadOptionalPrice("Budget [" + chosen.MaxBudget + "]: ", chosen.MaxBudget);

                string notes = Input("Notes [" + chosen.Notes + "]: ");
                if (notes == "") notes = chosen.Notes;

                string error = logic.EditRequest(chosen, budget, notes);
                if (error == "") WriteSuccess("Request updated.");
                else WriteError("Could not update: " + error);
                Pause();
            }
            else if (choice == "2")
            {
                string sure = Input("Close this request? (y/n): ");
                if (sure.ToLower() != "y") continue;
                string error = logic.CloseRequest(chosen);
                if (error == "") WriteSuccess("Request closed.");
                else WriteError(error);
                Pause();
            }
        }
    }

    static void StatisticsScreen()
    {
        ShowAnnualCharts(logic.CurrentUser.Id, "All", false);
    }

    static void AdminStatisticsScreen()
    {
        bool stay = true;
        while (stay)
        {
            ClearScreen();
            const int boxWidth = 58;
            string border = new string('─', boxWidth);
            WriteInColor("╭" + border + "╮", ConsoleColor.Green);
            WriteProfileBoxRow("CAMPUS STATISTICS", boxWidth, ConsoleColor.Green);
            WriteInColor("╰" + border + "╯", ConsoleColor.Green);

            int activeListings = logic.ActiveListingsCount();
            int completedListings = logic.CompletedListingsCount();
            int openRequests = logic.OpenRequestsCount();
            int closedRequests = logic.ClosedRequestsCount();
            int activeReservations = logic.ActiveReservationsCount();
            int sold = SumCounts(logic.AnnualCompletedTransactions(null, "All", "Sell"));
            int donated = SumCounts(logic.AnnualCompletedTransactions(null, "All", "Donate"));
            int traded = SumCounts(logic.AnnualCompletedTransactions(null, "All", "Trade"));

            WriteProfileSection("OVERVIEW");
            Console.WriteLine("  Students            : " + logic.Students.Count);
            Console.WriteLine("  Listings            : " + (activeListings + completedListings)
                + " (" + activeListings + " active, " + completedListings + " completed)");
            Console.WriteLine("  Item requests       : " + (openRequests + closedRequests)
                + " (" + openRequests + " open, " + closedRequests + " closed)");
            Console.WriteLine("  Active reservations : " + activeReservations);

            WriteProfileSection("COMPLETED EXCHANGES");
            Console.WriteLine("  Sold                : " + sold);
            Console.WriteLine("  Donated             : " + donated);
            Console.WriteLine("  Traded              : " + traded);
            Console.WriteLine("  Total               : " + (sold + donated + traded));

            List<string> topCats = logic.TopCategories();
            if (topCats.Count > 0)
            {
                WriteProfileSection("TOP CATEGORIES");
                int shown = Math.Min(5, topCats.Count);
                for (int i = 0; i < shown; i++)
                    Console.WriteLine("  " + (i + 1) + ". " + topCats[i]);
            }

            WriteProfileSection("CAMPUS RATINGS");
            ShowRatingSummary(null);

            Console.WriteLine("\n1. View annual bar chart & feedback");
            Console.WriteLine("0. Back");
            string chartChoice = Input("Choose: ");
            if (sessionExpired) return;
            if (chartChoice == "1")
                ShowAnnualCharts(null, "All", true);
            else if (chartChoice == "0")
                stay = false;
        }
    }

    static void ShowAnnualCharts(string studentId, string role, bool admin)
    {
        string sellerRole = admin ? "All" : "Seller";
        SortedDictionary<int, int> sell = logic.AnnualCompletedTransactions(studentId, sellerRole, "Sell");
        SortedDictionary<int, int> donate = logic.AnnualCompletedTransactions(studentId, sellerRole, "Donate");
        SortedDictionary<int, int> trade = logic.AnnualCompletedTransactions(studentId, sellerRole, "Trade");
        SortedDictionary<int, int> got = new SortedDictionary<int, int>();
        if (!admin)
        {
            foreach (string type in new[] { "Sell", "Donate", "Trade" })
                foreach (KeyValuePair<int, int> pair in logic.AnnualCompletedTransactions(studentId, "Buyer", type))
                    got[pair.Key] = CountForYear(got, pair.Key) + pair.Value;
        }
        SortedDictionary<int, int> posted = logic.AnnualListingsPosted(studentId);
        SortedDictionary<int, int> listingsDone = logic.AnnualListingsPosted(studentId, "Completed");
        SortedDictionary<int, int> listingsOpen = logic.AnnualListingsPosted(studentId, "Open");
        SortedDictionary<int, int> requests = logic.AnnualRequestsPosted(studentId);
        SortedDictionary<int, int> requestsClosed = logic.AnnualRequestsPosted(studentId, "Closed");
        SortedDictionary<int, int> requestsOpen = logic.AnnualRequestsPosted(studentId, "Open");

        SortedSet<int> years = new SortedSet<int>();
        foreach (SortedDictionary<int, int> series in new[] { sell, donate, trade, got, posted, requests })
            foreach (int year in series.Keys) years.Add(year);
        if (years.Count > 1)
            for (int year = years.Min; year <= years.Max; year++) years.Add(year);

        ClearScreen();
        const int boxWidth = 58;
        string border = new string('─', boxWidth);
        WriteInColor("╭" + border + "╮", ConsoleColor.Green);
        WriteProfileBoxRow(admin ? "CAMPUS ACTIVITY & CHARTS" : "MY ACTIVITY & CHARTS", boxWidth, ConsoleColor.Green);
        WriteInColor("╰" + border + "╯", ConsoleColor.Green);

        if (years.Count == 0)
        {
            Console.WriteLine();
            WriteInColor("  No activity yet.", ConsoleColor.DarkGray);
        }
        else
        {
            int max = 1;
            foreach (int year in years)
                foreach (SortedDictionary<int, int> series in new[] { sell, donate, trade, got, posted, requests })
                    max = Math.Max(max, CountForYear(series, year));

            foreach (int year in years)
            {
                Console.WriteLine();
                WriteColored("  " + year + " ", ConsoleColor.White);
                WriteInColor(new string('─', 51), ConsoleColor.DarkGray);

                WriteInColor("  Listings & Requests", ConsoleColor.DarkGray);
                DrawBar("  Items posted", CountForYear(posted, year), max, ConsoleColor.White);
                DrawBar("    Completed", CountForYear(listingsDone, year), max, ConsoleColor.Green);
                DrawBar("    Not complete", CountForYear(listingsOpen, year), max, ConsoleColor.Red);
                DrawBar("  Requests", CountForYear(requests, year), max, ConsoleColor.Blue);
                DrawBar("    Closed", CountForYear(requestsClosed, year), max, ConsoleColor.DarkCyan);
                DrawBar("    Open", CountForYear(requestsOpen, year), max, ConsoleColor.DarkMagenta);

                Console.WriteLine();
                WriteInColor(admin ? "  Completed Transactions" : "  Completed (As Seller)", ConsoleColor.DarkGray);
                DrawBar("  Sold", CountForYear(sell, year), max, ConsoleColor.DarkYellow);
                DrawBar("  Donated", CountForYear(donate, year), max, ConsoleColor.Cyan);
                DrawBar("  Traded", CountForYear(trade, year), max, ConsoleColor.Yellow);
                if (!admin)
                {
                    Console.WriteLine();
                    WriteInColor("  Completed (As Buyer)", ConsoleColor.DarkGray);
                    DrawBar("  Received", CountForYear(got, year), max, ConsoleColor.Magenta);
                }
            }

            WriteProfileSection("SUMMARY");
            Console.WriteLine("  Posted   : " + SumCounts(posted) + " items (" + SumCounts(listingsDone)
                + " completed, " + SumCounts(listingsOpen) + " not complete)");
            Console.WriteLine("  Requests : " + SumCounts(requests) + " total (" + SumCounts(requestsClosed)
                + " closed, " + SumCounts(requestsOpen) + " open)");
            if (admin)
                Console.WriteLine("  Exchanges: " + SumCounts(sell) + " sold, " + SumCounts(donate)
                    + " donated, " + SumCounts(trade) + " traded");
            else
            {
                Console.WriteLine("  As seller: " + SumCounts(sell) + " sold, " + SumCounts(donate)
                    + " donated, " + SumCounts(trade) + " traded");
                Console.WriteLine("  As buyer : " + SumCounts(got) + " received");
            }
        }

        WriteProfileSection(admin ? "CAMPUS RATINGS" : "YOUR RATINGS");
        ShowRatingSummary(studentId);

        ShowFeedbackSection(studentId, admin);
        Pause();
    }

    static void ShowFeedbackSection(string studentId, bool admin)
    {
        List<Feedback> feedbackList = new List<Feedback>();
        foreach (Feedback f in logic.FeedbackEntries)
            if (studentId == null || f.RevieweeId == studentId) feedbackList.Add(f);
        feedbackList.Sort((a, b) =>
        {
            int dateOrder = b.DateSubmitted.CompareTo(a.DateSubmitted);
            return dateOrder != 0 ? dateOrder : b.Id.CompareTo(a.Id);
        });

        string title = admin ? "RECENT CAMPUS FEEDBACK (" + feedbackList.Count + ")"
            : "FEEDBACK RECEIVED (" + feedbackList.Count + ")";
        WriteProfileSection(title);

        if (feedbackList.Count == 0)
        {
            WriteInColor("  No feedback yet.", ConsoleColor.DarkGray);
            return;
        }

        int limit = admin ? Math.Min(10, feedbackList.Count) : feedbackList.Count;
        for (int i = 0; i < limit; i++)
        {
            Feedback f = feedbackList[i];
            Reservation r = logic.FindReservation(f.ReservationId);
            Item item = r == null ? null : logic.FindItem(r.ItemId);
            bool asSeller = item != null && item.OwnerId == f.RevieweeId;
            string roleLabel = asSeller ? "Seller" : "Buyer";
            Student reviewer = logic.FindStudent(f.ReviewerId);
            Student reviewee = logic.FindStudent(f.RevieweeId);

            Console.Write("  ");
            WriteColored("[" + roleLabel + "] ", asSeller ? ConsoleColor.Cyan : ConsoleColor.Magenta);
            WriteStars(f.Rating);
            Console.Write(" (" + f.Rating + "/5)  ");
            WriteColored(reviewer == null ? "Student" : reviewer.Name, ConsoleColor.White);
            if (admin && reviewee != null)
                WriteColored(" → " + reviewee.Name, ConsoleColor.Gray);
            if (item != null) WriteColored(" • \"" + item.Name + "\"", ConsoleColor.Gray);
            if (f.DateSubmitted != DateTime.MinValue)
                WriteColored(" • " + f.DateSubmitted.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ConsoleColor.DarkGray);
            Console.WriteLine();
            if (!string.IsNullOrWhiteSpace(f.Comment))
                WriteInColor("    \"" + f.Comment + "\"", ConsoleColor.Gray);
        }
        if (admin && feedbackList.Count > limit)
            WriteInColor("  ...and " + (feedbackList.Count - limit) + " more feedback entry(ies).", ConsoleColor.DarkGray);
    }

    static void WriteLegendEntry(string colorName, string label, ConsoleColor color)
    {
        Console.Write("  ");
        ConsoleColor original = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = color;
            Console.Write("■");
        }
        finally { Console.ForegroundColor = original; }
        Console.WriteLine(" " + colorName + " — " + label);
    }

    static int CountForYear(SortedDictionary<int, int> counts, int year)
    {
        int count;
        return counts.TryGetValue(year, out count) ? count : 0;
    }

    static int SumCounts(SortedDictionary<int, int> counts)
    {
        int total = 0;
        foreach (int count in counts.Values) total += count;
        return total;
    }

    static void DrawBar(string label, int count, int max, ConsoleColor color)
    {
        Console.Write("  " + label.PadRight(19) + " ");
        int width = count == 0 ? 0 : Math.Max(1, count * 24 / max);
        if (width == 0)
        {
            WriteInColor("0", ConsoleColor.DarkGray);
            return;
        }
        WriteColored(new string('█', width), color);
        Console.WriteLine(" " + count);
    }

    static void ShowProfile(Student student)
    {
        ClearScreen();
        int completed = logic.CompletedTransactionCount(student.Id);
        List<Item> listings = logic.PublicItems(student.Id);

        const int boxWidth = 58;
        string border = new string('─', boxWidth);
        WriteInColor("╭" + border + "╮", ConsoleColor.Green);
        WriteProfileBoxRow("STUDENT PROFILE", boxWidth, ConsoleColor.Green);
        WriteInColor("├" + border + "┤", ConsoleColor.Green);
        WriteProfileBoxRow("Name   : " + student.Name, boxWidth, ConsoleColor.White);
        WriteProfileBoxRow("Course : " + student.Course, boxWidth, ConsoleColor.Cyan);
        WriteProfileBoxRow("Stats  : " + completed + " completed  •  " + listings.Count + " active post(s)", boxWidth, ConsoleColor.Gray);
        WriteInColor("╰" + border + "╯", ConsoleColor.Green);

        WriteProfileSection("RATINGS & BREAKDOWN");
        ShowRatingSummary(student.Id);

        WriteProfileSection("ACTIVE LISTINGS (" + listings.Count + ")");
        if (listings.Count == 0)
        {
            WriteInColor("  No active listings right now.", ConsoleColor.DarkGray);
        }
        else
        {
            for (int index = 0; index < listings.Count; index++)
            {
                ShowListing(listings[index], index + 1);
                if (index < listings.Count - 1) Console.WriteLine();
            }
        }

        ShowFeedbackSection(student.Id, false);
    }

    static void WriteProfileBoxRow(string content, int innerWidth, ConsoleColor textColor)
    {
        string text = "  " + (content ?? "");
        if (text.Length > innerWidth) text = text.Substring(0, innerWidth - 1) + "…";
        WriteColored("│", ConsoleColor.Green);
        WriteColored(text.PadRight(innerWidth), textColor);
        WriteInColor("│", ConsoleColor.Green);
    }

    static string RatingText(double average, int count)
    {
        if (count == 0) return "Not rated yet";
        int stars = (int)Math.Round(average, MidpointRounding.AwayFromZero);
        return average.ToString("0.0", CultureInfo.InvariantCulture) + "/5 "
            + new string('★', stars) + new string('☆', 5 - stars)
            + " (" + count + (count == 1 ? " rating)" : " ratings)");
    }

    // studentId null = whole campus. Shows average, number of ratings and a star breakdown.
    static void ShowRatingSummary(string studentId)
    {
        int allCount, sellerCount, buyerCount;
        double allAverage = logic.AverageRating(studentId, "All", out allCount);
        double sellerAverage = logic.AverageRating(studentId, "Seller", out sellerCount);
        double buyerAverage = logic.AverageRating(studentId, "Buyer", out buyerCount);
        WriteRatingLine("Overall", allAverage, allCount);
        WriteRatingLine("Seller", sellerAverage, sellerCount);
        WriteRatingLine("Buyer", buyerAverage, buyerCount);
        if (allCount == 0) return;

        Console.WriteLine();
        int[] stars = logic.RatingCounts(studentId, "All");
        int biggest = 1;
        for (int s = 1; s <= 5; s++) biggest = Math.Max(biggest, stars[s]);
        for (int s = 5; s >= 1; s--)
        {
            int width = stars[s] == 0 ? 0 : Math.Max(1, stars[s] * 20 / biggest);
            Console.Write("  " + s + " ");
            WriteColored("★ ", ConsoleColor.Yellow);
            WriteColored(new string('█', width), ConsoleColor.Yellow);
            WriteColored(new string('░', 20 - width), ConsoleColor.DarkGray);
            Console.WriteLine(" " + stars[s]);
        }
    }

    static void MyTransactionsScreen()
    {
        bool stay = true;
        while (stay)
        {
            List<Reservation> transactions = logic.CompletedTransactionsForCurrentUser();
            ClearScreen();
            const int boxWidth = 62;
            string border = new string('─', boxWidth);
            WriteInColor("╭" + border + "╮", ConsoleColor.Green);
            WriteProfileBoxRow("MY TRANSACTIONS", boxWidth, ConsoleColor.Green);
            WriteInColor("╰" + border + "╯", ConsoleColor.Green);

            if (transactions.Count == 0)
            {
                Console.WriteLine();
                WriteInColor("  You have no completed transactions yet.", ConsoleColor.DarkGray);
                Pause();
                return;
            }

            // Group by year (newest year first); within each year, unrated first then newest date first.
            SortedDictionary<int, List<Reservation>> byYear = new SortedDictionary<int, List<Reservation>>();
            int totalSold = 0, totalDonated = 0, totalTraded = 0, totalReceived = 0, pending = 0;
            foreach (Reservation r in transactions)
            {
                int year = r.DateCompleted.Year;
                if (!byYear.ContainsKey(year)) byYear[year] = new List<Reservation>();
                byYear[year].Add(r);

                Item item = logic.FindItem(r.ItemId);
                bool youOwn = item != null && item.OwnerId == logic.CurrentUser.Id;
                if (youOwn)
                {
                    if (item.ListingType == "Sell") totalSold++;
                    else if (item.ListingType == "Donate") totalDonated++;
                    else if (item.ListingType == "Trade") totalTraded++;
                }
                else totalReceived++;

                if (!logic.HasReviewed(r.Id, logic.CurrentUser.Id)) pending++;
            }

            Console.WriteLine("  Total    : " + transactions.Count + " completed  (As seller: "
                + totalSold + " sold, " + totalDonated + " donated, " + totalTraded
                + " traded | As buyer: " + totalReceived + " received)");
            Console.Write("  Ratings  : ");
            if (pending > 0) WriteColored(pending + " waiting for your rating", ConsoleColor.Yellow);
            else WriteColored("All rated", ConsoleColor.Green);
            WriteInColor("  •  " + (transactions.Count - pending) + " rated", ConsoleColor.DarkGray);

            List<int> yearsDesc = new List<int>(byYear.Keys);
            yearsDesc.Reverse();

            List<Reservation> ordered = new List<Reservation>();
            foreach (int year in yearsDesc)
            {
                List<Reservation> yearList = byYear[year];
                yearList.Sort((a, b) =>
                {
                    bool aDone = logic.HasReviewed(a.Id, logic.CurrentUser.Id);
                    bool bDone = logic.HasReviewed(b.Id, logic.CurrentUser.Id);
                    if (aDone != bDone) return aDone ? 1 : -1;
                    return b.DateCompleted.CompareTo(a.DateCompleted);
                });

                int ySold = 0, yDonated = 0, yTraded = 0, yReceived = 0;
                foreach (Reservation r in yearList)
                {
                    Item it = logic.FindItem(r.ItemId);
                    bool youOwn = it != null && it.OwnerId == logic.CurrentUser.Id;
                    if (youOwn)
                    {
                        if (it.ListingType == "Sell") ySold++;
                        else if (it.ListingType == "Donate") yDonated++;
                        else if (it.ListingType == "Trade") yTraded++;
                    }
                    else yReceived++;
                }

                Console.WriteLine();
                WriteColored("  " + year, ConsoleColor.White);
                WriteInColor("  (" + yearList.Count + " total: " + ySold + " sold, " + yDonated
                    + " donated, " + yTraded + " traded, " + yReceived + " received)", ConsoleColor.DarkGray);
                WriteInColor("  " + new string('─', 60), ConsoleColor.DarkGray);

                foreach (Reservation r in yearList)
                {
                    ordered.Add(r);
                    int displayNum = ordered.Count;
                    Item item = logic.FindItem(r.ItemId);
                    bool youOwn = item.OwnerId == logic.CurrentUser.Id;
                    Student other = logic.FindStudent(youOwn ? r.ReserverId : item.OwnerId);
                    Feedback mine = logic.FindFeedback(r.Id, logic.CurrentUser.Id);
                    string action = item.ListingType == "Donate" ? (youOwn ? "You donated to" : "Donated to you by")
                        : item.ListingType == "Trade" ? (youOwn ? "You traded with" : "Traded with")
                        : (youOwn ? "You sold to" : "You bought from");
                    string date = r.DateCompleted.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                    Console.Write("  " + displayNum + ". " + date + " | " + item.Name + " | " + action + " "
                        + (other == null ? "a student" : other.Name) + " | ");
                    if (mine != null)
                    {
                        WriteStars(mine.Rating);
                        Console.WriteLine();
                    }
                    else
                    {
                        WriteInColor("Rate needed", ConsoleColor.Yellow);
                    }
                }
            }
            Console.WriteLine();

            int number = ReadInt("Choose a number to rate or view details (0 = back): ", 0, ordered.Count);
            if (sessionExpired) return;
            if (number == 0) { stay = false; continue; }

            Reservation selected = ordered[number - 1];
            Item selectedItem = selected == null ? null : logic.FindItem(selected.ItemId);
            if (selected == null || selectedItem == null)
            {
                WriteError("Choose one of your completed transactions shown above.");
                Pause();
                continue;
            }

            string selectedOtherId = selectedItem.OwnerId == logic.CurrentUser.Id
                ? selected.ReserverId : selectedItem.OwnerId;
            Student selectedOther = logic.FindStudent(selectedOtherId);
            string otherRole = selectedItem.OwnerId == logic.CurrentUser.Id ? "reserver" : "seller";
            bool reviewed = logic.HasReviewed(selected.Id, logic.CurrentUser.Id);
            bool transactionMenu = true;
            while (transactionMenu)
            {
                ClearScreen();
                WriteHeading("TRANSACTION DETAILS");
                Console.WriteLine("Item: " + selectedItem.Name);
                Console.WriteLine("Other student: " + (selectedOther == null ? "Student" : selectedOther.Name));
                Feedback mine = logic.FindFeedback(selected.Id, logic.CurrentUser.Id);
                Feedback theirs = logic.FindFeedback(selected.Id, selectedOtherId);
                Console.Write("\nYour rating   : ");
                if (mine == null) WriteInColor("not rated yet", ConsoleColor.DarkGray);
                else
                {
                    WriteStars(mine.Rating);
                    Console.WriteLine(" (" + mine.Rating + "/5)" + (string.IsNullOrWhiteSpace(mine.Comment) ? "" : " - " + mine.Comment));
                }
                Console.Write("Their rating  : ");
                if (theirs == null) WriteInColor("not rated you yet", ConsoleColor.DarkGray);
                else
                {
                    WriteStars(theirs.Rating);
                    Console.WriteLine(" (" + theirs.Rating + "/5)" + (string.IsNullOrWhiteSpace(theirs.Comment) ? "" : " - " + theirs.Comment));
                }
                Console.WriteLine("\n1. View " + otherRole + " profile and ratings");
                if (!reviewed) Console.WriteLine("2. Leave feedback");
                else Console.WriteLine("(You already rated this transaction.)");
                Console.WriteLine("0. Back to my transactions");
                string action = Input("Choose: ");
                if (sessionExpired) return;

                if (action == "1")
                {
                    if (selectedOther == null) WriteError("This student's profile is unavailable.");
                    else ShowProfile(selectedOther);
                    Pause();
                }
                else if (action == "2" && !reviewed)
                {
                    Console.WriteLine("\nRate " + (selectedOther == null ? "this student" : selectedOther.Name)
                        + " for \"" + selectedItem.Name + "\"");
                    Console.WriteLine("  1 = Poor, 2 = Fair, 3 = Good, 4 = Very good, 5 = Excellent");
                    int rating = ReadInt("Rating (1 to 5 stars, 0 = cancel): ", 0, 5);
                    if (sessionExpired) return;
                    if (rating == 0) continue;
                    string comment = Input("Comment (optional): ");
                    Console.Write("You are giving ");
                    WriteStars(rating);
                    Console.WriteLine(" (" + rating + "/5)");
                    string confirm = Input("Submit? You cannot change it later (y/n): ");
                    if (confirm.ToLower() != "y") { WriteError("Rating not submitted."); Pause(); continue; }
                    string error = logic.AddFeedback(selected.Id, rating, comment);
                    if (error == "") WriteSuccess("Thank you! Your " + rating + "-star rating was saved.");
                    else WriteError(error);
                    Pause();
                    reviewed = logic.HasReviewed(selected.Id, logic.CurrentUser.Id);
                }
                else if (action == "0") transactionMenu = false;
            }
        }
    }

    static void AdminMenu()
    {
        bool stay = true;
        while (stay)
        {
            ClearScreen();
            int activeListings = logic.ActiveListingsCount();
            int openRequests = logic.OpenRequestsCount();
            int activeReservations = logic.ActiveReservationsCount();
            int studentsCount = logic.Students.Count;

            const int boxWidth = 60;
            string border = new string('─', boxWidth);
            WriteInColor("╭" + border + "╮", ConsoleColor.Green);
            WriteProfileBoxRow("ADMIN MENU", boxWidth, ConsoleColor.Green);
            WriteInColor("├" + border + "┤", ConsoleColor.Green);
            WriteProfileBoxRow(studentsCount + " students  •  " + activeListings + " active listings  •  "
                + openRequests + " open requests", boxWidth, ConsoleColor.Gray);
            if (activeReservations > 0)
                WriteProfileBoxRow(activeReservations + " active reservation(s) in progress", boxWidth, ConsoleColor.Cyan);
            WriteInColor("╰" + border + "╯", ConsoleColor.Green);
            Console.WriteLine();

            Console.Write("1. Manage listings");
            if (activeListings > 0) WriteColored("  [" + activeListings + " active]", ConsoleColor.Cyan);
            Console.WriteLine();

            Console.Write("2. Manage item requests");
            if (openRequests > 0) WriteColored("  [" + openRequests + " open]", ConsoleColor.Cyan);
            Console.WriteLine();

            Console.Write("3. Manage students");
            WriteColored("  [" + studentsCount + "]", ConsoleColor.DarkGray);
            Console.WriteLine();

            Console.WriteLine("4. Manage prohibited words");
            Console.WriteLine("5. Manage meetup spots");
            Console.WriteLine("6. Campus statistics & charts");
            Console.WriteLine("0. Logout");

            string choice = Input("\nChoose: ");
            if (sessionExpired) { ForceLogout(); return; }

            if (choice == "1") AdminListingsScreen();
            else if (choice == "2") AdminRequestsScreen();
            else if (choice == "3") AdminStudentsMenu();
            else if (choice == "4") AdminProhibitedMenu();
            else if (choice == "5") AdminSpotsMenu();
            else if (choice == "6") AdminStatisticsScreen();
            else if (choice == "0") stay = false;

            if (sessionExpired) { ForceLogout(); return; }
        }
        ClearScreen();
        Console.WriteLine("You have been logged out.");
        Pause();
    }

    static void AdminListingsScreen()
    {
        string filter = "Active";
        string keyword = "";

        while (true)
        {
            ClearScreen();
            int activeTotal = logic.ActiveListingsCount();
            int completedTotal = logic.CompletedListingsCount();
            List<Item> listings = logic.AdminListings(filter, keyword);

            const int boxWidth = 62;
            string border = new string('─', boxWidth);
            WriteInColor("╭" + border + "╮", ConsoleColor.Green);
            WriteProfileBoxRow("MANAGE LISTINGS", boxWidth, ConsoleColor.Green);
            WriteInColor("╰" + border + "╯", ConsoleColor.Green);

            Console.WriteLine("Filters: [A] Active (" + activeTotal + ")  [C] Completed (" + completedTotal
                + ")  [L] All (" + (activeTotal + completedTotal) + ")  [K] Search  [0] Back");
            Console.WriteLine("Showing: " + filter
                + (keyword == "" ? "" : " | Search: \"" + keyword + "\"")
                + "  (" + listings.Count + " found)\n");

            if (listings.Count == 0)
            {
                WriteInColor("  No listings match this view.", ConsoleColor.DarkGray);
            }
            else
            {
                for (int index = 0; index < listings.Count; index++)
                {
                    Item item = listings[index];
                    Student owner = logic.FindStudent(item.OwnerId);
                    string ownerLabel = (owner == null ? "Unknown" : owner.Name) + " (" + item.OwnerId + ")";

                    if (logic.IsListingCompleted(item))
                    {
                        string date = item.DatePosted == DateTime.MinValue ? ""
                            : item.DatePosted.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " | ";
                        WriteInColor("[" + (index + 1) + "] " + date + item.Name + " (" + item.ListingType
                            + ") | By: " + ownerLabel + " | COMPLETED", ConsoleColor.DarkGreen);
                    }
                    else
                    {
                        ShowListing(item, index + 1);
                        Console.WriteLine("     Owner ID: " + item.OwnerId
                            + " | Active reservations: " + logic.ActiveCount(item) + " / " + item.ReserveLimit);
                        Console.WriteLine();
                    }
                }
            }

            string input = Input("\nListing number to manage, filter letter, or 0 to go back: ").Trim();
            if (sessionExpired || input == "0") return;

            if (input.Equals("A", StringComparison.OrdinalIgnoreCase)) { filter = "Active"; continue; }
            if (input.Equals("C", StringComparison.OrdinalIgnoreCase)) { filter = "Completed"; continue; }
            if (input.Equals("L", StringComparison.OrdinalIgnoreCase)) { filter = "All"; keyword = ""; continue; }
            if (input.Equals("K", StringComparison.OrdinalIgnoreCase))
            {
                keyword = Input("Search item, category, or owner (Enter clears): ").Trim();
                continue;
            }

            int number;
            if (!int.TryParse(input, out number) || number < 1 || number > listings.Count)
            {
                WriteError("Enter a listing number, A, C, L, K, or 0.");
                Pause();
                continue;
            }

            AdminManageSingleListing(listings[number - 1]);
            if (sessionExpired) return;
        }
    }

    static void AdminManageSingleListing(Item item)
    {
        bool stay = true;
        while (stay && !item.IsRemoved)
        {
            ClearScreen();
            WriteHeading("LISTING DETAILS (ADMIN)");
            ShowListing(item);
            Student owner = logic.FindStudent(item.OwnerId);
            Console.WriteLine("     Owner      : " + (owner == null ? "(removed student)" : owner.Name + " (" + owner.Id + ")"));
            Console.WriteLine("     Status     : " + logic.ListingStatus(item));
            int activeRes = logic.ActiveCount(item);
            Console.WriteLine("     Active res : " + activeRes);

            Console.WriteLine("\n1. View owner profile");
            Console.WriteLine("2. Remove this listing");
            Console.WriteLine("0. Back");

            string choice = Input("Choose: ");
            if (sessionExpired) return;

            if (choice == "1")
            {
                if (owner == null) WriteError("Owner profile is unavailable.");
                else ShowProfile(owner);
                Pause();
            }
            else if (choice == "2")
            {
                if (activeRes > 0)
                    WriteInColor("Note: " + activeRes + " active reservation(s) will be cancelled and notified.", ConsoleColor.Yellow);
                string reason = Input("Reason for removal (optional, Enter to skip): ").Trim();
                string sure = Input("Remove \"" + item.Name + "\"? (y/n): ");
                if (sure.ToLower() != "y") continue;

                string error = logic.AdminRemoveItem(item.Id, reason);
                if (error == "") WriteSuccess("Listing removed and student notified.");
                else WriteError(error);
                Pause();
                stay = false;
            }
            else if (choice == "0")
            {
                stay = false;
            }
        }
    }

    static void AdminRequestsScreen()
    {
        string filter = "Open";
        string keyword = "";

        while (true)
        {
            ClearScreen();
            int openTotal = logic.OpenRequestsCount();
            int closedTotal = logic.ClosedRequestsCount();
            List<Request> requests = logic.AdminRequests(filter, keyword);

            const int boxWidth = 62;
            string border = new string('─', boxWidth);
            WriteInColor("╭" + border + "╮", ConsoleColor.Green);
            WriteProfileBoxRow("MANAGE ITEM REQUESTS", boxWidth, ConsoleColor.Green);
            WriteInColor("╰" + border + "╯", ConsoleColor.Green);

            Console.WriteLine("Filters: [O] Open (" + openTotal + ")  [C] Closed (" + closedTotal
                + ")  [A] All (" + (openTotal + closedTotal) + ")  [K] Search  [0] Back");
            Console.WriteLine("Showing: " + filter
                + (keyword == "" ? "" : " | Search: \"" + keyword + "\"")
                + "  (" + requests.Count + " found)\n");

            if (requests.Count == 0)
            {
                WriteInColor("  No requests match this view.", ConsoleColor.DarkGray);
            }
            else
            {
                for (int index = 0; index < requests.Count; index++)
                {
                    Request r = requests[index];
                    Student who = logic.FindStudent(r.RequesterId);
                    string requesterLabel = (who == null ? "(removed student)" : who.Name) + " (" + r.RequesterId + ")";
                    Console.Write("[" + (index + 1) + "] ");
                    ShowRequest(r);
                    Console.WriteLine("     Requested by: " + requesterLabel
                        + (r.DatePosted == DateTime.MinValue ? "" : " | Posted: " + r.DatePosted.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
                    Console.WriteLine();
                }
            }

            string input = Input("Request number to manage, filter letter, or 0 to go back: ").Trim();
            if (sessionExpired || input == "0") return;

            if (input.Equals("O", StringComparison.OrdinalIgnoreCase)) { filter = "Open"; continue; }
            if (input.Equals("C", StringComparison.OrdinalIgnoreCase)) { filter = "Closed"; continue; }
            if (input.Equals("A", StringComparison.OrdinalIgnoreCase)) { filter = "All"; keyword = ""; continue; }
            if (input.Equals("K", StringComparison.OrdinalIgnoreCase))
            {
                keyword = Input("Search item, category, or student (Enter clears): ").Trim();
                continue;
            }

            int number;
            if (!int.TryParse(input, out number) || number < 1 || number > requests.Count)
            {
                WriteError("Enter a request number, O, C, A, K, or 0.");
                Pause();
                continue;
            }

            Request selected = requests[number - 1];
            Student requester = logic.FindStudent(selected.RequesterId);
            bool reqMenu = true;
            while (reqMenu && !selected.IsRemoved)
            {
                ClearScreen();
                WriteHeading("REQUEST DETAILS (ADMIN)");
                ShowRequest(selected);
                Console.WriteLine("     Requested by: " + (requester == null ? "(removed student)" : requester.Name + " (" + requester.Id + ")"));

                Console.WriteLine("\n1. View requester profile");
                Console.WriteLine("2. Remove this request");
                Console.WriteLine("0. Back");

                string action = Input("Choose: ");
                if (sessionExpired) return;

                if (action == "1")
                {
                    if (requester == null) WriteError("Requester profile is unavailable.");
                    else ShowProfile(requester);
                    Pause();
                }
                else if (action == "2")
                {
                    string reason = Input("Reason for removal (optional, Enter to skip): ").Trim();
                    string sure = Input("Remove request \"" + selected.Name + "\"? (y/n): ");
                    if (sure.ToLower() != "y") continue;

                    string error = logic.AdminRemoveRequest(selected.Id, reason);
                    if (error == "") WriteSuccess("Request removed and student notified.");
                    else WriteError(error);
                    Pause();
                    reqMenu = false;
                }
                else if (action == "0")
                {
                    reqMenu = false;
                }
            }
        }
    }

    static void AdminProhibitedMenu()
    {
        bool stay = true;
        while (stay)
        {
            ClearScreen();
            const int boxWidth = 54;
            string border = new string('─', boxWidth);
            WriteInColor("╭" + border + "╮", ConsoleColor.Green);
            WriteProfileBoxRow("PROHIBITED WORDS (" + logic.Prohibited.Count + ")", boxWidth, ConsoleColor.Green);
            WriteInColor("╰" + border + "╯", ConsoleColor.Green);
            Console.WriteLine();

            if (logic.Prohibited.Count == 0)
                WriteInColor("  (list is empty)", ConsoleColor.DarkGray);
            for (int i = 0; i < logic.Prohibited.Count; i++)
                Console.WriteLine("  " + (i + 1) + ". " + logic.Prohibited[i]);

            Console.WriteLine("\n[A] Add   [E] Edit   [R] Remove   [0] Back");
            string choice = Input("Choose: ").ToUpper();
            if (sessionExpired) return;

            if (choice == "A")
            {
                string word = Input("Word or phrase to block (0 = cancel): ");
                if (word == "0") continue;
                string error = logic.AddProhibited(word);
                if (error == "") WriteSuccess("Added.");
                else WriteError(error);
                Pause();
            }
            else if (choice == "E" && logic.Prohibited.Count > 0)
            {
                int number = ReadInt("Number to edit (0 = cancel): ", 0, logic.Prohibited.Count);
                if (sessionExpired || number == 0) continue;
                string word = Input("New word or phrase [" + logic.Prohibited[number - 1] + "] (0 = cancel): ");
                if (word == "0") continue;
                string error = logic.EditProhibited(number - 1, word);
                if (error == "") WriteSuccess("Updated.");
                else WriteError(error);
                Pause();
            }
            else if (choice == "R" && logic.Prohibited.Count > 0)
            {
                int number = ReadInt("Number to remove (0 = cancel): ", 0, logic.Prohibited.Count);
                if (sessionExpired || number == 0) continue;
                string sure = Input("Remove \"" + logic.Prohibited[number - 1] + "\"? (y/n): ");
                if (sure.ToLower() != "y") continue;
                logic.RemoveProhibited(number - 1);
                WriteSuccess("Removed.");
                Pause();
            }
            else if (choice == "0")
            {
                stay = false;
            }
        }
    }

    static void AdminSpotsMenu()
    {
        bool stay = true;
        while (stay)
        {
            ClearScreen();
            const int boxWidth = 54;
            string border = new string('─', boxWidth);
            WriteInColor("╭" + border + "╮", ConsoleColor.Green);
            WriteProfileBoxRow("MEETUP SPOTS (" + logic.MeetupSpots.Count + ")", boxWidth, ConsoleColor.Green);
            WriteInColor("╰" + border + "╯", ConsoleColor.Green);
            Console.WriteLine();

            if (logic.MeetupSpots.Count == 0)
                WriteInColor("  (no meetup spots yet)", ConsoleColor.DarkGray);
            for (int i = 0; i < logic.MeetupSpots.Count; i++)
                Console.WriteLine("  " + (i + 1) + ". " + logic.MeetupSpots[i]);
            WriteInColor("\n  (\"Others\" is always shown as an extra option for students.)", ConsoleColor.DarkGray);

            Console.WriteLine("\n[A] Add   [E] Edit   [R] Remove   [0] Back");
            string choice = Input("Choose: ").ToUpper();
            if (sessionExpired) return;

            if (choice == "A")
            {
                string spot = Input("New spot name (0 = cancel): ");
                if (spot == "0") continue;
                string error = logic.AddMeetupSpot(spot);
                if (error == "") WriteSuccess("Added.");
                else WriteError(error);
                Pause();
            }
            else if (choice == "E" && logic.MeetupSpots.Count > 0)
            {
                int number = ReadInt("Number to edit (0 = cancel): ", 0, logic.MeetupSpots.Count);
                if (sessionExpired || number == 0) continue;
                string spot = Input("New name [" + logic.MeetupSpots[number - 1] + "] (0 = cancel): ");
                if (spot == "0") continue;
                string error = logic.EditMeetupSpot(number - 1, spot);
                if (error == "") WriteSuccess("Updated.");
                else WriteError(error);
                Pause();
            }
            else if (choice == "R" && logic.MeetupSpots.Count > 0)
            {
                int number = ReadInt("Number to remove (0 = cancel): ", 0, logic.MeetupSpots.Count);
                if (sessionExpired || number == 0) continue;
                string sure = Input("Remove \"" + logic.MeetupSpots[number - 1] + "\"? (y/n): ");
                if (sure.ToLower() != "y") continue;
                logic.RemoveMeetupSpot(number - 1);
                WriteSuccess("Removed.");
                Pause();
            }
            else if (choice == "0")
            {
                stay = false;
            }
        }
    }

    static void AdminStudentsMenu()
    {
        string keyword = "";

        while (true)
        {
            ClearScreen();
            List<Student> shown = logic.AdminStudents(keyword);

            const int boxWidth = 64;
            string border = new string('─', boxWidth);
            WriteInColor("╭" + border + "╮", ConsoleColor.Green);
            WriteProfileBoxRow("MANAGE STUDENTS (" + logic.Students.Count + ")", boxWidth, ConsoleColor.Green);
            WriteInColor("╰" + border + "╯", ConsoleColor.Green);
            Console.WriteLine("Actions: [A] Add student  [S] Search"
                + (keyword == "" ? "" : " (\"" + keyword + "\")") + "  [0] Back\n");

            if (shown.Count == 0)
            {
                WriteInColor("  No students match this search.", ConsoleColor.DarkGray);
            }
            else
            {
                for (int i = 0; i < shown.Count; i++)
                {
                    Student s = shown[i];
                    Console.Write("  " + (i + 1).ToString().PadLeft(2) + ". "
                        + s.Id + " | " + s.Name + " | " + s.Course + " | " + s.Email);
                    if (s.MustChangePin) WriteColored("  [temp PIN]", ConsoleColor.Yellow);
                    Console.WriteLine();
                }
            }

            string input = Input("\nStudent number to manage, A to add, S to search, or 0 to go back: ").Trim();
            if (sessionExpired || input == "0") return;

            if (input.Equals("S", StringComparison.OrdinalIgnoreCase))
            {
                keyword = Input("Search ID, name, course, or email (Enter clears): ").Trim();
                continue;
            }

            if (input.Equals("A", StringComparison.OrdinalIgnoreCase))
            {
                AdminAddStudentScreen();
                if (sessionExpired) return;
                continue;
            }

            int number;
            if (!int.TryParse(input, out number) || number < 1 || number > shown.Count)
            {
                WriteError("Enter a student number, A, S, or 0.");
                Pause();
                continue;
            }

            AdminManageSingleStudent(shown[number - 1]);
            if (sessionExpired) return;
        }
    }

    static void AdminAddStudentScreen()
    {
        ClearScreen();
        WriteHeading("ADD STUDENT");
        Console.WriteLine("Type CANCEL at any prompt to cancel.\n");

        string id = FormInput("Student ID: ");
        if (IsFormCancelled(id)) { CancelForm(); return; }
        string name = FormInput("Full name: ");
        if (IsFormCancelled(name)) { CancelForm(); return; }
        string course = FormInput("Course: ");
        if (IsFormCancelled(course)) { CancelForm(); return; }
        string email = FormInput("School email: ");
        if (IsFormCancelled(email)) { CancelForm(); return; }
        string pin = FormInput("Temporary PIN (4-6 digits): ");
        if (IsFormCancelled(pin)) { CancelForm(); return; }

        string error = logic.AddStudent(id, name, course, email, pin);
        if (error == "") WriteSuccess("\nStudent added. They must change their PIN on first login.");
        else WriteError("\nCould not add: " + error);
        Pause();
    }

    static void AdminManageSingleStudent(Student s)
    {
        bool stay = true;
        while (stay)
        {
            ClearScreen();
            WriteHeading("STUDENT DETAILS (ADMIN)");
            Console.WriteLine("ID     : " + s.Id);
            Console.WriteLine("Name   : " + s.Name);
            Console.WriteLine("Course : " + s.Course);
            Console.WriteLine("Email  : " + s.Email);
            Console.WriteLine("PIN    : " + (s.MustChangePin ? "Temporary (must change on login)" : "Set by student"));

            int activeItems = 0, openReqs = 0;
            foreach (Item i in logic.Items)
                if (!i.IsRemoved && i.ListingType != "Rent" && !logic.IsListingCompleted(i) && i.OwnerId == s.Id) activeItems++;
            foreach (Request r in logic.Requests)
                if (!r.IsRemoved && r.Status == "Open" && r.RequesterId == s.Id) openReqs++;
            Console.WriteLine("Stats  : " + activeItems + " active listing(s) • "
                + openReqs + " open request(s) • " + logic.CompletedTransactionCount(s.Id) + " completed");

            Console.WriteLine("\n1. View public profile & ratings");
            Console.WriteLine("2. Edit student details");
            Console.WriteLine("3. Reset PIN");
            Console.WriteLine("4. Remove student");
            Console.WriteLine("0. Back");

            string choice = Input("Choose: ");
            if (sessionExpired) return;

            if (choice == "1")
            {
                ShowProfile(s);
                Pause();
            }
            else if (choice == "2")
            {
                Console.WriteLine("\n(Press Enter to keep the current value)");
                string name = Input("Full name [" + s.Name + "]: ");
                if (name == "") name = s.Name;
                string course = Input("Course [" + s.Course + "]: ");
                if (course == "") course = s.Course;
                string email = Input("Email [" + s.Email + "]: ");
                if (email == "") email = s.Email;

                string error = logic.EditStudent(s.Id, name, course, email);
                if (error == "") WriteSuccess("Student updated.");
                else WriteError("Could not update: " + error);
                Pause();
            }
            else if (choice == "3")
            {
                string pin = Input("New temporary PIN (4-6 digits, 0 = cancel): ");
                if (pin == "0") continue;
                string error = logic.ResetStudentPin(s.Id, pin);
                if (error == "") WriteSuccess("PIN reset. The student must change it at next login.");
                else WriteError("Could not reset: " + error);
                Pause();
            }
            else if (choice == "4")
            {
                if (activeItems > 0 || openReqs > 0)
                    WriteInColor("This will also remove " + activeItems + " active listing(s) and "
                        + openReqs + " open request(s), and cancel active reservations.", ConsoleColor.Yellow);
                string sure = Input("Remove " + s.Name + " (" + s.Id + ")? (y/n): ");
                if (sure.ToLower() != "y") continue;

                string error = logic.RemoveStudent(s.Id);
                if (error == "")
                {
                    WriteSuccess("Student removed.");
                    stay = false;
                }
                else WriteError(error);
                Pause();
            }
            else if (choice == "0")
            {
                stay = false;
            }
        }
    }
}
