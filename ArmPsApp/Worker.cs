namespace ArmPsApp
{
    public class Worker
    {
        public int WorkerId { get; set; }
        public string Name { get; set; } = "";
        public string Position { get; set; } = "";
        public string Phone { get; set; } = "";
        public decimal Salary { get; set; }
        public bool IsActive { get; set; } = true;
    }
}