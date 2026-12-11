using System;

class Feedback
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public string ReviewerId { get; set; }
    public string RevieweeId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; }
    public DateTime DateSubmitted { get; set; }
}
