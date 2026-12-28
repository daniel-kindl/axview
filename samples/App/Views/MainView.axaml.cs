using System;

using Avalonia.Controls;

namespace Sample.App.Views;

public sealed partial class MainView : UserControl
{
    public MainView()
    {
        // Real apps write to the console too. This text must not get into the output of "axview --mcp".
        Console.WriteLine("Sample: a line of the app");
        InitializeComponent();
    }
}
