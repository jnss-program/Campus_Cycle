
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

class CampusLogic
{
    // Override with the CAMPUSCYCLE_ADMIN_ID / CAMPUSCYCLE_ADMIN_PIN environment variables.
    static readonly string AdminId = Environment.GetEnvironmentVariable("CAMPUSCYCLE_ADMIN_ID") ?? "admin";
    static readonly string AdminPin = Environment.GetEnvironmentVariable("CAMPUSCYCLE_ADMIN_PIN") ?? "admin123";
    const int Pbkdf2Iterations = 100000;
    const string HashPrefix = "v2:";

    readonly FileStorage storage;

    public List<Student> Students { get; private set; }
    public List<Item> Items { get; private set; }
    public List<Reservation> Reservations { get; private set; }
    public List<Feedback> FeedbackEntries { get; private set; }
    public List<Notification> Notifications { get; private set; }
    public List<Request> Requests { get; private set; }
    public List<string> Prohibited { get; private set; }
    public List<string> MeetupSpots { get; private set; }

    public Student CurrentUser { get; private set; }
    public bool IsAdmin { get; private set; }

    public CampusLogic()
    {
        storage = new FileStorage();
    }

    public CampusLogic(string folder)
    {
        storage = new FileStorage(folder);
    }

    public void LoadAll()
    {
        Students = storage.LoadStudents();
        Items = storage.LoadItems();
        Reservations = storage.LoadReservations();
        FeedbackEntries = storage.LoadFeedback();
        Notifications = storage.LoadNotifications();
        Requests = storage.LoadRequests();
        Prohibited = storage.LoadProhibited();

        if (storage.MeetupFileExists())
        {
            MeetupSpots = storage.LoadMeetupSpots();
        }
        else
        {
            MeetupSpots = DefaultMeetupSpots();
            storage.SaveMeetupSpots(MeetupSpots);
        }

        HashPlainPins();
        BackfillPostedDates();
    }

    // Old rows have no posted date, so the chart skipped them. Give them one (earliest reservation, else today).
    void BackfillPostedDates()
    {
        bool changed = false;
        foreach (Item item in Items)
        {
            if (item.DatePosted != DateTime.MinValue) continue;
            DateTime date = DateTime.MinValue;
            foreach (Reservation r in Reservations)
                if (r.ItemId == item.Id && r.DateReserved != DateTime.MinValue && (date == DateTime.MinValue || r.DateReserved < date))
                    date = r.DateReserved;
            item.DatePosted = date == DateTime.MinValue ? DateTime.Now : date;
            changed = true;
        }
        if (changed) SaveItems();

        bool reqChanged = false;
        foreach (Request r in Requests)
        {
            if (r.DatePosted != DateTime.MinValue) continue;
            r.DatePosted = DateTime.Now;
            reqChanged = true;
        }
        if (reqChanged) SaveRequests();
    }

    // My posted items: listings that are not complete first, then completed ones.
    public List<Item> MyItemsOrdered()
    {
        List<Item> open = new List<Item>();
        List<Item> done = new List<Item>();
        foreach (Item i in MyItems())
            if (IsListingCompleted(i)) done.Add(i); else open.Add(i);
        open.AddRange(done);
        return open;
    }

    void SaveStudents() { storage.SaveStudents(Students); }
    void SaveItems() { storage.SaveItems(Items); }
    void SaveReservations() { storage.SaveReservations(Reservations); }
    void SaveFeedback() { storage.SaveFeedback(FeedbackEntries); }
    void SaveNotifications() { storage.SaveNotifications(Notifications); }
    void SaveRequests() { storage.SaveRequests(Requests); }

    List<string> DefaultMeetupSpots()
    {
        List<string> spots = new List<string>();
        spots.Add("RTL Building");
        spots.Add("NGE Building");
        spots.Add("Academic Building");
        spots.Add("Junior High School Building");
        spots.Add("GLE Building");
        spots.Add("SAL Building");
        spots.Add("Elementary School Building");
        spots.Add("Allied Building");
        spots.Add("Espasyo");
        spots.Add("Learning Space");
        spots.Add("College Library");
        spots.Add("Senior High School Library");
        spots.Add("CIT-U Gymnasium");
        spots.Add("Covered Court");
        return spots;
    }

    string MakeSalt()
    {
        byte[] bytes = new byte[16];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes);
    }

    string HashPin(string salt, string pin)
    {
        byte[] saltBytes = Convert.FromBase64String(salt);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(pin, saltBytes, Pbkdf2Iterations, HashAlgorithmName.SHA256, 32);
        return HashPrefix + Convert.ToBase64String(hash);
    }

    // Legacy format: SHA-256(salt + pin). Still accepted, then upgraded on login.
    string LegacyHashPin(string salt, string pin)
    {
        byte[] data = Encoding.UTF8.GetBytes(salt + pin);
        byte[] hash = SHA256.HashData(data);
        return Convert.ToBase64String(hash);
    }

    void HashPlainPins()
    {
        bool changed = false;
        foreach (Student s in Students)
        {
            if (s.PinSalt == "")
            {
                string plainPin = s.PinHash;
                s.PinSalt = MakeSalt();
                s.PinHash = HashPin(s.PinSalt, plainPin);
                changed = true;
            }
        }
        if (changed) SaveStudents();
    }

    void SetPin(Student s, string newPin)
    {
        s.PinSalt = MakeSalt();
        s.PinHash = HashPin(s.PinSalt, newPin);
    }

    bool PinMatches(Student s, string pin)
    {
        if (s.PinHash.StartsWith(HashPrefix))
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(HashPin(s.PinSalt, pin)), Encoding.UTF8.GetBytes(s.PinHash));

        if (LegacyHashPin(s.PinSalt, pin) != s.PinHash) return false;
        SetPin(s, pin); // upgrade old hash to PBKDF2
        SaveStudents();
        return true;
    }

    string CheckPinFormat(string pin)
    {
        if (pin.Length < 4 || pin.Length > 6) return "PIN must be 4 to 6 digits.";
        foreach (char c in pin)
            if (!char.IsDigit(c)) return "PIN must contain digits only.";
        return "";
    }

    bool TitleHasLetter(string title)
    {
        if (string.IsNullOrEmpty(title)) return false;
        foreach (char character in title)
            if (char.IsLetter(character)) return true;
        return false;
    }

    public bool Login(string id, string pin)
    {
        if (id.ToLower() == AdminId && pin == AdminPin)
        {
            IsAdmin = true;
            return true;
        }

        foreach (Student s in Students)
        {
            if (s.Id == id && PinMatches(s, pin))
            {
                CurrentUser = s;
                return true;
            }
        }
        return false;
    }

    public void Logout()
    {
        CurrentUser = null;
        IsAdmin = false;
    }

    public string ChangePin(string newPin, string confirmPin)
    {
        if (CurrentUser == null) return "Not logged in.";
        string problem = CheckPinFormat(newPin);
        if (problem != "") return problem;
        if (newPin != confirmPin) return "The two PINs do not match.";

        SetPin(CurrentUser, newPin);
        CurrentUser.MustChangePin = false;
        SaveStudents();
        return "";
    }

    public Student FindStudent(string id)
    {
        foreach (Student s in Students)
            if (s.Id == id) return s;
        return null;
    }

    public Item FindItem(int id)
    {
        foreach (Item i in Items)
            if (i.Id == id) return i;
        return null;
    }

    public Reservation FindReservation(int id)
    {
        foreach (Reservation r in Reservations)
            if (r.Id == id) return r;
        return null;
    }

    public Request FindRequest(int id)
    {
        foreach (Request r in Requests)
            if (r.Id == id) return r;
        return null;
    }

    public int ActiveCount(Item item)
    {
        int count = 0;
        foreach (Reservation r in Reservations)
            if (r.ItemId == item.Id && r.Status == "Active") count++;
        return count;
    }

    public int SlotsLeft(Item item)
    {
        int active = ActiveCount(item);
        int byLimit = item.ReserveLimit - active;
        int byQuantity = item.Quantity - active;
        int slots = Math.Min(byLimit, byQuantity);
        if (slots < 0) slots = 0;
        return slots;
    }

    string Normalize(string text)
    {
        string result = "";
        foreach (char c in text.ToLower())
            if (char.IsLetterOrDigit(c)) result += c;
        return result;
    }

    public bool IsProhibited(string name, string category)
    {
        string n = Normalize(name);
        string c = Normalize(category);
        foreach (string word in Prohibited)
        {
            string w = Normalize(word);
            if (w == "") continue;
            if (n.Contains(w) || c.Contains(w)) return true;
        }
        return false;
    }

    public string AddProhibited(string word)
    {
        word = (word ?? "").Trim();
        if (word == "") return "Word cannot be empty.";
        if (Normalize(word) == "") return "Word must contain at least one letter or digit.";
        foreach (string w in Prohibited)
            if (Normalize(w) == Normalize(word)) return "That word is already on the list.";
        Prohibited.Add(word);
        storage.SaveProhibited(Prohibited);
        return "";
    }

    public string EditProhibited(int index, string newWord)
    {
        if (index < 0 || index >= Prohibited.Count) return "No such entry.";
        newWord = (newWord ?? "").Trim();
        if (newWord == "") return "Word cannot be empty.";
        string normalizedNew = Normalize(newWord);
        if (normalizedNew == "") return "Word must contain at least one letter or digit.";
        for (int i = 0; i < Prohibited.Count; i++)
            if (i != index && Normalize(Prohibited[i]) == normalizedNew)
                return "That word is already on the list.";
        Prohibited[index] = newWord;
        storage.SaveProhibited(Prohibited);
        return "";
    }

    public string RemoveProhibited(int index)
    {
        if (index < 0 || index >= Prohibited.Count) return "No such entry.";
        Prohibited.RemoveAt(index);
        storage.SaveProhibited(Prohibited);
        return "";
    }

    bool SpotExists(string spot)
    {
        foreach (string s in MeetupSpots)
            if (s.ToLower() == spot.ToLower()) return true;
        return false;
    }

    public string AddMeetupSpot(string spot)
    {
        spot = (spot ?? "").Trim();
        if (spot == "") return "Spot name cannot be empty.";
        if (spot.ToLower() == "others") return "\"Others\" is already a built-in choice.";
        if (SpotExists(spot)) return "That spot is already on the list.";
        MeetupSpots.Add(spot);
        storage.SaveMeetupSpots(MeetupSpots);
        return "";
    }

    public string EditMeetupSpot(int index, string newName)
    {
        if (index < 0 || index >= MeetupSpots.Count) return "No such spot.";
        newName = (newName ?? "").Trim();
        if (newName == "") return "Spot name cannot be empty.";
        if (newName.ToLower() == "others") return "\"Others\" is already a built-in choice.";
        if (SpotExists(newName) && MeetupSpots[index].ToLower() != newName.ToLower())
            return "That spot is already on the list.";
        MeetupSpots[index] = newName;
        storage.SaveMeetupSpots(MeetupSpots);
        return "";
    }

    public string RemoveMeetupSpot(int index)
    {
        if (index < 0 || index >= MeetupSpots.Count) return "No such spot.";
        MeetupSpots.RemoveAt(index);
        storage.SaveMeetupSpots(MeetupSpots);
        return "";
    }

    public string PostItem(string name, string category, string condition, string description,
                           double price, int quantity, int reserveLimit, string meetupSpot, string meetupDetails,
                           string listingType, string tradeDetails)
    {
        if (name == "") return "Item name is required.";
        if (!TitleHasLetter(name)) return "Item name must contain at least one letter.";
        if (category == "") return "Category is required.";
        if (IsProhibited(name, category))
            return "This item is not allowed to be sold (it is on the prohibited list).";
        if (listingType != "Sell" && listingType != "Donate" && listingType != "Trade") return "Choose Sell, Donate, or Trade.";
        if (listingType == "Sell" && price <= 0) return "The price must be greater than PHP 0.";
        if (listingType != "Sell") price = 0;
        if (listingType == "Trade" && string.IsNullOrWhiteSpace(tradeDetails)) return "Describe what you want in exchange.";
        if (quantity < 1) return "Quantity must be at least 1.";
        if (reserveLimit < 1) return "Reserve limit must be at least 1.";
        if (reserveLimit > quantity) return "Reserve limit cannot be higher than the quantity.";
        if (meetupSpot == "") return "Please choose a meetup spot.";

        Item item = new Item();
        item.Id = NextItemId();
        item.OwnerId = CurrentUser.Id;
        item.DatePosted = DateTime.Now;
        item.ListingType = listingType;
        item.Name = name;
        item.Category = category;
        item.Condition = condition;
        item.Description = description;
        item.Price = price;
        item.Quantity = quantity;
        item.ReserveLimit = reserveLimit;
        item.IsRemoved = false;
        item.MeetupSpot = meetupSpot;
        item.MeetupDetails = meetupDetails;
        item.TradeDetails = tradeDetails;
        Items.Add(item);
        SaveItems();
        return "";
    }

    int NextItemId()
    {
        int max = 0;
        foreach (Item i in Items)
            if (i.Id > max) max = i.Id;
        return max + 1;
    }

    public Item GetMyItem(int id)
    {
        Item item = FindItem(id);
        if (item == null || item.IsRemoved) return null;
        if (CurrentUser == null || item.OwnerId != CurrentUser.Id) return null;
        return item;
    }

    public List<Item> MyItems()
    {
        List<Item> list = new List<Item>();
        foreach (Item i in Items)
            if (!i.IsRemoved && i.ListingType != "Rent" && i.OwnerId == CurrentUser.Id) list.Add(i);
        return list;
    }

    public string EditItem(Item item, string description, double price, int quantity,
                           int reserveLimit, string meetupSpot, string meetupDetails, string tradeDetails)
    {
        if (item.OwnerId != CurrentUser.Id) return "You can only edit your own listings.";
        int active = ActiveCount(item);

        if (item.ListingType == "Sell" && price <= 0) return "Price must be greater than PHP 0.";
        if (item.ListingType != "Sell") price = 0;
        if (item.ListingType == "Trade" && string.IsNullOrWhiteSpace(tradeDetails)) return "Trade details are required.";
        if (price < 0) return "Price cannot be negative.";
        if (quantity < 1) return "Quantity must be at least 1.";
        if (reserveLimit < 1) return "Reserve limit must be at least 1.";
        if (reserveLimit > quantity) return "Reserve limit cannot be higher than the quantity.";
        if (reserveLimit < active)
            return "Reserve limit cannot be lower than the current reservations (" + active + ").";
        if (quantity < active)
            return "Quantity cannot be lower than the current reservations (" + active + ").";
        if (meetupSpot == "") return "Please choose a meetup spot.";

        item.Description = description;
        item.Price = price;
        item.Quantity = quantity;
        item.ReserveLimit = reserveLimit;
        item.MeetupSpot = meetupSpot;
        item.MeetupDetails = meetupDetails;
        item.TradeDetails = tradeDetails;
        SaveItems();
        return "";
    }

    public string DeleteMyItem(Item item)
    {
        if (item.OwnerId != CurrentUser.Id) return "You can only delete your own listings.";
        RemoveItemAndCancel(item);
        return "";
    }

    public string AdminRemoveItem(int id, string reason = "")
    {
        if (!IsAdmin) return "Admin access required.";
        Item item = FindItem(id);
        if (item == null || item.IsRemoved) return "Listing not found.";
        List<string> affectedReservers = RemoveItemAndCancel(item);
        string suffix = string.IsNullOrWhiteSpace(reason) ? "" : " Reason: " + reason.Trim();
        AddNotification(item.OwnerId, "An admin removed your listing \"" + item.Name + "\"." + suffix);
        foreach (string reserverId in affectedReservers)
            AddNotification(reserverId, "Your reservation for \"" + item.Name + "\" was cancelled because an admin removed the listing.");
        return "";
    }

    List<string> RemoveItemAndCancel(Item item)
    {
        item.IsRemoved = true;
        List<string> cancelledReservers = new List<string>();
        foreach (Reservation r in Reservations)
        {
            if (r.ItemId == item.Id && r.Status == "Active")
            {
                r.Status = "Cancelled";
                cancelledReservers.Add(r.ReserverId);
            }
        }
        SaveItems();
        SaveReservations();
        return cancelledReservers;
    }

    public List<Item> Search(string keyword, string category, string condition, double maxPrice, bool freeOnly, string listingType = "")
    {
        List<Item> availableItems = new List<Item>();
        List<Item> fullyReservedItems = new List<Item>();
        foreach (Item i in Items)
        {
            if (i.IsRemoved) continue;
            if (i.ListingType == "Rent") continue;
            if (listingType != "" && i.ListingType != listingType) continue;
            if (i.Quantity <= 0) continue;
            if (!i.MatchesKeyword(keyword)) continue;
            if (category != "" && (i.Category ?? "").IndexOf(category.Trim(), StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (condition != "" && (i.Condition ?? "").IndexOf(condition.Trim(), StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (i.ListingType == "Sell" && maxPrice >= 0 && i.Price > maxPrice) continue;
            if (freeOnly && i.Price > 0) continue;

            if (SlotsLeft(i) > 0) availableItems.Add(i);
            else fullyReservedItems.Add(i);
        }

        Comparison<Item> newestFirst = (left, right) =>
        {
            int dateOrder = right.DatePosted.CompareTo(left.DatePosted);
            return dateOrder != 0 ? dateOrder : right.Id.CompareTo(left.Id);
        };
        availableItems.Sort(newestFirst);
        fullyReservedItems.Sort(newestFirst);

        List<Item> results = new List<Item>();
        results.AddRange(availableItems);
        results.AddRange(fullyReservedItems);
        return results;
    }

    public string Reserve(int itemId)
    {
        Item item = FindItem(itemId);
        if (item == null || item.IsRemoved || item.Quantity <= 0)
            return "That listing is not available.";
        if (item.OwnerId == CurrentUser.Id)
            return "You cannot reserve your own listing.";

        foreach (Reservation r in Reservations)
            if (r.ItemId == itemId && r.ReserverId == CurrentUser.Id && r.Status == "Active")
                return "You already have an active reservation on this listing.";

        if (SlotsLeft(item) <= 0)
            return "This listing is Fully Reserved.";

        Reservation res = new Reservation();
        res.Id = NextReservationId();
        res.ItemId = itemId;
        res.ReserverId = CurrentUser.Id;
        res.Status = "Active";
        res.DateReserved = DateTime.Now;
        res.DateCompleted = DateTime.MinValue;
        Reservations.Add(res);
        SaveReservations();
        AddNotification(item.OwnerId, CurrentUser.Name + " reserved your listing \"" + item.Name + "\".");
        return "";
    }

    int NextReservationId()
    {
        int max = 0;
        foreach (Reservation r in Reservations)
            if (r.Id > max) max = r.Id;
        return max + 1;
    }

    public List<Reservation> MyReservations()
    {
        List<Reservation> list = new List<Reservation>();
        foreach (Reservation r in Reservations)
            if (r.ReserverId == CurrentUser.Id) list.Add(r);
        return list;
    }

    public List<Reservation> ReservationsOnMyItem(Item item)
    {
        List<Reservation> list = new List<Reservation>();
        if (item.OwnerId != CurrentUser.Id) return list;

        foreach (Reservation r in Reservations)
            if (r.ItemId == item.Id && r.Status == "Active") list.Add(r);
        return list;
    }

    public List<Reservation> CompletedReservationsOnMyItem(Item item)
    {
        List<Reservation> list = new List<Reservation>();
        if (item.OwnerId != CurrentUser.Id) return list;

        foreach (Reservation r in Reservations)
            if (r.ItemId == item.Id && r.Status == "Completed") list.Add(r);
        return list;
    }

    public string CancelReservation(int reservationId)
    {
        Reservation r = FindReservation(reservationId);
        if (r == null || r.Status != "Active") return "No active reservation with that number.";

        Item item = FindItem(r.ItemId);
        bool isReserver = (r.ReserverId == CurrentUser.Id);
        bool isOwner = (item != null && item.OwnerId == CurrentUser.Id);
        if (!isReserver && !isOwner) return "You cannot cancel this reservation.";

        r.Status = "Cancelled";
        SaveReservations();
        if (item != null)
        {
            if (isOwner)
                AddNotification(r.ReserverId, CurrentUser.Name + " cancelled your reservation for \"" + item.Name + "\".");
            else
                AddNotification(item.OwnerId, CurrentUser.Name + " cancelled their reservation for \"" + item.Name + "\".");
        }
        return "";
    }

    public string CompleteReservation(int reservationId)
    {
        Reservation r = FindReservation(reservationId);
        if (r == null || r.Status != "Active") return "No active reservation with that number.";

        Item item = FindItem(r.ItemId);
        if (item == null || item.OwnerId != CurrentUser.Id)
            return "Only the owner can complete an exchange.";

        r.Status = "Completed";
        r.DateCompleted = DateTime.Now;
        item.Quantity = item.Quantity - 1;
        SaveReservations();
        SaveItems();
        string doneLabel = item.ListingType == "Donate" ? "Donation completed"
            : item.ListingType == "Trade" ? "Trade completed" : "Sold";
        AddNotification(r.ReserverId, CurrentUser.Name + " marked \"" + item.Name + "\" as " + doneLabel
            + ". You can now leave a rating under My Transactions.");
        return "";
    }

    public string MarkItemCompleted(Item item)
    {
        if (item == null || item.IsRemoved) return "Listing not found.";
        if (CurrentUser == null || item.OwnerId != CurrentUser.Id)
            return "Only the owner can mark this listing as completed.";
        if (item.Quantity <= 0) return "This listing is already completed.";

        item.Quantity = 0;
        foreach (Reservation r in Reservations)
            if (r.ItemId == item.Id && r.Status == "Active") r.Status = "Cancelled";
        SaveItems();
        SaveReservations();
        return "";
    }

    public int AutoReleaseExpired()
    {
        int count = 0;
        foreach (Reservation r in Reservations)
        {
            if (r.Status == "Active" && (DateTime.Now - r.DateReserved).TotalDays > 3)
            {
                r.Status = "Cancelled";
                count++;
            }
        }
        if (count > 0) SaveReservations();
        return count;
    }

    public string PostRequest(string name, string category, double maxBudget, string notes)
    {
        if (name == "") return "Item name is required.";
        if (!TitleHasLetter(name)) return "Item name must contain at least one letter.";
        if (category == "") return "Category is required.";
        if (IsProhibited(name, category))
            return "This item is not allowed to be traded (it is on the prohibited list).";
        if (maxBudget < 0) return "Budget cannot be negative.";

        Request r = new Request();
        r.Id = NextRequestId();
        r.RequesterId = CurrentUser.Id;
        r.Name = name;
        r.Category = category;
        r.MaxBudget = maxBudget;
        r.Notes = notes;
        r.Status = "Open";
        r.IsRemoved = false;
        r.DatePosted = DateTime.Now;
        Requests.Add(r);
        SaveRequests();
        return "";
    }

    int NextRequestId()
    {
        int max = 0;
        foreach (Request r in Requests)
            if (r.Id > max) max = r.Id;
        return max + 1;
    }

    public Request GetMyRequest(int id)
    {
        Request r = FindRequest(id);
        if (r == null || r.IsRemoved) return null;
        if (CurrentUser == null || r.RequesterId != CurrentUser.Id) return null;
        return r;
    }

    public List<Request> MyRequests()
    {
        List<Request> open = new List<Request>();
        List<Request> closed = new List<Request>();
        foreach (Request r in Requests)
            if (!r.IsRemoved && r.RequesterId == CurrentUser.Id)
                (r.Status == "Open" ? open : closed).Add(r);
        open.AddRange(closed);
        return open;
    }

    public string EditRequest(Request r, double maxBudget, string notes)
    {
        if (r.RequesterId != CurrentUser.Id) return "You can only edit your own requests.";
        if (r.Status != "Open") return "A closed request cannot be edited.";
        if (maxBudget < 0) return "Budget cannot be negative.";
        r.MaxBudget = maxBudget;
        r.Notes = notes;
        SaveRequests();
        return "";
    }

    public string CloseRequest(Request r)
    {
        if (r.RequesterId != CurrentUser.Id) return "You can only close your own requests.";
        if (r.Status != "Open") return "This request is already closed.";
        r.Status = "Closed";
        SaveRequests();
        return "";
    }

    public string SendRequestOffer(int requestId, string message)
    {
        if (CurrentUser == null) return "Not logged in.";
        Request r = FindRequest(requestId);
        if (r == null || r.IsRemoved || r.Status != "Open") return "That request is no longer open.";
        if (r.RequesterId == CurrentUser.Id) return "You cannot send an offer to your own request.";
        if (string.IsNullOrWhiteSpace(message)) return "Please enter a message.";

        AddNotification(r.RequesterId,
            CurrentUser.Name + " (" + CurrentUser.Email + ") offered to fulfill your request \"" + r.Name + "\": " + message.Trim());
        return "";
    }

    public List<Request> SearchRequests(string keyword, string category)
    {
        List<Request> results = new List<Request>();
        foreach (Request r in Requests)
        {
            if (r.IsRemoved || r.Status != "Open") continue;
            if (!r.MatchesKeyword(keyword)) continue;
            if (category != "" && !r.Category.ToLower().Contains(category.ToLower())) continue;
            results.Add(r);
        }
        return results;
    }

    public string AdminRemoveRequest(int id, string reason = "")
    {
        if (!IsAdmin) return "Admin access required.";
        Request r = FindRequest(id);
        if (r == null || r.IsRemoved) return "Request not found.";
        r.IsRemoved = true;
        SaveRequests();
        string suffix = string.IsNullOrWhiteSpace(reason) ? "" : " Reason: " + reason.Trim();
        AddNotification(r.RequesterId, "An admin removed your request \"" + r.Name + "\"." + suffix);
        return "";
    }

    bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Contains(" ")) return false;
        int at = email.IndexOf('@');
        return at > 0 && at < email.Length - 1 && email.IndexOf('@', at + 1) < 0;
    }

    public string AddStudent(string id, string name, string course, string email, string tempPin)
    {
        id = (id ?? "").Trim();
        name = (name ?? "").Trim();
        course = (course ?? "").Trim();
        email = (email ?? "").Trim();
        tempPin = (tempPin ?? "").Trim();

        if (id == "" || name == "" || course == "" || email == "") return "All fields are required.";
        if (id.Equals(AdminId, StringComparison.OrdinalIgnoreCase)) return "That ID is reserved.";
        foreach (Student existing in Students)
            if (existing.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
                return "A student with that ID already exists.";
        if (!TitleHasLetter(name) || name.Length < 2 || name.Length > 50)
            return "Name must be 2 to 50 characters and contain at least one letter.";
        if (!IsValidEmail(email)) return "Enter a valid email address (e.g. name@cit.edu).";
        string problem = CheckPinFormat(tempPin);
        if (problem != "") return problem;

        Student s = new Student();
        s.Id = id;
        s.Name = name;
        s.Course = course;
        s.Email = email;
        SetPin(s, tempPin);
        s.MustChangePin = true;
        Students.Add(s);
        SaveStudents();
        return "";
    }

    public string EditStudent(string id, string name, string course, string email)
    {
        Student s = FindStudent(id);
        if (s == null) return "Student not found.";
        name = (name ?? "").Trim();
        course = (course ?? "").Trim();
        email = (email ?? "").Trim();

        if (name == "" || course == "" || email == "") return "All fields are required.";
        if (!TitleHasLetter(name) || name.Length < 2 || name.Length > 50)
            return "Name must be 2 to 50 characters and contain at least one letter.";
        if (!IsValidEmail(email)) return "Enter a valid email address (e.g. name@cit.edu).";
        s.Name = name;
        s.Course = course;
        s.Email = email;
        SaveStudents();
        return "";
    }

    public string ChangeCurrentUserName(string name)
    {
        if (CurrentUser == null) return "Not logged in.";
        if (string.IsNullOrWhiteSpace(name) || name.Length < 2 || name.Length > 50)
            return "Enter a name from 2 to 50 characters.";

        bool hasLetter = false;
        foreach (char character in name)
            if (char.IsLetter(character)) { hasLetter = true; break; }
        if (!hasLetter) return "The name must contain at least one letter.";

        Student savedStudent = FindStudent(CurrentUser.Id);
        if (savedStudent == null) return "Student account not found.";

        savedStudent.Name = name;
        CurrentUser.Name = name;
        SaveStudents();
        return "";
    }

    public string ResetStudentPin(string id, string tempPin)
    {
        Student s = FindStudent(id);
        if (s == null) return "Student not found.";
        string problem = CheckPinFormat(tempPin);
        if (problem != "") return problem;
        SetPin(s, tempPin);
        s.MustChangePin = true;
        SaveStudents();
        return "";
    }

    public string RemoveStudent(string id)
    {
        Student s = FindStudent(id);
        if (s == null) return "Student not found.";

        foreach (Item i in Items)
        {
            if (i.OwnerId == id && !i.IsRemoved)
            {
                List<string> affected = RemoveItemAndCancel(i);
                foreach (string reserverId in affected)
                    if (reserverId != id)
                        AddNotification(reserverId, "Your reservation for \"" + i.Name + "\" was cancelled because the listing is no longer available.");
            }
        }

        foreach (Reservation r in Reservations)
        {
            if (r.ReserverId == id && r.Status == "Active")
            {
                r.Status = "Cancelled";
                Item item = FindItem(r.ItemId);
                if (item != null && !item.IsRemoved && item.OwnerId != id)
                    AddNotification(item.OwnerId, "A reservation on \"" + item.Name + "\" was cancelled because the reserver's account was removed.");
            }
        }

        foreach (Request q in Requests)
        {
            if (q.RequesterId == id && !q.IsRemoved)
            {
                q.Status = "Closed";
                q.IsRemoved = true;
            }
        }

        Students.Remove(s);
        Notifications.RemoveAll(n => n.RecipientId == id);
        SaveStudents();
        SaveReservations();
        SaveRequests();
        SaveNotifications();
        return "";
    }

    public List<Item> AdminListings(string filter = "All", string keyword = "")
    {
        List<Item> active = new List<Item>();
        List<Item> completed = new List<Item>();
        string kw = (keyword ?? "").Trim();

        foreach (Item i in Items)
        {
            if (i.IsRemoved || i.ListingType == "Rent") continue;
            bool done = IsListingCompleted(i);
            if (filter == "Active" && done) continue;
            if (filter == "Completed" && !done) continue;

            if (kw != "")
            {
                Student owner = FindStudent(i.OwnerId);
                bool matchesOwner = (i.OwnerId ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                    || (owner != null && (owner.Name ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!i.MatchesKeyword(kw) && !matchesOwner) continue;
            }

            if (done) completed.Add(i);
            else active.Add(i);
        }

        Comparison<Item> newestFirst = (a, b) =>
        {
            int d = b.DatePosted.CompareTo(a.DatePosted);
            return d != 0 ? d : b.Id.CompareTo(a.Id);
        };
        active.Sort(newestFirst);
        completed.Sort(newestFirst);

        List<Item> result = new List<Item>(active);
        result.AddRange(completed);
        return result;
    }

    public List<Request> AdminRequests(string filter = "All", string keyword = "")
    {
        List<Request> open = new List<Request>();
        List<Request> closed = new List<Request>();
        string kw = (keyword ?? "").Trim();

        foreach (Request r in Requests)
        {
            if (r.IsRemoved) continue;
            bool isOpen = r.Status == "Open";
            if (filter == "Open" && !isOpen) continue;
            if (filter == "Closed" && isOpen) continue;

            if (kw != "")
            {
                Student who = FindStudent(r.RequesterId);
                bool matchesOwner = (r.RequesterId ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                    || (who != null && (who.Name ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!r.MatchesKeyword(kw) && !matchesOwner) continue;
            }

            if (isOpen) open.Add(r);
            else closed.Add(r);
        }

        Comparison<Request> newestFirst = (a, b) =>
        {
            int d = b.DatePosted.CompareTo(a.DatePosted);
            return d != 0 ? d : b.Id.CompareTo(a.Id);
        };
        open.Sort(newestFirst);
        closed.Sort(newestFirst);

        List<Request> result = new List<Request>(open);
        result.AddRange(closed);
        return result;
    }

    public List<Student> AdminStudents(string keyword = "")
    {
        List<Student> result = new List<Student>();
        string kw = (keyword ?? "").Trim();
        foreach (Student s in Students)
        {
            if (kw != "")
            {
                bool match = (s.Id ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                    || (s.Name ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                    || (s.Course ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                    || (s.Email ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!match) continue;
            }
            result.Add(s);
        }
        return result;
    }

    public int ActiveListingsCount()
    {
        int count = 0;
        foreach (Item i in Items)
            if (!i.IsRemoved && i.ListingType != "Rent" && !IsListingCompleted(i)) count++;
        return count;
    }

    public int CompletedListingsCount()
    {
        int count = 0;
        foreach (Item i in Items)
            if (!i.IsRemoved && i.ListingType != "Rent" && IsListingCompleted(i)) count++;
        return count;
    }

    public int OpenRequestsCount()
    {
        int count = 0;
        foreach (Request r in Requests)
            if (!r.IsRemoved && r.Status == "Open") count++;
        return count;
    }

    public int ClosedRequestsCount()
    {
        int count = 0;
        foreach (Request r in Requests)
            if (!r.IsRemoved && r.Status != "Open") count++;
        return count;
    }

    public int ActiveReservationsCount()
    {
        int count = 0;
        foreach (Reservation r in Reservations)
        {
            if (r.Status != "Active") continue;
            Item item = FindItem(r.ItemId);
            if (item != null && !item.IsRemoved && item.ListingType != "Rent") count++;
        }
        return count;
    }

    public int CountListed() { return ActiveListingsCount() + CompletedListingsCount(); }

    // Shared rule for Activity & Charts, My Transactions, and Student Profile so totals always match.
    public bool IsCountedCompletedTransaction(Reservation r, out Item item)
    {
        item = null;
        if (r == null || r.Status != "Completed" || r.DateCompleted == DateTime.MinValue) return false;
        item = FindItem(r.ItemId);
        if (item == null || item.IsRemoved) return false;
        return item.ListingType == "Sell" || item.ListingType == "Donate" || item.ListingType == "Trade";
    }

    public int CompletedTransactionCount(string studentId)
    {
        int count = 0;
        foreach (Reservation r in Reservations)
        {
            Item item;
            if (!IsCountedCompletedTransaction(r, out item)) continue;
            if (r.ReserverId == studentId || item.OwnerId == studentId) count++;
        }
        return count;
    }

    public SortedDictionary<int, int> AnnualCompletedTransactions(string studentId, string role, string listingType)
    {
        SortedDictionary<int, int> counts = new SortedDictionary<int, int>();
        foreach (Reservation r in Reservations)
        {
            Item item;
            if (!IsCountedCompletedTransaction(r, out item)) continue;
            if (item.ListingType != listingType) continue;
            if (studentId != null)
            {
                bool isSeller = item.OwnerId == studentId;
                bool isBuyer = r.ReserverId == studentId;
                if (role == "Seller" && !isSeller) continue;
                if (role == "Buyer" && !isBuyer) continue;
                if (role == "All" && !isSeller && !isBuyer) continue;
            }
            int year = r.DateCompleted.Year;
            if (!counts.ContainsKey(year)) counts[year] = 0;
            counts[year]++;
        }
        return counts;
    }

    public int CompletedCount(Item item)
    {
        int count = 0;
        foreach (Reservation r in Reservations)
            if (r.ItemId == item.Id && r.Status == "Completed") count++;
        return count;
    }

    // One shared definition used by My Posted Items and the bar chart.
    // Completed = no units remaining (either all reservations completed or marked sold/completed by owner).
    public bool IsListingCompleted(Item item)
    {
        return item.Quantity <= 0;
    }

    public string ListingStatus(Item item)
    {
        int done = CompletedCount(item);
        if (IsListingCompleted(item))
        {
            if (done > 0) return "COMPLETED (all " + done + " unit(s) done)";
            return "COMPLETED";
        }
        if (done > 0) return "NOT COMPLETE - " + done + " done, " + item.Quantity + " still available";
        return "NOT COMPLETE - none done yet";
    }

    // state: "All", "Completed" or "Open" (not completed). Removed listings are never counted.
    public SortedDictionary<int, int> AnnualListingsPosted(string studentId, string state = "All")
    {
        SortedDictionary<int, int> counts = new SortedDictionary<int, int>();
        foreach (Item item in Items)
        {
            if (item.ListingType == "Rent" || item.IsRemoved) continue;
            if (studentId != null && item.OwnerId != studentId) continue;
            bool completed = IsListingCompleted(item);
            if (state == "Completed" && !completed) continue;
            if (state == "Open" && completed) continue;

            DateTime postedDate = item.DatePosted;
            if (postedDate == DateTime.MinValue)
            {
                foreach (Reservation reservation in Reservations)
                {
                    if (reservation.ItemId == item.Id && reservation.DateReserved != DateTime.MinValue
                        && (postedDate == DateTime.MinValue || reservation.DateReserved < postedDate))
                        postedDate = reservation.DateReserved;
                }
            }
            if (postedDate == DateTime.MinValue) continue;

            int year = postedDate.Year;
            if (!counts.ContainsKey(year)) counts[year] = 0;
            counts[year]++;
        }
        return counts;
    }

    // status: "All", "Closed" or "Open". Removed requests are never counted.
    public SortedDictionary<int, int> AnnualRequestsPosted(string studentId, string status = "All")
    {
        SortedDictionary<int, int> counts = new SortedDictionary<int, int>();
        foreach (Request r in Requests)
        {
            if (r.IsRemoved) continue;
            if (studentId != null && r.RequesterId != studentId) continue;
            if (status == "Closed" && r.Status != "Closed") continue;
            if (status == "Open" && r.Status != "Open") continue;
            if (r.DatePosted == DateTime.MinValue) continue;
            int year = r.DatePosted.Year;
            if (!counts.ContainsKey(year)) counts[year] = 0;
            counts[year]++;
        }
        return counts;
    }

    public bool HasReviewed(int reservationId, string reviewerId)
    {
        foreach (Feedback f in FeedbackEntries)
            if (f.ReservationId == reservationId && f.ReviewerId == reviewerId) return true;
        return false;
    }

    public List<Reservation> CompletedTransactionsForCurrentUser()
    {
        List<Reservation> result = new List<Reservation>();
        if (CurrentUser == null) return result;
        foreach (Reservation r in Reservations)
        {
            Item item;
            if (!IsCountedCompletedTransaction(r, out item)) continue;
            if (r.ReserverId == CurrentUser.Id || item.OwnerId == CurrentUser.Id) result.Add(r);
        }
        return result;
    }

    public string AddFeedback(int reservationId, int rating, string comment)
    {
        if (rating < 1 || rating > 5) return "Rating must be from 1 to 5 stars.";
        Reservation r = FindReservation(reservationId);
        if (r == null || r.Status != "Completed") return "Feedback is available only for completed transactions.";
        Item item = FindItem(r.ItemId);
        if (item == null) return "The listing for this transaction was not found.";
        string revieweeId;
        if (r.ReserverId == CurrentUser.Id) revieweeId = item.OwnerId;
        else if (item.OwnerId == CurrentUser.Id) revieweeId = r.ReserverId;
        else return "You were not part of this transaction.";
        if (HasReviewed(reservationId, CurrentUser.Id)) return "You already submitted feedback for this transaction.";

        Feedback f = new Feedback();
        f.Id = NextFeedbackId();
        f.ReservationId = reservationId;
        f.ReviewerId = CurrentUser.Id;
        f.RevieweeId = revieweeId;
        f.Rating = rating;
        f.Comment = comment ?? "";
        f.DateSubmitted = DateTime.Now;
        FeedbackEntries.Add(f);
        SaveFeedback();
        AddNotification(revieweeId, CurrentUser.Name + " gave you a " + rating + "-star rating on \"" + item.Name + "\".");
        return "";
    }

    void AddNotification(string recipientId, string message)
    {
        if (string.IsNullOrWhiteSpace(recipientId) || string.IsNullOrWhiteSpace(message)) return;
        Notification n = new Notification();
        n.Id = NextNotificationId();
        n.RecipientId = recipientId;
        n.Message = message;
        n.DateCreated = DateTime.Now;
        n.IsRead = false;
        Notifications.Add(n);
        SaveNotifications();
    }

    int NextNotificationId()
    {
        int max = 0;
        foreach (Notification n in Notifications) if (n.Id > max) max = n.Id;
        return max + 1;
    }

    public List<Notification> MyNotifications()
    {
        List<Notification> list = new List<Notification>();
        if (CurrentUser == null) return list;
        foreach (Notification n in Notifications)
            if (n.RecipientId == CurrentUser.Id) list.Add(n);
        list.Sort((a, b) =>
        {
            int dateOrder = b.DateCreated.CompareTo(a.DateCreated);
            return dateOrder != 0 ? dateOrder : b.Id.CompareTo(a.Id);
        });
        return list;
    }

    public int UnreadNotificationCount()
    {
        if (CurrentUser == null) return 0;
        int count = 0;
        foreach (Notification n in Notifications)
            if (n.RecipientId == CurrentUser.Id && !n.IsRead) count++;
        return count;
    }

    public int ActiveReservationsOnMyItemsCount()
    {
        if (CurrentUser == null) return 0;
        int count = 0;
        foreach (Reservation r in Reservations)
        {
            if (r.Status != "Active") continue;
            Item item = FindItem(r.ItemId);
            if (item != null && !item.IsRemoved && item.OwnerId == CurrentUser.Id) count++;
        }
        return count;
    }

    public void MarkAllNotificationsRead()
    {
        if (CurrentUser == null) return;
        bool changed = false;
        foreach (Notification n in Notifications)
        {
            if (n.RecipientId == CurrentUser.Id && !n.IsRead)
            {
                n.IsRead = true;
                changed = true;
            }
        }
        if (changed) SaveNotifications();
    }

    public void ClearMyNotifications()
    {
        if (CurrentUser == null) return;
        int removed = Notifications.RemoveAll(n => n.RecipientId == CurrentUser.Id);
        if (removed > 0) SaveNotifications();
    }

    int NextFeedbackId()
    {
        int max = 0;
        foreach (Feedback f in FeedbackEntries) if (f.Id > max) max = f.Id;
        return max + 1;
    }

    // studentId null = whole campus. role: "Seller", "Buyer" or "All".
    public double AverageRating(string studentId, string role, out int count)
    {
        int[] stars = RatingCounts(studentId, role);
        int total = 0;
        count = 0;
        for (int s = 1; s <= 5; s++) { total += s * stars[s]; count += stars[s]; }
        return count == 0 ? 0 : (double)total / count;
    }

    // Returns an array where index 1..5 = how many ratings of that many stars.
    public int[] RatingCounts(string studentId, string role)
    {
        int[] stars = new int[6];
        foreach (Feedback f in FeedbackEntries)
        {
            if (studentId != null && f.RevieweeId != studentId) continue;
            if (f.Rating < 1 || f.Rating > 5) continue;
            if (role != "All")
            {
                Reservation r = FindReservation(f.ReservationId);
                Item item = r == null ? null : FindItem(r.ItemId);
                bool sellerReview = item != null && item.OwnerId == f.RevieweeId;
                if ((role == "Seller") != sellerReview) continue;
            }
            stars[f.Rating]++;
        }
        return stars;
    }

    public Feedback FindFeedback(int reservationId, string reviewerId)
    {
        foreach (Feedback f in FeedbackEntries)
            if (f.ReservationId == reservationId && f.ReviewerId == reviewerId) return f;
        return null;
    }

    public List<Item> PublicItems(string studentId)
    {
        List<Item> list = new List<Item>();
        foreach (Item i in Items)
            if (!i.IsRemoved && i.ListingType != "Rent" && i.Quantity > 0 && i.OwnerId == studentId) list.Add(i);
        return list;
    }

    public int CountSold()
    {
        int count = 0;
        foreach (Reservation r in Reservations)
        {
            Item item;
            if (IsCountedCompletedTransaction(r, out item) && item.ListingType == "Sell") count++;
        }
        return count;
    }

    public int CountGivenAway()
    {
        int count = 0;
        foreach (Reservation r in Reservations)
        {
            Item item;
            if (IsCountedCompletedTransaction(r, out item) && item.ListingType == "Donate") count++;
        }
        return count;
    }

    public List<string> TopCategories()
    {
        List<string> names = new List<string>();
        List<int> counts = new List<int>();

        foreach (Reservation r in Reservations)
        {
            if (r.Status == "Cancelled") continue;
            Item item = FindItem(r.ItemId);
            if (item == null || item.IsRemoved || item.ListingType == "Rent") continue;
            string cat = (item.Category ?? "").Trim();
            if (cat == "") continue;

            int position = -1;
            for (int i = 0; i < names.Count; i++)
                if (names[i].Equals(cat, StringComparison.OrdinalIgnoreCase)) { position = i; break; }

            if (position == -1)
            {
                names.Add(cat);
                counts.Add(1);
            }
            else
            {
                counts[position] = counts[position] + 1;
            }
        }

        for (int a = 0; a < counts.Count; a++)
        {
            int biggest = a;
            for (int b = a + 1; b < counts.Count; b++)
                if (counts[b] > counts[biggest]) biggest = b;

            int tempCount = counts[a];
            counts[a] = counts[biggest];
            counts[biggest] = tempCount;

            string tempName = names[a];
            names[a] = names[biggest];
            names[biggest] = tempName;
        }

        List<string> lines = new List<string>();
        for (int i = 0; i < names.Count; i++)
            lines.Add(names[i] + " (" + counts[i] + ")");
        return lines;
    }
}

