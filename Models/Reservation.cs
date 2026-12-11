using System;

class Reservation
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public string ReserverId { get; set; }
    public string Status { get; set; }
    public DateTime DateReserved { get; set; }
    public DateTime DateCompleted { get; set; }
}
