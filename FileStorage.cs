
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

class FileStorage
{
    readonly string folder;

    public FileStorage()
    {
        folder = FindProjectDataFolder();
        Directory.CreateDirectory(folder);
    }

    static string FindProjectDataFolder()
    {
        string[] startingFolders = { Environment.CurrentDirectory, AppContext.BaseDirectory };
        foreach (string startingFolder in startingFolders)
        {
            DirectoryInfo current = new DirectoryInfo(startingFolder);
            while (current != null)
            {
                if (File.Exists(Path.Combine(current.FullName, "CampusCycle.csproj")))
                    return Path.Combine(current.FullName, "Data");

                current = current.Parent;
            }
        }

        return Path.Combine(AppContext.BaseDirectory, "Data");
    }

    public FileStorage(string customFolder)
    {
        folder = customFolder;
        Directory.CreateDirectory(folder);
    }

    string FilePath(string fileName)
    {
        return Path.Combine(folder, fileName);
    }

    static string Clean(string text)
    {
        if (text == null) return "";
        return text.Replace(",", ";").Replace("\r", " ").Replace("\n", " ");
    }

    List<string> ReadLines(string path)
    {
        List<string> lines = new List<string>();
        if (!File.Exists(path)) return lines;

        foreach (string line in File.ReadAllLines(path))
        {
            if (line.Trim() != "") lines.Add(line);
        }
        return lines;
    }

    public List<Student> LoadStudents()
    {
        List<Student> list = new List<Student>();
        foreach (string line in ReadLines(FilePath("students.csv")))
        {
            string[] p = line.Split(',');
            if (p.Length != 7) continue;

            Student s = new Student();
            s.Id = p[0].Trim();
            s.Name = p[1].Trim();
            s.Course = p[2].Trim();
            s.Email = p[3].Trim();
            s.PinSalt = p[4].Trim();
            s.PinHash = p[5].Trim();
            s.MustChangePin = (p[6].Trim() == "true");
            list.Add(s);
        }
        return list;
    }

    public void SaveStudents(List<Student> students)
    {
        List<string> lines = new List<string>();
        foreach (Student s in students)
        {
            lines.Add(Clean(s.Id) + "," + Clean(s.Name) + "," + Clean(s.Course) + "," + Clean(s.Email) + ","
                + Clean(s.PinSalt) + "," + Clean(s.PinHash) + "," + (s.MustChangePin ? "true" : "false"));
        }
        File.WriteAllLines(FilePath("students.csv"), lines);
    }

    public List<Item> LoadItems()
    {
        List<Item> list = new List<Item>();
        foreach (string line in ReadLines(FilePath("items.csv")))
        {
            string[] p = line.Split(',');

            if (p.Length < 11 || p.Length > 15) continue;

            try
            {
                Item item = new Item();
                item.Id = int.Parse(p[0]);
                item.OwnerId = p[1];
                item.Name = p[2];
                item.Category = p[3];
                item.Condition = p[4];
                item.Description = p[5];
                item.Price = double.Parse(p[6], CultureInfo.InvariantCulture);
                item.Quantity = int.Parse(p[7]);
                item.ReserveLimit = int.Parse(p[8]);
                item.IsRemoved = (p[9] == "true");
                item.MeetupSpot = p[10];
                item.MeetupDetails = p.Length >= 12 ? p[11] : "";
                item.ListingType = p.Length >= 13 ? p[12] : (item.Price == 0 ? "Donate" : "Sell");
                item.TradeDetails = p.Length >= 14 ? p[13] : "";
                if (p.Length >= 15 && DateTime.TryParseExact(p[14], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime posted))
                    item.DatePosted = posted;
                list.Add(item);
            }
            catch
            {

            }
        }
        return list;
    }

    public void SaveItems(List<Item> items)
    {
        List<string> lines = new List<string>();
        foreach (Item i in items)
        {
            lines.Add(i.Id + "," + Clean(i.OwnerId) + "," + Clean(i.Name) + "," + Clean(i.Category) + ","
                + Clean(i.Condition) + "," + Clean(i.Description) + ","
                + i.Price.ToString("0.00", CultureInfo.InvariantCulture) + ","
                + i.Quantity + "," + i.ReserveLimit + "," + (i.IsRemoved ? "true" : "false") + ","
                + Clean(i.MeetupSpot) + "," + Clean(i.MeetupDetails) + "," + Clean(i.ListingType) + "," + Clean(i.TradeDetails) + ","
                + (i.DatePosted == DateTime.MinValue ? "" : i.DatePosted.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }
        File.WriteAllLines(FilePath("items.csv"), lines);
    }

    public List<Reservation> LoadReservations()
    {
        List<Reservation> list = new List<Reservation>();
        foreach (string line in ReadLines(FilePath("reservations.csv")))
        {
            string[] p = line.Split(',');
            if (p.Length != 5 && p.Length != 6) continue;

            try
            {
                Reservation r = new Reservation();
                r.Id = int.Parse(p[0]);
                r.ItemId = int.Parse(p[1]);
                r.ReserverId = p[2];
                r.Status = p[3];
                r.DateReserved = DateTime.ParseExact(p[4], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                if (p.Length == 6 && !string.IsNullOrWhiteSpace(p[5]))
                    r.DateCompleted = DateTime.ParseExact(p[5], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                list.Add(r);
            }
            catch
            {

            }
        }
        return list;
    }

    public void SaveReservations(List<Reservation> reservations)
    {
        List<string> lines = new List<string>();
        foreach (Reservation r in reservations)
        {
            lines.Add(r.Id + "," + r.ItemId + "," + Clean(r.ReserverId) + "," + r.Status + ","
                + r.DateReserved.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + ","
                + (r.DateCompleted == DateTime.MinValue ? "" : r.DateCompleted.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)));
        }
        File.WriteAllLines(FilePath("reservations.csv"), lines);
    }

    public List<Feedback> LoadFeedback()
    {
        List<Feedback> list = new List<Feedback>();
        foreach (string line in ReadLines(FilePath("feedback.csv")))
        {
            string[] p = line.Split(',');
            if (p.Length != 7) continue;
            try
            {
                Feedback f = new Feedback();
                f.Id = int.Parse(p[0]);
                f.ReservationId = int.Parse(p[1]);
                f.ReviewerId = p[2];
                f.RevieweeId = p[3];
                f.Rating = int.Parse(p[4]);
                f.Comment = p[5];
                f.DateSubmitted = DateTime.ParseExact(p[6], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                list.Add(f);
            }
            catch { }
        }
        return list;
    }

    public void SaveFeedback(List<Feedback> feedback)
    {
        List<string> lines = new List<string>();
        foreach (Feedback f in feedback)
            lines.Add(f.Id + "," + f.ReservationId + "," + Clean(f.ReviewerId) + "," + Clean(f.RevieweeId) + ","
                + f.Rating + "," + Clean(f.Comment) + "," + f.DateSubmitted.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        File.WriteAllLines(FilePath("feedback.csv"), lines);
    }

    public List<Request> LoadRequests()
    {
        List<Request> list = new List<Request>();
        foreach (string line in ReadLines(FilePath("requests.csv")))
        {
            string[] p = line.Split(',');
            if (p.Length != 8 && p.Length != 9) continue;

            try
            {
                Request r = new Request();
                r.Id = int.Parse(p[0]);
                r.RequesterId = p[1];
                r.Name = p[2];
                r.Category = p[3];
                r.MaxBudget = double.Parse(p[4], CultureInfo.InvariantCulture);
                r.Notes = p[5];
                r.Status = p[6];
                r.IsRemoved = (p[7] == "true");
                if (p.Length >= 9 && DateTime.TryParseExact(p[8], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime posted))
                    r.DatePosted = posted;
                list.Add(r);
            }
            catch
            {

            }
        }
        return list;
    }

    public void SaveRequests(List<Request> requests)
    {
        List<string> lines = new List<string>();
        foreach (Request r in requests)
        {
            lines.Add(r.Id + "," + Clean(r.RequesterId) + "," + Clean(r.Name) + "," + Clean(r.Category) + ","
                + r.MaxBudget.ToString("0.00", CultureInfo.InvariantCulture) + "," + Clean(r.Notes) + ","
                + r.Status + "," + (r.IsRemoved ? "true" : "false") + ","
                + (r.DatePosted == DateTime.MinValue ? "" : r.DatePosted.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }
        File.WriteAllLines(FilePath("requests.csv"), lines);
    }

    public List<string> LoadProhibited()
    {
        return ReadLines(FilePath("prohibited.csv"));
    }

    public void SaveProhibited(List<string> words)
    {
        File.WriteAllLines(FilePath("prohibited.csv"), words);
    }

    public bool MeetupFileExists()
    {
        return File.Exists(FilePath("meetupspots.csv"));
    }

    public List<string> LoadMeetupSpots()
    {
        return ReadLines(FilePath("meetupspots.csv"));
    }

    public void SaveMeetupSpots(List<string> spots)
    {
        File.WriteAllLines(FilePath("meetupspots.csv"), spots);
    }

    public List<Notification> LoadNotifications()
    {
        List<Notification> list = new List<Notification>();
        foreach (string line in ReadLines(FilePath("notifications.csv")))
        {
            string[] p = line.Split(',');
            if (p.Length != 5) continue;
            try
            {
                Notification n = new Notification();
                n.Id = int.Parse(p[0]);
                n.RecipientId = p[1];
                n.Message = p[2];
                n.DateCreated = DateTime.ParseExact(p[3], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                n.IsRead = (p[4] == "true");
                list.Add(n);
            }
            catch { }
        }
        return list;
    }

    public void SaveNotifications(List<Notification> notifications)
    {
        List<string> lines = new List<string>();
        foreach (Notification n in notifications)
        {
            lines.Add(n.Id + "," + Clean(n.RecipientId) + "," + Clean(n.Message) + ","
                + n.DateCreated.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + ","
                + (n.IsRead ? "true" : "false"));
        }
        File.WriteAllLines(FilePath("notifications.csv"), lines);
    }
}
