using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace LabBd_3
{
    public partial class TableWindow : Window
    {
        private static readonly string connectionString =
            "Data Source=KIRUSHA2022;Initial Catalog=TestDb;User ID=user1;Password=1234;TrustServerCertificate=True;";
        private static readonly List<TableWindow> openWindows = new List<TableWindow>();
        private DataSet dataSet = new DataSet();
        private string tableName;
        private DataTable dataTable;
        private DataTable displayTable;
        private DataTable filteredData;
        private int currentIndex = 0;
        private readonly FilterManager filterManager;
        private readonly Dictionary<string, string> primaryKeyMap = new Dictionary<string, string>
        {
            { "Журнал", "id_записи" },
            { "Владельцы", "id_владельца" },
            { "Сотрудники", "id_сотрудника" },
            { "Модели", "id_модели" },
            { "Транспортные_средства", "id_транспортного_средства" }
        };

        public TableWindow(string tableName)
        {
            InitializeComponent();
            this.tableName = tableName;
            this.Title = $"Таблица {tableName}";
            filterManager = new FilterManager(this);
            filterManager.ConfigureFilters();
            LoadData();

            openWindows.Add(this);
            Closed += (s, e) => openWindows.Remove(this);

            if (tableName == "Журнал")
            {
                ConfigureJournalDataGrid();
                NavigatePanel.Visibility = Visibility.Visible;
                NavigateOwnersButton.Visibility = Visibility.Visible;
                NavigateVehiclesButton.Visibility = Visibility.Visible;
                NavigateEmployeesButton.Visibility = Visibility.Visible;
            }
            else if (tableName == "Транспортные_средства")
            {
                NavigatePanel.Visibility = Visibility.Visible;
                NavigateModelsButton.Visibility = Visibility.Visible;
            }
            else if (tableName == "Владельцы")
            {
                OwnerCountLabel.Visibility = Visibility.Visible;
                OwnerCountTextBox.Visibility = Visibility.Visible;
            }
        }

        private void ConfigureJournalDataGrid()
        {
            dataGrid.AutoGenerateColumns = false;
            dataGrid.Columns.Clear();

            dataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ФИО Владельца",
                Binding = new System.Windows.Data.Binding("OwnerFullName")
            });
            dataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ФИО Сотрудника",
                Binding = new System.Windows.Data.Binding("EmployeeFullName")
            });
            dataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "VIN",
                Binding = new System.Windows.Data.Binding("VIN")
            });
            dataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Дата регистрации",
                Binding = new System.Windows.Data.Binding("Дата_регистрации")
            });
            dataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Количество регистраций",
                Binding = new System.Windows.Data.Binding("RegistrationCount")
            });
        }

        private void ConfigureNonJournalDataGrid()
        {
            dataGrid.AutoGenerateColumns = false;
            dataGrid.Columns.Clear();

            var sourceTable = tableName == "Транспортные_средства" ? displayTable : dataTable;

            foreach (DataColumn col in sourceTable.Columns)
            {
                if (col.ColumnName.StartsWith("id_"))
                    continue;

                dataGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = col.ColumnName,
                    Binding = new System.Windows.Data.Binding(col.ColumnName)
                });
            }
        }

        private void LoadData()
        {
            try
            {
                dataSet.Clear();

                string rawSql = $"SELECT * FROM {tableName}";
                using (SqlConnection con = new SqlConnection(connectionString))
                using (SqlDataAdapter adapter = new SqlDataAdapter(rawSql, con))
                {
                    adapter.Fill(dataSet, tableName);
                }
                dataTable = dataSet.Tables[tableName];

                if (tableName == "Журнал")
                {
                    string displaySql = @"SELECT 
                        j.id_записи,
                        j.id_владельца,
                        j.id_транспортного_средства,
                        j.Дата_регистрации,
                        j.id_сотрудника,
                        o.ФИО AS OwnerFullName,
                        e.ФИО AS EmployeeFullName,
                        v.VIN
                        FROM Журнал j
                        JOIN Владельцы o ON j.id_владельца = o.id_владельца
                        JOIN Транспортные_средства v ON j.id_транспортного_средства = v.id_транспортного_средства
                        LEFT JOIN Сотрудники e ON j.id_сотрудника = e.id_сотрудника";

                    using (SqlConnection con = new SqlConnection(connectionString))
                    using (SqlDataAdapter adapter = new SqlDataAdapter(displaySql, con))
                    {
                        var (conditions, parameters) = filterManager.BuildFilterConditions();
                        if (conditions.Count > 0)
                            adapter.SelectCommand.CommandText += " WHERE " + string.Join(" AND ", conditions);
                        if (parameters.Count > 0)
                            adapter.SelectCommand.Parameters.AddRange(parameters.ToArray());

                        adapter.Fill(dataSet, "DisplayTable");
                    }
                    displayTable = dataSet.Tables["DisplayTable"];

                    // Добавляем вычисляемый столбец RegistrationCount
                    if (!displayTable.Columns.Contains("RegistrationCount"))
                    {
                        displayTable.Columns.Add("RegistrationCount", typeof(int));
                    }

                    // Подсчитываем количество регистраций для каждого id_владельца
                    var registrationCounts = displayTable.AsEnumerable()
                        .GroupBy(row => row.Field<int>("id_владельца"))
                        .ToDictionary(
                            group => group.Key,
                            group => group.Count()
                        );

                    foreach (DataRow row in displayTable.Rows)
                    {
                        int ownerId = row.Field<int>("id_владельца");
                        row["RegistrationCount"] = registrationCounts.ContainsKey(ownerId) ? registrationCounts[ownerId] : 0;
                    }

                    dataGrid.ItemsSource = displayTable.DefaultView;
                    filteredData = displayTable.Copy();
                }
                else if (tableName == "Транспортные_средства")
                {
                    string displaySql = @"SELECT 
                        v.id_транспортного_средства,
                        v.VIN,
                        v.Год_выпуска,
                        v.Цвет,
                        v.Тип_кузова,
                        m.Название_модели
                        FROM Транспортные_средства v
                        JOIN Модели m ON v.id_модели = m.id_модели";

                    using (SqlConnection con = new SqlConnection(connectionString))
                    using (SqlDataAdapter adapter = new SqlDataAdapter(displaySql, con))
                    {
                        var (conditions, parameters) = filterManager.BuildFilterConditions();
                        if (conditions.Count > 0)
                            adapter.SelectCommand.CommandText += " WHERE " + string.Join(" AND ", conditions);
                        if (parameters.Count > 0)
                            adapter.SelectCommand.Parameters.AddRange(parameters.ToArray());

                        adapter.Fill(dataSet, "DisplayTable");
                    }
                    displayTable = dataSet.Tables["DisplayTable"];
                    dataGrid.ItemsSource = displayTable.DefaultView;
                    filteredData = displayTable.Copy();
                }
                else
                {
                    var (conditions, parameters) = filterManager.BuildFilterConditions();
                    if (conditions.Count > 0)
                        rawSql += " WHERE " + string.Join(" AND ", conditions);

                    dataSet.Clear();
                    using (SqlConnection con = new SqlConnection(connectionString))
                    using (SqlDataAdapter adapter = new SqlDataAdapter(rawSql, con))
                    {
                        if (parameters.Count > 0)
                            adapter.SelectCommand.Parameters.AddRange(parameters.ToArray());

                        adapter.Fill(dataSet, tableName);
                    }
                    dataTable = dataSet.Tables[tableName];
                    dataGrid.ItemsSource = dataTable.DefaultView;
                    filteredData = dataTable.Copy();
                }

                if (tableName != "Журнал")
                {
                    ConfigureNonJournalDataGrid();
                }

                if (tableName == "Владельцы")
                    UpdateOwnerCount();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}");
            }
        }

        private void UpdateOwnerCount()
        {
            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    using (SqlCommand cmd = new SqlCommand($"SELECT COUNT(*) FROM {tableName}", con))
                    {
                        int count = (int)cmd.ExecuteScalar();
                        OwnerCountTextBox.Text = count.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при подсчете владельцев: {ex.Message}");
            }
        }

        private void NotifyJournalWindows()
        {
            foreach (var window in openWindows.Where(w => w.tableName == "Журнал"))
            {
                window.filterManager.RefreshJournalComboBoxes();
            }
        }

        private void NavigateToOwners(object sender, RoutedEventArgs e)
        {
            var ownersWindow = new TableWindow("Владельцы");
            ownersWindow.Show();
        }

        private void NavigateToVehicles(object sender, RoutedEventArgs e)
        {
            var vehiclesWindow = new TableWindow("Транспортные_средства");
            vehiclesWindow.Show();
        }

        private void NavigateToEmployees(object sender, RoutedEventArgs e)
        {
            var employeesWindow = new TableWindow("Сотрудники");
            employeesWindow.Show();
        }

        private void NavigateToModels(object sender, RoutedEventArgs e)
        {
            var modelsWindow = new TableWindow("Модели");
            modelsWindow.Show();
        }

        private void ApplyFilter(object sender, RoutedEventArgs e)
        {
            LoadData();
            MessageBox.Show("Фильтр успешно применен. Теперь можно сгенерировать отчет.");
        }

        private void ResetFilter(object sender, RoutedEventArgs e)
        {
            TextBoxText1.Text = string.Empty;
            TextBoxText2.Text = string.Empty;
            DatePickerStart.SelectedDate = null;
            DatePickerEnd.SelectedDate = null;
            TextBoxIntMin.Text = string.Empty;
            TextBoxIntMax.Text = string.Empty;
            ComboBox1.SelectedIndex = -1;
            ComboBox2.SelectedIndex = -1;

            LoadData();
            MessageBox.Show("Фильтры сброшены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OpenReportViewer(object sender, RoutedEventArgs e)
        {
            if (filteredData == null || filteredData.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для отчета! Убедитесь, что данные загружены и применены фильтры, если требуется.");
                return;
            }
            var reportWindow = new ReportWindow(tableName, filteredData);
            reportWindow.Show();
        }

        private void OpenActivityReport(object sender, RoutedEventArgs e)
        {
            if (filteredData == null || filteredData.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для отчета! Убедитесь, что данные загружены и применены фильтры, если требуется.");
                return;
            }
            var reportWindow = new ReportWindow(tableName, filteredData, isActivityReport: true);
            reportWindow.Show();
        }

        private void MoveFirst(object sender, RoutedEventArgs e)
        {
            if (tableName == "Журнал" || tableName == "Транспортные_средства")
            {
                if (displayTable != null && displayTable.Rows.Count > 0)
                {
                    currentIndex = 0;
                    dataGrid.SelectedIndex = currentIndex;
                }
            }
            else
            {
                if (filteredData != null && filteredData.Rows.Count > 0)
                {
                    currentIndex = 0;
                    dataGrid.SelectedIndex = currentIndex;
                }
            }
        }

        private void MovePrevious(object sender, RoutedEventArgs e)
        {
            if (tableName == "Журнал" || tableName == "Транспортные_средства")
            {
                if (displayTable != null && currentIndex > 0)
                {
                    currentIndex--;
                    dataGrid.SelectedIndex = currentIndex;
                }
            }
            else
            {
                if (filteredData != null && currentIndex > 0)
                {
                    currentIndex--;
                    dataGrid.SelectedIndex = currentIndex;
                }
            }
        }

        private void MoveNext(object sender, RoutedEventArgs e)
        {
            if (tableName == "Журнал" || tableName == "Транспортные_средства")
            {
                if (displayTable != null && currentIndex < displayTable.Rows.Count - 1)
                {
                    currentIndex++;
                    dataGrid.SelectedIndex = currentIndex;
                }
            }
            else
            {
                if (filteredData != null && currentIndex < filteredData.Rows.Count - 1)
                {
                    currentIndex++;
                    dataGrid.SelectedIndex = currentIndex;
                }
            }
        }

        private void MoveLast(object sender, RoutedEventArgs e)
        {
            if (tableName == "Журнал" || tableName == "Транспортные_средства")
            {
                if (displayTable != null && displayTable.Rows.Count > 0)
                {
                    currentIndex = displayTable.Rows.Count - 1;
                    dataGrid.SelectedIndex = currentIndex;
                }
            }
            else
            {
                if (filteredData != null && filteredData.Rows.Count > 0)
                {
                    currentIndex = filteredData.Rows.Count - 1;
                    dataGrid.SelectedIndex = currentIndex;
                }
            }
        }

        private void AddRecord(object sender, RoutedEventArgs e)
        {
            var newRow = dataTable.NewRow();
            var dlg = new EditRecordWindow(tableName, newRow, isNew: true)
            {
                Owner = this
            };

            if (dlg.ShowDialog() != true)
                return;

            try
            {
                using (var con = new SqlConnection(connectionString))
                using (var adapter = new SqlDataAdapter($"SELECT * FROM {tableName}", con))
                {
                    if (tableName == "Журнал")
                    {
                        adapter.InsertCommand = new SqlCommand(
                            "INSERT INTO Журнал (id_владельца, id_транспортного_средства, Дата_регистрации, id_сотрудника) " +
                            "VALUES (@id_владельца, @id_транспортного_средства, @Дата_регистрации, @id_сотрудника)", con);

                        adapter.InsertCommand.Parameters.Add("@id_владельца", SqlDbType.Int, 0, "id_владельца");
                        adapter.InsertCommand.Parameters.Add("@id_транспортного_средства", SqlDbType.Int, 0, "id_транспортного_средства");
                        adapter.InsertCommand.Parameters.Add("@Дата_регистрации", SqlDbType.Date, 0, "Дата_регистрации");
                        var empParam = new SqlParameter("@id_сотрудника", SqlDbType.Int, 0, "id_сотрудника") { IsNullable = true };
                        adapter.InsertCommand.Parameters.Add(empParam);

                        adapter.UpdateCommand = new SqlCommand(
                            "UPDATE Журнал SET id_владельца = @id_владельца, id_транспортного_средства = @id_транспортного_средства, " +
                            "Дата_регистрации = @Дата_регистрации, id_сотрудника = @id_сотрудника " +
                            "WHERE id_записи = @Original_id_записи", con);

                        adapter.UpdateCommand.Parameters.Add("@id_владельца", SqlDbType.Int, 0, "id_владельца");
                        adapter.UpdateCommand.Parameters.Add("@id_транспортного_средства", SqlDbType.Int, 0, "id_транспортного_средства");
                        adapter.UpdateCommand.Parameters.Add("@Дата_регистрации", SqlDbType.Date, 0, "Дата_регистрации");
                        var empUpdateParam = new SqlParameter("@id_сотрудника", SqlDbType.Int, 0, "id_сотрудника") { IsNullable = true };
                        adapter.UpdateCommand.Parameters.Add(empUpdateParam);
                        adapter.UpdateCommand.Parameters.Add("@Original_id_записи", SqlDbType.Int, 0, "id_записи").SourceVersion = DataRowVersion.Original;

                        var idColumn = dataTable.Columns.Cast<DataColumn>()
                            .FirstOrDefault(c => c.ColumnName == "id_записи");
                        if (idColumn != null)
                        {
                            idColumn.AutoIncrement = true;
                            idColumn.ReadOnly = true;
                        }
                    }
                    else
                    {
                        var builder = new SqlCommandBuilder(adapter)
                        {
                            ConflictOption = ConflictOption.OverwriteChanges
                        };
                        adapter.InsertCommand = builder.GetInsertCommand();
                        adapter.UpdateCommand = builder.GetUpdateCommand();
                    }

                    adapter.Update(dataTable);
                }

                LoadData();
                MessageBox.Show("Запись успешно добавлена.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                if (tableName == "Владельцы" || tableName == "Транспортные_средства")
                {
                    NotifyJournalWindows();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении записи: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                dataTable.RejectChanges();
            }
        }

        private void EditRecord(object sender, RoutedEventArgs e)
        {
            if (dataGrid.SelectedItems.Count != 1)
            {
                MessageBox.Show("Пожалуйста, выберите одну запись для редактирования.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var rowView = dataGrid.SelectedItem as DataRowView;
            if (rowView == null)
                return;

            string pkColumn = primaryKeyMap[tableName];
            int id = Convert.ToInt32(rowView.Row[pkColumn]);
            var editingRow = dataTable.AsEnumerable()
                .FirstOrDefault(r => r.Field<int>(pkColumn) == id);
            if (editingRow == null)
            {
                MessageBox.Show("Не удалось найти запись для редактирования.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var backup = editingRow.Table.NewRow();
            backup.ItemArray = editingRow.ItemArray.Clone() as object[];

            var dlg = new EditRecordWindow(tableName, editingRow, isNew: false)
            {
                Owner = this
            };

            if (dlg.ShowDialog() != true)
            {
                editingRow.ItemArray = backup.ItemArray;
                return;
            }

            try
            {
                using (var con = new SqlConnection(connectionString))
                using (var adapter = new SqlDataAdapter($"SELECT * FROM {tableName}", con))
                {
                    if (tableName == "Журнал")
                    {
                        adapter.UpdateCommand = new SqlCommand(
                            "UPDATE Журнал SET id_владельца = @id_владельца, id_транспортного_средства = @id_транспортного_средства, " +
                            "Дата_регистрации = @Дата_регистрации, id_сотрудника = @id_сотрудника " +
                            "WHERE id_записи = @Original_id_записи", con);

                        adapter.UpdateCommand.Parameters.Add("@id_владельца", SqlDbType.Int, 0, "id_владельца");
                        adapter.UpdateCommand.Parameters.Add("@id_транспортного_средства", SqlDbType.Int, 0, "id_транспортного_средства");
                        adapter.UpdateCommand.Parameters.Add("@Дата_регистрации", SqlDbType.Date, 0, "Дата_регистрации");
                        var empParam = new SqlParameter("@id_сотрудника", SqlDbType.Int, 0, "id_сотрудника") { IsNullable = true };
                        adapter.UpdateCommand.Parameters.Add(empParam);
                        adapter.UpdateCommand.Parameters.Add("@Original_id_записи", SqlDbType.Int, 0, "id_записи").SourceVersion = DataRowVersion.Original;

                        var idColumn = dataTable.Columns.Cast<DataColumn>()
                            .FirstOrDefault(c => c.ColumnName == "id_записи");
                        if (idColumn != null)
                        {
                            idColumn.ReadOnly = true;
                        }
                    }
                    else
                    {
                        var builder = new SqlCommandBuilder(adapter)
                        {
                            ConflictOption = ConflictOption.OverwriteChanges
                        };
                        adapter.UpdateCommand = builder.GetUpdateCommand();
                    }

                    adapter.Update(dataTable);
                }

                LoadData();
                MessageBox.Show("Изменения успешно сохранены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                if (tableName == "Владельцы" || tableName == "Транспортные_средства")
                {
                    NotifyJournalWindows();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении изменений: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                editingRow.ItemArray = backup.ItemArray;
            }
        }

        private void UpdateDatabase(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    SqlDataAdapter adapter = new SqlDataAdapter($"SELECT * FROM {tableName}", con);
                    SqlCommandBuilder builder = new SqlCommandBuilder(adapter);
                    adapter.Update(dataSet, tableName);
                }
                MessageBox.Show("Данные успешно сохранены!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении данных: {ex.Message}");
            }
        }

        private void SaveChanges(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    SqlDataAdapter adapter = new SqlDataAdapter($"SELECT * FROM {tableName}", con);
                    SqlCommandBuilder builder = new SqlCommandBuilder(adapter);
                    adapter.Update(dataSet, tableName);
                    dataTable.AcceptChanges();
                }
                MessageBox.Show("Данные успешно сохранены!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении данных: {ex.Message}");
            }
        }

        private void DeleteRecord(object sender, RoutedEventArgs e)
        {
            if (dataGrid.SelectedItems.Count != 1)
            {
                MessageBox.Show("Пожалуйста, выберите одну запись для удаления.");
                return;
            }

            var rowView = dataGrid.SelectedItem as DataRowView;
            if (rowView == null)
            {
                MessageBox.Show("Не удалось получить данные выбранной записи.");
                return;
            }

            var result = MessageBox.Show(
                "Вы уверены, что хотите удалить выбранную запись?",
                "Подтвердите удаление",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                DataRow row;
                string pkColumn = primaryKeyMap[tableName];
                int id = Convert.ToInt32(rowView.Row[pkColumn]);
                row = dataTable.AsEnumerable()
                    .FirstOrDefault(r => r.Field<int>(pkColumn) == id);
                if (row == null)
                {
                    MessageBox.Show("Не удалось найти запись для удаления.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                row.Delete();

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    SqlDataAdapter adapter = new SqlDataAdapter($"SELECT * FROM {tableName}", con);
                    SqlCommandBuilder builder = new SqlCommandBuilder(adapter);
                    adapter.Update(dataSet, tableName);
                }

                LoadData();
                MessageBox.Show("Запись успешно удалена.");

                if (tableName == "Владельцы" || tableName == "Транспортные_средства")
                {
                    NotifyJournalWindows();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении записи: {ex.Message}");
            }
        }

        private void CancelChanges(object sender, RoutedEventArgs e)
        {
            if (dataTable != null)
            {
                dataTable.RejectChanges();
                if (tableName == "Журнал" || tableName == "Транспортные_средства")
                {
                    LoadData();
                    if (displayTable.Rows.Count > 0)
                    {
                        currentIndex = Math.Min(currentIndex, displayTable.Rows.Count - 1);
                        dataGrid.SelectedIndex = currentIndex;
                    }
                    else
                    {
                        currentIndex = -1;
                        dataGrid.SelectedIndex = -1;
                    }
                }
                else
                {
                    filteredData = dataTable.Copy();
                    dataGrid.ItemsSource = filteredData.DefaultView;
                    if (filteredData.Rows.Count > 0)
                    {
                        currentIndex = Math.Min(currentIndex, filteredData.Rows.Count - 1);
                        dataGrid.SelectedIndex = currentIndex;
                    }
                    else
                    {
                        currentIndex = -1;
                        dataGrid.SelectedIndex = -1;
                    }
                }
            }
        }

        private void CloseWindow(object sender, RoutedEventArgs e)
        {
            if (dataTable != null && dataTable.GetChanges() != null)
            {
                var result = MessageBox.Show("Сохранить изменения перед выходом?", "Подтверждение",
                                             MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    SaveChanges(null, null);
                    Close();
                }
                else if (result == MessageBoxResult.No)
                {
                    Close();
                }
            }
            else
            {
                Close();
            }
        }

        private void GenerateTextDocument(object sender, RoutedEventArgs e)
        {
            if (dataGrid.SelectedItems.Count != 1)
            {
                MessageBox.Show("Выберите одну запись для создания документа.");
                return;
            }

            DataRowView row = dataGrid.SelectedItem as DataRowView;
            if (row == null)
            {
                MessageBox.Show("Не удалось получить данные записи.");
                return;
            }

            try
            {
                string documentText = "Справка\n\n";
                string modelName = "Не указано";
                switch (tableName)
                {
                    case "Сотрудники":
                        string fullNameEmp = row["ФИО"]?.ToString() ?? "Не указано";
                        string position = row["Должность"]?.ToString() ?? "Не указано";
                        documentText += $"Настоящая справка подтверждает, что {fullNameEmp} работает в нашей компании на должности {position}.";
                        break;
                    case "Владельцы":
                        string fullNameOwn = row["ФИО"]?.ToString() ?? "Не указано";
                        string address = row["Адрес"]?.ToString() ?? "Не указано";
                        string phone = row["Телефон"]?.ToString() ?? "Не указано";
                        documentText += $"Настояшая справка подтверждает, что {fullNameOwn} зарегистрирован по адресу {address}. Контактный телефон: {phone}.";
                        break;
                    case "Модели":
                        modelName = row["Название_модели"]?.ToString() ?? "Не указано";
                        string manufacturer = row["Производитель"]?.ToString() ?? "Не указано";
                        documentText += $"Модель автомобиля: {modelName}, Производитель: {manufacturer}.";
                        break;
                    case "Транспортные_средства":
                        string vin = row["VIN"]?.ToString() ?? "Не указано";
                        string year = row["Год_выпуска"]?.ToString() ?? "Не указано";
                        string color = row["Цвет"]?.ToString() ?? "Не указано";
                        string bodyType = row["Тип_кузова"]?.ToString() ?? "Не указано";
                        modelName = row["Название_модели"]?.ToString() ?? "Не указано";
                        documentText += $"Транспортное средство VIN {vin}, год выпуска {year}, цвет {color}, тип кузова {bodyType}, модель: {modelName}.";
                        break;
                    case "Журнал":
                        string date = row["Дата_регистрации"]?.ToString() ?? "Не указано";
                        documentText += $"Запись в журнале регистраций: дата регистрации {date}.";
                        break;
                    default:
                        MessageBox.Show("Выбранная таблица не поддерживается для генерации справки.");
                        return;
                }

                string fileName = $"Справка_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt";
                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);
                File.WriteAllText(filePath, documentText, System.Text.Encoding.UTF8);

                MessageBox.Show($"Документ успешно сохранен: {filePath}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании документа: {ex.Message}");
            }
        }
    }
}