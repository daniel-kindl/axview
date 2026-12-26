namespace Ferry.ViewModels;

public class CancelledViewModel : TicketViewModel
{
    public CancelledViewModel()
    {
        Title = "No boat tonight";
        Leaves = "--:--";
        Arrives = "--:--";
        Gate = "-";
        Sea = "Storm";
        Action = "Boarding closed";
        CanBoard = false;
    }
}
