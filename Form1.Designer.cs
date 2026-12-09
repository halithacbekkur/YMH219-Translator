#nullable enable
namespace YMH219_Translator
{
    partial class Form1
    {
        private System.ComponentModel.IContainer? components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
                try { _iptal?.Cancel(); } catch (ObjectDisposedException) { }
                _iptal?.Dispose();
                _iptal = null;
                _servis.Dispose();
                _sesliOkuyucu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
