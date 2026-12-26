namespace Ferry.ViewModels;

public class TicketViewModel
{
    public string Title { get; init; } = "Tonight";
    public string Leaves { get; init; } = "18:40";
    public string Arrives { get; init; } = "19:25";
    public string Gate { get; init; } = "4";
    public string Sea { get; init; } = "Calm";
    public string Action { get; init; } = "Show at the gate";
    public bool CanBoard { get; init; } = true;
}
