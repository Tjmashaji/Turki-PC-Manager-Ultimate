using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;

namespace TurkiPCManagerPro
{
    public partial class MainWindow : Window
    {
        private string LastReportPath = "";

        public MainWindow()
        {
            InitializeComponent();
            Log("تم تشغيل Turki PC Manager Pro.");
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            Log("أنت في لوحة التحكم.");
        }

        private void ScanDevice_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                double totalGb = 0;
                double freeGb = 0;

                foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
                {
                    totalGb += drive.TotalSize / 1024.0 / 1024 / 1024;
                    freeGb += drive.AvailableFreeSpace / 1024.0 / 1024 / 1024;
                }

                double usedPercent = totalGb > 0 ? ((totalGb - freeGb) / totalGb) * 100 : 0;

                HealthValue.Text = usedPercent > 90 ? "انتبه" : "ممتاز";
                StorageValue.Text = $"{usedPercent:F0}% مستخدم";
                PerformanceValue.Text = $"{Environment.ProcessorCount} نواة";
                ReportValue.Text = "تم الفحص بنجاح";

                LastReportPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "Turki_PC_Manager_Report.html"
                );

                File.WriteAllText(LastReportPath, GenerateHtmlReport(totalGb, freeGb, usedPercent), Encoding.UTF8);

                Log("تم فحص الجهاز بنجاح.");
                Log($"إجمالي التخزين: {totalGb:F2} GB");
                Log($"المساحة الفارغة: {freeGb:F2} GB");

                Process.Start(new ProcessStartInfo
                {
                    FileName = LastReportPath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء الفحص:\n" + ex.Message);
            }
        }

        private void OrganizeDesktop_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string targetRoot = Path.Combine(desktop, "سطح المكتب - مرتب");

                Directory.CreateDirectory(targetRoot);

                int moved = 0;

                foreach (var file in Directory.GetFiles(desktop))
                {
                    string ext = Path.GetExtension(file).ToLower();

                    if (ext == ".lnk" || ext == ".url")
                        continue;

                    string folder = GetCategoryFolder(ext);
                    string destinationFolder = Path.Combine(targetRoot, folder);
                    Directory.CreateDirectory(destinationFolder);

                    string fileName = Path.GetFileName(file);
                    string destination = Path.Combine(destinationFolder, fileName);

                    destination = GetSafeFileName(destination);

                    File.Move(file, destination);
                    moved++;
                }

                FilesValue.Text = $"{moved} ملف";
                Log($"تم ترتيب سطح المكتب. عدد الملفات المنقولة: {moved}");
                MessageBox.Show("تم ترتيب ملفات سطح المكتب بدون حذف أي ملف.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء ترتيب سطح المكتب:\n" + ex.Message);
            }
        }

        private void AnalyzeDisks_Click(object sender, RoutedEventArgs e)
        {
            Log("تحليل الأقراص:");

            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
            {
                double total = drive.TotalSize / 1024.0 / 1024 / 1024;
                double free = drive.AvailableFreeSpace / 1024.0 / 1024 / 1024;
                double used = ((total - free) / total) * 100;

                Log($"{drive.Name} الإجمالي: {total:F2} GB | الفارغ: {free:F2} GB | الاستخدام: {used:F0}%");
            }
        }

        private void CheckCleanup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string temp = Path.GetTempPath();
                long size = GetDirectorySize(temp);
                double gb = size / 1024.0 / 1024 / 1024;

                CleanupValue.Text = $"{gb:F2} GB";
                Log($"ملفات TEMP القابلة للفحص: {gb:F2} GB");
                Log("ملاحظة: لم يتم حذف أي ملف. هذا فحص فقط.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء فحص التنظيف:\n" + ex.Message);
            }
        }

        private void OpenReport_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(LastReportPath) && File.Exists(LastReportPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = LastReportPath,
                    UseShellExecute = true
                });
            }
            else
            {
                MessageBox.Show("لا يوجد تقرير بعد. اضغط فحص الجهاز أولاً.");
            }
        }

        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Turki PC Manager Pro\nنسخة أولية آمنة\nلا تحذف الملفات تلقائياً.",
                "عن البرنامج"
            );
        }

        private string GetCategoryFolder(string ext)
        {
            return ext switch
            {
                ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" or ".bmp" => "الصور",
                ".mp4" or ".mov" or ".avi" or ".mkv" or ".wmv" => "الفيديوهات",
                ".mp3" or ".wav" or ".m4a" or ".aac" => "الصوتيات",
                ".pdf" => "PDF",
                ".doc" or ".docx" => "Word",
                ".xls" or ".xlsx" or ".csv" => "Excel",
                ".ppt" or ".pptx" => "PowerPoint",
                ".zip" or ".rar" or ".7z" => "الملفات المضغوطة",
                ".exe" or ".msi" => "البرامج",
                ".txt" or ".md" => "ملفات نصية",
                ".html" or ".css" or ".js" or ".json" or ".cs" or ".xml" => "ملفات برمجة",
                _ => "أخرى"
            };
        }

        private string GetSafeFileName(string path)
        {
            if (!File.Exists(path))
                return path;

            string folder = Path.GetDirectoryName(path)!;
            string name = Path.GetFileNameWithoutExtension(path);
            string ext = Path.GetExtension(path);

            int count = 1;
            string newPath;

            do
            {
                newPath = Path.Combine(folder, $"{name} ({count}){ext}");
                count++;
            }
            while (File.Exists(newPath));

            return newPath;
        }

        private long GetDirectorySize(string folder)
        {
            try
            {
                return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                    .Sum(file =>
                    {
                        try
                        {
                            return new FileInfo(file).Length;
                        }
                        catch
                        {
                            return 0;
                        }
                    });
            }
            catch
            {
                return 0;
            }
        }

        private string GenerateHtmlReport(double totalGb, double freeGb, double usedPercent)
        {
            return $@"
<!DOCTYPE html>
<html lang='ar' dir='rtl'>
<head>
<meta charset='UTF-8'>
<title>Turki PC Manager Pro Report</title>
<style>
body {{
    font-family: 'Segoe UI', Tahoma, Arial;
    background: #0f172a;
    color: white;
    padding: 35px;
}}
h1 {{
    color: #38bdf8;
}}
.card {{
    background: #1e293b;
    border-radius: 18px;
    padding: 25px;
    margin-bottom: 18px;
}}
.value {{
    font-size: 30px;
    color: #4ade80;
    font-weight: bold;
}}
.warning {{
    color: #fbbf24;
    font-weight: bold;
}}
</style>
</head>
<body>

<h1>تقرير فحص الجهاز - Turki PC Manager Pro</h1>

<div class='card'>
<h2>معلومات الجهاز</h2>
<p>اسم الجهاز: <b>{Environment.MachineName}</b></p>
<p>اسم المستخدم: <b>{Environment.UserName}</b></p>
<p>النظام: <b>{Environment.OSVersion}</b></p>
<p>نظام 64-bit: <b>{Environment.Is64BitOperatingSystem}</b></p>
<p>عدد المعالجات: <b>{Environment.ProcessorCount}</b></p>
<p>وقت الفحص: <b>{DateTime.Now}</b></p>
</div>

<div class='card'>
<h2>التخزين</h2>
<p>إجمالي المساحة: <span class='value'>{totalGb:F2} GB</span></p>
<p>المساحة الفارغة: <span class='value'>{freeGb:F2} GB</span></p>
<p>نسبة الاستخدام: <span class='value'>{usedPercent:F0}%</span></p>
</div>

<div class='card'>
<h2>النتيجة</h2>
<p>{(usedPercent > 90 ? "<span class='warning'>التخزين ممتلئ ويحتاج مراجعة.</span>" : "حالة التخزين جيدة.")}</p>
<p>هذه نسخة آمنة. لا يتم حذف أو تعديل أي ملف بدون أمر منك.</p>
</div>

</body>
</html>";
        }

        private void Log(string message)
        {
            LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
            LogBox.ScrollToEnd();
        }
    }
}