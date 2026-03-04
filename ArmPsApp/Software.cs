namespace ArmPsApp
{
    public class Software
    {
        public int SoftwareId { get; set; }
        public string Title { get; set; } = "";
        public string Category { get; set; } = "";
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string Barcode { get; set; } = "";
    }
}