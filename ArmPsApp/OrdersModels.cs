namespace ArmPsApp
{
    public class Customer
    {
        public int CustomerId { get; set; }
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public override string ToString() => $"{CustomerId}: {Name}";
    }

    public class OrderSummary
    {
        public int OrderId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = "";
        public int WorkerId { get; set; }
        public DateTime OrderDate { get; set; }     // MySQL DATE -> DateTime
        public string Status { get; set; } = "";
        public decimal Total { get; set; }
        public bool IsPaid { get; set; }
    }

    public class OrderItemDraft
    {
        public int SoftwareId { get; set; }
        public string SoftwareTitle { get; set; } = "";
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal => Price * Quantity;
    }
}