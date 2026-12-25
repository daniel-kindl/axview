namespace AxView.Host.Startup;

/// <summary>Runs the main loop of the host, and continues it after an exception that the preview shows.</summary>
/// <remarks>
/// Avalonia 11.0 has no event for an exception of a dispatcher job. Such an exception leaves the main loop, and would stop the host.
/// </remarks>
internal static class HostLoop
{
    /// <summary>Runs the loop to its end.</summary>
    /// <param name="start">Starts the app and runs the main loop. Gives the exit code.</param>
    /// <param name="resume">Runs the main loop of the started app again. Gives the exit code.</param>
    /// <param name="tryHandle">Shows an exception. False when nothing can show it. The exception then stops the host.</param>
    /// <returns>The exit code.</returns>
    public static int Run(Func<int> start, Func<int> resume, Func<Exception, bool> tryHandle)
    {
        Func<int> step = start;
        while (true)
        {
            try
            {
                return step();
            }
            catch (Exception ex)
            {
                if (!tryHandle(ex))
                {
                    throw;
                }

                step = resume;
            }
        }
    }
}
