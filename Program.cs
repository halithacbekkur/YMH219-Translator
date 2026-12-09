namespace YMH219_Translator;

static class Program
{
    /// <summary>
    /// Uygulamanın giriş noktası.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Yakalanmamış arayüz hatalarında uygulama çökmesin, anlaşılır mesaj gösterilsin.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show($"Beklenmeyen bir hata oluştu:\n\n{e.Exception.Message}", "Hata",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);

        Application.Run(new Form1());
    }
}
