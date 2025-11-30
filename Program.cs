using System;
using System.Collections.Generic;      // <-- needed for List<>, HashSet<>
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

internal enum PagePreset { A4, Letter, Custom }

internal static class Program
{
    private const float PtPerMm = 2.83465f; // 1 mm = 2.83465 pt

    [STAThread]
    private static void Main()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }

    private sealed class MainForm : Form
    {
        private readonly TextBox txtImages;
        private readonly Button btnBrowseImages;
        private readonly TextBox txtOutput;
        private readonly Button btnBrowseOutput;
        private readonly CheckBox chkOnePerImage;
        private readonly ComboBox cmbPage;
        private readonly TextBox txtWmm;
        private readonly TextBox txtHmm;
        private readonly TextBox txtMargin;
        private readonly Button btnConvert;
        private readonly TextBox txtLog;

        public MainForm()
        {
            Text = "Images to PDF Converter";
            Width = 800;
            Height = 600;
            MinimumSize = new System.Drawing.Size(600, 400);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            Padding = new Padding(12);

            // Main layout panel
            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4
            };
            // Define all 4 row styles exactly once
            mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));          // Input group
            mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));          // Page group
            mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));          // Button
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));     // Log expands

            // Input Section
            var inputGroup = new GroupBox
            {
                Text = "Input Settings",
                AutoSize = true,
                Padding = new Padding(8),
                Margin = new Padding(0, 0, 0, 8)
            };

            var inputLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 2,
                AutoSize = true,
                Padding = new Padding(4)
            };
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            // Images folder
            var lblImages = new Label { Text = "Images:", AutoSize = true, Anchor = AnchorStyles.Left };
            txtImages = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, ReadOnly = true };
            btnBrowseImages = new Button { Text = "Browse...", Width = 100, Anchor = AnchorStyles.Right };
            btnBrowseImages.Click += (_, __) =>
            {
                var res = MessageBox.Show(
                    this,
                    "Do you want to select individual image files?\n\nClick 'Yes' for files (multi-select), or 'No' to select a folder.",
                    "Select Files or Folder",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (res == DialogResult.Yes)
                {
                    using var ofd = new OpenFileDialog
                    {
                        Title = "Select image(s)",
                        Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tiff;*.webp|All files|*.*",
                        Multiselect = true,
                        CheckFileExists = true
                    };
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                    {
                        txtImages.Text = string.Join(";", ofd.FileNames);
                    }
                }
                else
                {
                    using var dlg = new FolderBrowserDialog { Description = "Select the folder containing images" };
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                        txtImages.Text = dlg.SelectedPath;
                }
            };

            // Output folder
            var lblOutput = new Label { Text = "Output Folder:", AutoSize = true, Anchor = AnchorStyles.Left };
            txtOutput = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, ReadOnly = true };
            txtOutput.Text = Path.Combine(AppDir(), "output");
            btnBrowseOutput = new Button { Text = "Browse...", Width = 100, Anchor = AnchorStyles.Right };
            btnBrowseOutput.Click += (_, __) =>
            {
                using var dlg = new FolderBrowserDialog { Description = "Select the output folder" };
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    txtOutput.Text = dlg.SelectedPath;
            };

            // One PDF per image
            chkOnePerImage = new CheckBox { Text = "Create one PDF per image", AutoSize = true, Anchor = AnchorStyles.Left };

            inputLayout.Controls.Add(lblImages, 0, 0);
            inputLayout.Controls.Add(txtImages, 1, 0);
            inputLayout.Controls.Add(btnBrowseImages, 2, 0);
            inputLayout.Controls.Add(lblOutput, 0, 1);
            inputLayout.Controls.Add(txtOutput, 1, 1);
            inputLayout.Controls.Add(btnBrowseOutput, 2, 1);
            inputGroup.Controls.Add(inputLayout);

            // Page Settings Section
            var pageGroup = new GroupBox
            {
                Text = "Page Settings",
                AutoSize = true,
                Padding = new Padding(8),
                Margin = new Padding(0, 0, 0, 8)
            };

            var pageLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 7,
                RowCount = 2,
                AutoSize = true,
                Padding = new Padding(4)
            };
            pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var lblPage = new Label { Text = "Page Preset:", AutoSize = true, Anchor = AnchorStyles.Left };
            cmbPage = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120, Anchor = AnchorStyles.Left };
            cmbPage.Items.AddRange(new object[] { "A4", "Letter", "Custom (mm)" });
            cmbPage.SelectedIndex = 0;

            var lblCustom = new Label { Text = "Width (mm):", AutoSize = true, Anchor = AnchorStyles.Left };
            txtWmm = new TextBox { Width = 60, Text = "210", Anchor = AnchorStyles.Left };
            var lblX = new Label { Text = "×", AutoSize = true, Anchor = AnchorStyles.Left };
            txtHmm = new TextBox { Width = 60, Text = "297", Anchor = AnchorStyles.Left };
            var lblMargin = new Label { Text = "Margin (mm):", AutoSize = true, Anchor = AnchorStyles.Left };
            txtMargin = new TextBox { Width = 60, Text = "10", Anchor = AnchorStyles.Left };

            txtWmm.Enabled = false;
            txtHmm.Enabled = false;
            cmbPage.SelectedIndexChanged += (_, __) =>
            {
                bool custom = cmbPage.SelectedIndex == 2;
                txtWmm.Enabled = custom;
                txtHmm.Enabled = custom;
            };

            pageLayout.Controls.Add(lblPage, 0, 0);
            pageLayout.Controls.Add(cmbPage, 1, 0);
            pageLayout.Controls.Add(chkOnePerImage, 2, 0);
            pageLayout.Controls.Add(lblCustom, 0, 1);
            pageLayout.Controls.Add(txtWmm, 1, 1);
            pageLayout.Controls.Add(lblX, 2, 1);
            pageLayout.Controls.Add(txtHmm, 3, 1);
            pageLayout.Controls.Add(lblMargin, 4, 1);
            pageLayout.Controls.Add(txtMargin, 5, 1);
            pageGroup.Controls.Add(pageLayout);

            // Convert Button
            btnConvert = new Button
            {
                Text = "Start Conversion",
                Height = 36,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 8),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold)
            };
            btnConvert.Click += async (_, __) =>
            {
                try
                {
                    btnConvert.Enabled = false;
                    txtLog.Clear();

                    var input = txtImages.Text;
                    var output = txtOutput.Text;

                    if (string.IsNullOrWhiteSpace(output))
                    {
                        output = Path.Combine(AppDir(), "output");
                        Log($"Using default output folder: {output}");
                    }

                    try { Directory.CreateDirectory(output); }
                    catch (Exception ex) { throw new ArgumentException($"Cannot create output folder: {ex.Message}"); }

                    List<string> images;
                    if (!string.IsNullOrWhiteSpace(input) && input.Contains(';'))
                    {
                        var files = input.Split(';').Select(s => s.Trim()).Where(s => s.Length > 0);
                        images = FilterExistingImages(files);
                        if (images.Count == 0)
                            throw new ArgumentException("No valid image files were selected.");
                    }
                    else if (!string.IsNullOrWhiteSpace(input) && File.Exists(input))
                    {
                        images = FilterExistingImages(new[] { input });
                        if (images.Count == 0)
                            throw new ArgumentException("The selected file is not a supported image.");
                    }
                    else if (!string.IsNullOrWhiteSpace(input) && Directory.Exists(input))
                    {
                        images = CollectImages(input, recursive: false);
                        if (images.Count == 0)
                            throw new ArgumentException("No images found in the selected folder.");
                    }
                    else
                    {
                        throw new ArgumentException("Please select image files or a folder.");
                    }

                    PagePreset preset = cmbPage.SelectedIndex switch
                    {
                        0 => PagePreset.A4,
                        1 => PagePreset.Letter,
                        2 => PagePreset.Custom,
                        _ => PagePreset.A4
                    };

                    float wmm = 210f, hmm = 297f;
                    if (preset == PagePreset.Custom)
                    {
                        wmm = ParseFloat(txtWmm.Text, 210f);
                        hmm = ParseFloat(txtHmm.Text, 297f);
                    }
                    float marginMm = ParseFloat(txtMargin.Text, 10f);
                    if (wmm <= 0 || hmm <= 0) throw new ArgumentException("Page dimensions must be positive.");
                    if (marginMm < 0) throw new ArgumentException("Margin must be non-negative.");

                    var (pageWpt, pageHpt) = ResolvePageSize(preset, wmm, hmm);
                    float marginPt = marginMm * PtPerMm;

                    await Task.Run(() =>
                    {
                        if (!chkOnePerImage.Checked)
                        {
                            var outPath = Path.Combine(output, "album.pdf");
                            BeginInvoke(new Action(() => Log($"Writing single PDF: {outPath}")));
                            CreateCombinedPdf(outPath, images, pageWpt, pageHpt, marginPt);
                            BeginInvoke(new Action(() => Log("Done.")));
                        }
                        else
                        {
                            foreach (var img in images)
                            {
                                var stem = Path.GetFileNameWithoutExtension(img);
                                var outPath = Path.Combine(output, $"{stem}.pdf");
                                BeginInvoke(new Action(() => Log($"Writing: {outPath}")));
                                CreateSinglePagePdf(outPath, img, pageWpt, pageHpt, marginPt);
                            }
                            BeginInvoke(new Action(() => Log("Done.")));
                        }
                    });
                }
                catch (Exception ex) { Log($"ERROR: {ex.Message}"); }
                finally { btnConvert.Enabled = true; }
            };

            // Log output
            txtLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                ReadOnly = true,
                Font = new Font("Consolas", 9f)
            };

            // ToolTips
            var toolTip = new ToolTip();
            toolTip.SetToolTip(btnBrowseImages, "Select individual image files or a folder containing images");
            toolTip.SetToolTip(btnBrowseOutput, "Choose where to save the output PDF(s)");
            toolTip.SetToolTip(chkOnePerImage, "Create separate PDFs for each image instead of a single combined PDF");
            toolTip.SetToolTip(cmbPage, "Select page size (A4, Letter, or Custom dimensions)");
            toolTip.SetToolTip(txtWmm, "Page width in millimeters (for Custom preset)");
            toolTip.SetToolTip(txtHmm, "Page height in millimeters (for Custom preset)");
            toolTip.SetToolTip(txtMargin, "Margin size in millimeters");
            toolTip.SetToolTip(btnConvert, "Start converting images to PDF");

            mainPanel.Controls.Add(inputGroup, 0, 0);
            mainPanel.Controls.Add(pageGroup, 0, 1);
            mainPanel.Controls.Add(btnConvert, 0, 2);
            mainPanel.Controls.Add(txtLog, 0, 3);

            Controls.Add(mainPanel);
        }

        private static string AppDir() => AppContext.BaseDirectory;

        private static float ParseFloat(string? s, float fallback) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;

        private void Log(string msg) => txtLog.AppendText(msg + Environment.NewLine);
    }

    private static List<string> CollectImages(string root, bool recursive)
    {
        var exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tiff", ".webp" };

        var files = recursive
            ? Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            : Directory.EnumerateFiles(root, "*.*", SearchOption.TopDirectoryOnly);

        var validImages = new List<string>();
        foreach (var file in files.Where(p => exts.Contains(Path.GetExtension(p))))
        {
            try { using var _ = File.OpenRead(file); validImages.Add(file); }
            catch { /* skip inaccessible file */ }
        }

        return validImages.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static List<string> FilterExistingImages(IEnumerable<string> files)
    {
        var exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tiff", ".webp" };

        return files
            .Where(f => File.Exists(f) && exts.Contains(Path.GetExtension(f)))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static (float Wpt, float Hpt) ResolvePageSize(PagePreset preset, float wmm, float hmm) =>
        preset switch
        {
            PagePreset.A4     => (210f * PtPerMm, 297f * PtPerMm),
            PagePreset.Letter => (215.9f * PtPerMm, 279.4f * PtPerMm),
            PagePreset.Custom => (wmm * PtPerMm, hmm * PtPerMm),
            _ => (210f * PtPerMm, 297f * PtPerMm)
        };

    private static void CreateCombinedPdf(string outputPath, List<string> images, float pageWpt, float pageHpt, float marginPt)
    {
        var doc = Document.Create(container =>
        {
            foreach (var imgPath in images)
            {
                container.Page(page =>
                {
                    page.Size(pageWpt, pageHpt);
                    page.Margin(marginPt);
                    page.Content().Element(el => AddImageFitted(el, imgPath));
                });
            }
        });

        doc.GeneratePdf(outputPath);
    }

    private static void CreateSinglePagePdf(string outputPath, string imagePath, float pageWpt, float pageHpt, float marginPt)
    {
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(pageWpt, pageHpt);
                page.Margin(marginPt);
                page.Content().Element(el => AddImageFitted(el, imagePath));
            });
        });

        doc.GeneratePdf(outputPath);
    }

    private static void AddImageFitted(IContainer container, string imagePath)
    {
        container.AlignCenter().AlignMiddle().Image(imagePath).FitArea();
    }
}
