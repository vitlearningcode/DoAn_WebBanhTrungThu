namespace NguyetCat.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        CauHinhMayChu? cauHinh = CauHinhMayChu.TaiCauHinhKhoiDong();
        if (cauHinh is null)
        {
            using var formCauHinh = new CauHinhMayChuForm(cauHinhHienTai: null);
            if (formCauHinh.ShowDialog() != DialogResult.OK || formCauHinh.CauHinhDaLuu is null)
            {
                return;
            }

            cauHinh = formCauHinh.CauHinhDaLuu;
        }

        Application.Run(new MainForm(cauHinh));
    }
}
