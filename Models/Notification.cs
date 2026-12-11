using System;

class Notification
{
    public int Id { get; set; }
    public string RecipientId { get; set; }
    public string Message { get; set; }
    public DateTime DateCreated { get; set; }
    public bool IsRead { get; set; }
}
