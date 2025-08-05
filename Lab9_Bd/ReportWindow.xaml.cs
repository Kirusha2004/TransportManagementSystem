using System;
using System.Data;
using System.Windows;
using System.IO;
using Microsoft.Reporting.WinForms;
using System.Windows.Forms.Integration;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Linq;

namespace LabBd_3
{
    public partial class ReportWindow : Window
    {
        private readonly string tableName;
        private readonly DataTable reportData;
        private readonly bool isActivityReport;

        public ReportWindow(string tableName, DataTable reportData, bool isActivityReport = false)
        {
            InitializeComponent();
            this.tableName = tableName;
            this.reportData = reportData;
            this.isActivityReport = isActivityReport;
            this.Title = isActivityReport ? $"Отчет по деятельности: {tableName}" : $"Отчет по таблице {tableName}";
            LoadReport();
        }

        private void LoadReport()
        {
            try
            {
                if (reportData == null || reportData.Rows.Count == 0)
                {
                    MessageBox.Show(
                        "Нет данных для отчета! Убедитесь, что данные загружены и применены фильтры, если требуется.",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                    return;
                }

                if (tableName == "Журнал")
                {
                    // Проверяем наличие столбца RegistrationCount
                    if (!reportData.Columns.Contains("RegistrationCount"))
                    {
                        MessageBox.Show(
                            "Столбец 'Количество регистраций' отсутствует в данных отчета.",
                            "Ошибка",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error
                        );
                        return;
                    }

                    // Создаем Word-документ для таблицы Журнал
                    GenerateJournalWordReport();
                }
                else
                {
                    // Для остальных таблиц используем ReportViewer и RDLC
                    var reportViewer = new ReportViewer
                    {
                        ProcessingMode = ProcessingMode.Local,
                        Dock = System.Windows.Forms.DockStyle.Fill
                    };

                    string rdlcPath = $"{tableName}Report.rdlc";
                    if (!File.Exists(rdlcPath))
                    {
                        MessageBox.Show(
                            $"RDLC файл для таблицы {tableName} не найден: {rdlcPath}. Убедитесь, что файл существует в папке приложения.",
                            "Ошибка",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error
                        );
                        return;
                    }
                    reportViewer.LocalReport.ReportPath = rdlcPath;

                    reportViewer.LocalReport.DataSources.Clear();
                    string datasetName = $"{tableName}DataSet";
                    reportViewer.LocalReport.DataSources.Add(new ReportDataSource(datasetName, reportData));

                    reportViewer.RefreshReport();
                    windowsFormsHost.Child = reportViewer;

                    ExportToWord(reportViewer);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при загрузке отчета: {ex.Message}\nПодробности: {ex.StackTrace}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void GenerateJournalWordReport()
        {
            try
            {
                // Generate a timestamped filename
                string fileName = isActivityReport
                    ? $"Отчет_Деятельность_Журнал_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.docx"
                    : $"Отчет_Журнал_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.docx";
                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);

                // Create Word document
                using (WordprocessingDocument wordDoc = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document))
                {
                    // Add main document part
                    MainDocumentPart mainPart = wordDoc.AddMainDocumentPart();
                    mainPart.Document = new Document();
                    Body body = mainPart.Document.AppendChild(new Body());

                    // Add title
                    Paragraph titlePara = body.AppendChild(new Paragraph());
                    Run titleRun = titlePara.AppendChild(new Run());
                    titleRun.AppendChild(new Text(isActivityReport ? "Отчет по деятельности: Журнал" : "Отчет по таблице Журнал"));
                    titlePara.ParagraphProperties = new ParagraphProperties(
                        new Justification { Val = JustificationValues.Center },
                        new SpacingBetweenLines { Before = "240", After = "240" }
                    );
                    RunProperties titleRunProps = titleRun.RunProperties = new RunProperties();
                    titleRunProps.Bold = new Bold();
                    titleRunProps.FontSize = new FontSize { Val = "32" };

                    // Add table
                    Table table = body.AppendChild(new Table());

                    // Table properties (borders and alignment)
                    TableProperties tblProps = new TableProperties(
                        new TableBorders(
                            new TopBorder { Val = BorderValues.Single, Size = 6 },
                            new BottomBorder { Val = BorderValues.Single, Size = 6 },
                            new LeftBorder { Val = BorderValues.Single, Size = 6 },
                            new RightBorder { Val = BorderValues.Single, Size = 6 },
                            new InsideHorizontalBorder { Val = BorderValues.Single, Size = 6 },
                            new InsideVerticalBorder { Val = BorderValues.Single, Size = 6 }
                        ),
                        new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct } // 100% width
                    );
                    table.AppendChild(tblProps);

                    // Table headers
                    TableRow headerRow = table.AppendChild(new TableRow());
                    string[] headers = { "ФИО Владельца", "ФИО Сотрудника", "VIN", "Дата регистрации", "Количество регистраций" };
                    foreach (string header in headers)
                    {
                        TableCell cell = headerRow.AppendChild(new TableCell());
                        cell.AppendChild(new Paragraph(new Run(new Text(header))));
                        cell.TableCellProperties = new TableCellProperties(
                            new TableCellWidth { Width = "1000", Type = TableWidthUnitValues.Pct }, // 5 columns
                            new Shading { Fill = "D3D3D3" } // Light gray background
                        );
                        Paragraph para = cell.Elements<Paragraph>().First();
                        para.ParagraphProperties = new ParagraphProperties(
                            new Justification { Val = JustificationValues.Center }
                        );
                        Run run = para.Elements<Run>().First();
                        run.RunProperties = new RunProperties(new Bold());
                    }

                    // Table data
                    foreach (DataRow row in reportData.Rows)
                    {
                        TableRow dataRow = table.AppendChild(new TableRow());
                        string[] values = {
                            row["OwnerFullName"]?.ToString() ?? "Не указано",
                            row["EmployeeFullName"]?.ToString() ?? "Не указано",
                            row["VIN"]?.ToString() ?? "Не указано",
                            row["Дата_регистрации"] != DBNull.Value ? Convert.ToDateTime(row["Дата_регистрации"]).ToString("dd.MM.yyyy") : "Не указано",
                            row["RegistrationCount"]?.ToString() ?? "0"
                        };

                        foreach (string value in values)
                        {
                            TableCell cell = dataRow.AppendChild(new TableCell());
                            cell.AppendChild(new Paragraph(new Run(new Text(value))));
                            cell.TableCellProperties = new TableCellProperties(
                                new TableCellWidth { Width = "1000", Type = TableWidthUnitValues.Pct }
                            );
                            Paragraph para = cell.Elements<Paragraph>().First();
                            para.ParagraphProperties = new ParagraphProperties(
                                new Justification { Val = JustificationValues.Left }
                            );
                        }
                    }

                    // Save the document
                    wordDoc.Save();
                }

                // Notify the user
                MessageBox.Show(
                    $"Отчет успешно сохранен на рабочий стол: {filePath}",
                    "Успех",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );

                // Open the file automatically
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при создании отчета в Word: {ex.Message}\nПодробности: {ex.StackTrace}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void ExportToWord(ReportViewer reportViewer)
        {
            try
            {
                Warning[] warnings;
                string[] streamIds;
                string mimeType;
                string encoding;
                string extension;

                byte[] bytes = reportViewer.LocalReport.Render(
                    "WordOpenXML",
                    null,
                    out mimeType,
                    out encoding,
                    out extension,
                    out streamIds,
                    out warnings
                );

                string fileName = isActivityReport
                    ? $"Отчет_Деятельность_{tableName}_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.docx"
                    : $"Отчет_{tableName}_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.docx";

                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);
                File.WriteAllBytes(filePath, bytes);

                MessageBox.Show(
                    $"Отчет успешно сохранен на рабочий стол: {filePath}",
                    "Успех",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при экспорте отчета в Word: {ex.Message}\nПодробности: {ex.StackTrace}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }
    }
}