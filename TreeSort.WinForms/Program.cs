namespace TreeSort.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new Form { Text = "Tree Sort", Width = 1000, Height = 640 });
    }
}
