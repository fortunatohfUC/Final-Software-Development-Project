namespace LocationTracker;

/// <summary>
/// Application entry class. Sets the root page shown when the app launches.
/// </summary>
public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Creates the application's main window. In .NET 10 this replaces the
    /// deprecated <c>MainPage</c> setter as the way to define the root page.
    /// AppShell provides the navigation frame and title bar.
    /// </summary>
    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }
}
