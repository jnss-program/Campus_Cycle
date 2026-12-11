
class Student
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Course { get; set; }
    public string Email { get; set; }
    public string PinSalt { get; set; }
    public string PinHash { get; set; }
    public bool MustChangePin { get; set; }
}
