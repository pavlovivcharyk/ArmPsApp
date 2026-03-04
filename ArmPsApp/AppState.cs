namespace ArmPsApp
{
    public class AppState
    {
        public string Login { get; set; } = "";
        public string Role { get; set; } = "";
        public int WorkerId { get; set; } = 0;

        public void Clear()
        {
            Login = "";
            Role = "";
            WorkerId = 0;
        }
    }
}