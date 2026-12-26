namespace Ferry.ViewModels;

public class LateViewModel : TicketViewModel
{
    public LateViewModel()
    {
        Title = "20 minutes late";
        Leaves = "19:00";
        Arrives = "19:45";
        Gate = "2";
        Sea = "Choppy";
    }
}
