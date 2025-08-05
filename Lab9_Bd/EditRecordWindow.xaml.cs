using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;

namespace LabBd_3
{
    public partial class EditRecordWindow : Window
    {
        private readonly string connectionString =
            "Data Source=KIRUSHA2022;Initial Catalog=TestDb;User ID=user1;Password=1234;TrustServerCertificate=True;";
        private readonly string tableName;
        private readonly DataRow row;
        private readonly bool isNew;
        private readonly DataTable schemaTable;
        private readonly Dictionary<string, Control> editors = new Dictionary<string, Control>();
        private readonly Dictionary<string, string> primaryKeyMap = new Dictionary<string, string>
        {
            { "Журнал", "id_записи" },
            { "Владельцы", "id_владельца" },
            { "Сотрудники", "id_сотрудника" },
            { "Модели", "id_модели" },
            { "Транспортные_средства", "id_транспортного_средства" }
        };

        public EditRecordWindow(string tableName, DataRow row, bool isNew)
        {
            InitializeComponent();
            this.tableName = tableName;
            this.row = row;
            this.isNew = isNew;
            schemaTable = row.Table;
            Title = isNew ? $"Добавление в {tableName}" : $"Редактирование {tableName}";
            BuildFields();
        }

        private void BuildFields()
        {
            foreach (DataColumn col in schemaTable.Columns)
            {
                // Пропускаем поле, если оно является первичным ключом для текущей таблицы
                if (primaryKeyMap.ContainsKey(tableName) && col.ColumnName == primaryKeyMap[tableName])
                    continue;

                var lbl = new Label { Content = col.ColumnName + ":", Margin = new Thickness(0, 5, 0, 0) };
                FieldsPanel.Children.Add(lbl);

                Control editor = null;

                try
                {
                    if (tableName == "Журнал")
                    {
                        if (col.ColumnName == "id_владельца")
                        {
                            var cb = new ComboBox { Margin = new Thickness(0, 0, 0, 5), IsEnabled = true, MinWidth = 200 };
                            LoadComboBoxData(cb, "Владельцы", "id_владельца", "ФИО", row[col]);
                            lbl.Content = "ФИО владельца:";
                            editor = cb;
                        }
                        else if (col.ColumnName == "id_транспортного_средства")
                        {
                            var cb = new ComboBox { Margin = new Thickness(0, 0, 0, 5), IsEnabled = true, MinWidth = 200 };
                            LoadComboBoxData(cb, "Транспортные_средства", "id_транспортного_средства", "VIN", row[col]);
                            lbl.Content = "VIN транспортного средства:";
                            editor = cb;
                        }
                        else if (col.ColumnName == "id_сотрудника")
                        {
                            var cb = new ComboBox { Margin = new Thickness(0, 0, 0, 5), IsEnabled = true, MinWidth = 200 };
                            LoadComboBoxData(cb, "Сотрудники", "id_сотрудника", "ФИО", row[col], true);
                            lbl.Content = "ФИО сотрудника:";
                            editor = cb;
                        }
                        else if (col.ColumnName == "Дата_регистрации")
                        {
                            var dp = new DatePicker
                            {
                                SelectedDate = row[col] != DBNull.Value ? (DateTime?)row[col] : DateTime.Today,
                                Margin = new Thickness(0, 0, 0, 5),
                                IsEnabled = true
                            };
                            lbl.Content = "Дата регистрации:";
                            editor = dp;
                        }
                    }
                    else if (tableName == "Транспортные_средства" && col.ColumnName == "id_модели")
                    {
                        var cb = new ComboBox { Margin = new Thickness(0, 0, 0, 5), IsEnabled = true, MinWidth = 200 };
                        LoadComboBoxData(cb, "Модели", "id_модели", "Название_модели", row[col]);
                        lbl.Content = "Название модели:";
                        editor = cb;
                    }
                    else if (col.DataType == typeof(DateTime))
                    {
                        var dp = new DatePicker
                        {
                            SelectedDate = row[col] != DBNull.Value ? (DateTime?)row[col] : DateTime.Today,
                            Margin = new Thickness(0, 0, 0, 5),
                            IsEnabled = true
                        };
                        editor = dp;
                    }
                    else
                    {
                        var tb = new TextBox
                        {
                            Text = row[col]?.ToString() ?? "",
                            Margin = new Thickness(0, 0, 0, 5),
                            IsEnabled = true
                        };
                        editor = tb;
                    }

                    if (editor == null)
                    {
                        editor = new TextBox
                        {
                            Text = row[col]?.ToString() ?? "",
                            Margin = new Thickness(0, 0, 0, 5),
                            IsEnabled = true
                        };
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при создании поля для {col.ColumnName}: {ex.Message}");
                    editor = new TextBox
                    {
                        Text = row[col]?.ToString() ?? "",
                        Margin = new Thickness(0, 0, 0, 5),
                        IsEnabled = true
                    };
                }

                editors[col.ColumnName] = editor;
                FieldsPanel.Children.Add(editor);
            }
        }

        private void LoadComboBoxData(ComboBox comboBox, string table, string idColumn, string displayColumn, object selectedValue, bool allowNull = false)
        {
            try
            {
                using (var con = new SqlConnection(connectionString))
                {
                    con.Open();
                    var cmd = new SqlCommand($"SELECT {idColumn}, {displayColumn} FROM {table}", con);
                    var adapter = new SqlDataAdapter(cmd);
                    var dt = new DataTable();
                    adapter.Fill(dt);

                    if (allowNull)
                    {
                        var nullRow = dt.NewRow();
                        nullRow[idColumn] = DBNull.Value;
                        nullRow[displayColumn] = "(Нет)";
                        dt.Rows.InsertAt(nullRow, 0);
                    }

                    comboBox.DisplayMemberPath = displayColumn;
                    comboBox.SelectedValuePath = idColumn;
                    comboBox.ItemsSource = dt.DefaultView;

                    if (selectedValue != null && selectedValue != DBNull.Value)
                    {
                        comboBox.SelectedValue = selectedValue;
                    }
                    else if (allowNull)
                    {
                        comboBox.SelectedIndex = 0; // Выбираем "(Нет)"
                    }
                    else
                    {
                        comboBox.SelectedIndex = -1;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных для выпадающего списка {table}: {ex.Message}");
                comboBox.ItemsSource = null;
                comboBox.SelectedIndex = -1;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                foreach (var kv in editors)
                {
                    var colName = kv.Key;
                    var ctrl = kv.Value;
                    object value = null;

                    if (ctrl is DatePicker dp)
                    {
                        if (dp.SelectedDate.HasValue)
                            value = dp.SelectedDate.Value;
                        else
                            value = DBNull.Value;
                    }
                    else if (ctrl is ComboBox cb)
                    {
                        if (cb.SelectedValue == null && colName != "id_сотрудника")
                            throw new Exception($"Поле {colName} обязательно для заполнения.");
                        value = cb.SelectedValue ?? DBNull.Value;
                    }
                    else if (ctrl is TextBox tb)
                    {
                        var text = tb.Text.Trim();
                        if (string.IsNullOrEmpty(text))
                            value = DBNull.Value;
                        else
                            value = Convert.ChangeType(text, row.Table.Columns[colName].DataType);
                    }

                    row[colName] = value;
                }

                if (isNew)
                    row.Table.Rows.Add(row);

                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}