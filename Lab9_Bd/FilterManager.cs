using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;

namespace LabBd_3
{
    public class FilterManager
    {
        private static readonly string connectionString =
            "Data Source=KIRUSHA2022;Initial Catalog=TestDb;User ID=user1;Password=1234;TrustServerCertificate=True;";
        private readonly TableWindow window;
        private readonly string tableName;

        public FilterManager(TableWindow window)
        {
            this.window = window;
            this.tableName = window.GetType().GetField("tableName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(window) as string;
        }

        public void ConfigureFilters()
        {
            // Hide all filter controls by default
            window.LabelText1.Visibility = Visibility.Collapsed;
            window.TextBoxText1.Visibility = Visibility.Collapsed;
            window.LabelText2.Visibility = Visibility.Collapsed;
            window.TextBoxText2.Visibility = Visibility.Collapsed;
            window.LabelDateStart.Visibility = Visibility.Collapsed;
            window.DatePickerStart.Visibility = Visibility.Collapsed;
            window.LabelDateEnd.Visibility = Visibility.Collapsed;
            window.DatePickerEnd.Visibility = Visibility.Collapsed;
            window.LabelIntMin.Visibility = Visibility.Collapsed;
            window.TextBoxIntMin.Visibility = Visibility.Collapsed;
            window.LabelIntMax.Visibility = Visibility.Collapsed;
            window.TextBoxIntMax.Visibility = Visibility.Collapsed;
            window.LabelCombo1.Visibility = Visibility.Collapsed;
            window.ComboBox1.Visibility = Visibility.Collapsed;
            window.LabelCombo2.Visibility = Visibility.Collapsed;
            window.ComboBox2.Visibility = Visibility.Collapsed;

            switch (tableName)
            {
                case "Владельцы":
                    window.LabelText1.Text = "ФИО:";
                    window.LabelText1.Visibility = Visibility.Visible;
                    window.TextBoxText1.Visibility = Visibility.Visible;
                    window.LabelDateStart.Text = "Дата рождения от:";
                    window.LabelDateStart.Visibility = Visibility.Visible;
                    window.DatePickerStart.Visibility = Visibility.Visible;
                    window.LabelDateEnd.Text = "до:";
                    window.LabelDateEnd.Visibility = Visibility.Visible;
                    window.DatePickerEnd.Visibility = Visibility.Visible;
                    break;
                case "Сотрудники":
                    window.LabelText1.Text = "ФИО:";
                    window.LabelText1.Visibility = Visibility.Visible;
                    window.TextBoxText1.Visibility = Visibility.Visible;
                    window.LabelText2.Text = "Должность:";
                    window.LabelText2.Visibility = Visibility.Visible;
                    window.TextBoxText2.Visibility = Visibility.Visible;
                    break;
                case "Модели":
                    window.LabelText1.Text = "Название модели:";
                    window.LabelText1.Visibility = Visibility.Visible;
                    window.TextBoxText1.Visibility = Visibility.Visible;
                    window.LabelText2.Text = "Производитель:";
                    window.LabelText2.Visibility = Visibility.Visible;
                    window.TextBoxText2.Visibility = Visibility.Visible;
                    window.LabelIntMin.Text = "Год начала производства от:";
                    window.LabelIntMin.Visibility = Visibility.Visible;
                    window.TextBoxIntMin.Visibility = Visibility.Visible;
                    window.LabelIntMax.Text = "до:";
                    window.LabelIntMax.Visibility = Visibility.Visible;
                    window.TextBoxIntMax.Visibility = Visibility.Visible;
                    break;
                case "Транспортные_средства":
                    window.LabelText1.Text = "VIN:";
                    window.LabelText1.Visibility = Visibility.Visible;
                    window.TextBoxText1.Visibility = Visibility.Visible;
                    window.LabelText2.Text = "Цвет:";
                    window.LabelText2.Visibility = Visibility.Visible;
                    window.TextBoxText2.Visibility = Visibility.Visible;
                    window.LabelIntMin.Text = "Год выпуска от:";
                    window.LabelIntMin.Visibility = Visibility.Visible;
                    window.TextBoxIntMin.Visibility = Visibility.Visible;
                    window.LabelIntMax.Text = "до:";
                    window.LabelIntMax.Visibility = Visibility.Visible;
                    window.TextBoxIntMax.Visibility = Visibility.Visible;
                    break;
                case "Журнал":
                    window.LabelDateStart.Text = "Дата регистрации от:";
                    window.LabelDateStart.Visibility = Visibility.Visible;
                    window.DatePickerStart.Visibility = Visibility.Visible;
                    window.LabelDateEnd.Text = "до:";
                    window.LabelDateEnd.Visibility = Visibility.Visible;
                    window.DatePickerEnd.Visibility = Visibility.Visible;
                    window.LabelCombo1.Text = "ФИО Владельца:";
                    window.LabelCombo1.Visibility = Visibility.Visible;
                    window.ComboBox1.Visibility = Visibility.Visible;
                    LoadComboBoxData(window.ComboBox1, "Владельцы", "ФИО", "id_владельца");
                    window.LabelCombo2.Text = "VIN ТС:";
                    window.LabelCombo2.Visibility = Visibility.Visible;
                    window.ComboBox2.Visibility = Visibility.Visible;
                    LoadComboBoxData(window.ComboBox2, "Транспортные_средства", "VIN", "id_транспортного_средства");
                    break;
            }
        }

        public void LoadComboBoxData(ComboBox comboBox, string table, string displayMember, string valueMember)
        {
            object selectedValue = comboBox.SelectedValue; // Сохраняем текущий выбор
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string sql = $"SELECT {valueMember}, {displayMember} FROM {table}";
                SqlDataAdapter adapter = new SqlDataAdapter(sql, con);
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                comboBox.DisplayMemberPath = displayMember;
                comboBox.SelectedValuePath = valueMember;
                comboBox.ItemsSource = dt.DefaultView;

                // Восстанавливаем выбор, если он все еще существует
                if (selectedValue != null && dt.AsEnumerable().Any(row => row[valueMember].ToString() == selectedValue.ToString()))
                {
                    comboBox.SelectedValue = selectedValue;
                }
                else
                {
                    comboBox.SelectedIndex = -1;
                }
            }
        }

        public void RefreshJournalComboBoxes()
        {
            if (tableName != "Журнал") return;

            // Обновляем ComboBox1 (ФИО Владельца)
            if (window.ComboBox1.Visibility == Visibility.Visible)
            {
                LoadComboBoxData(window.ComboBox1, "Владельцы", "ФИО", "id_владельца");
            }

            // Обновляем ComboBox2 (VIN ТС)
            if (window.ComboBox2.Visibility == Visibility.Visible)
            {
                LoadComboBoxData(window.ComboBox2, "Транспортные_средства", "VIN", "id_транспортного_средства");
            }
        }

        public (List<string> Conditions, List<SqlParameter> Parameters) BuildFilterConditions()
        {
            List<string> conditions = new List<string>();
            List<SqlParameter> parameters = new List<SqlParameter>();

            switch (tableName)
            {
                case "Владельцы":
                    if (!string.IsNullOrEmpty(window.TextBoxText1.Text))
                    {
                        conditions.Add("ФИО LIKE @Fio");
                        parameters.Add(new SqlParameter("@Fio", $"%{window.TextBoxText1.Text}%"));
                    }
                    if (window.DatePickerStart.SelectedDate.HasValue)
                    {
                        conditions.Add("Дата_рождения >= @DateStart");
                        parameters.Add(new SqlParameter("@DateStart", window.DatePickerStart.SelectedDate.Value));
                    }
                    if (window.DatePickerEnd.SelectedDate.HasValue)
                    {
                        conditions.Add("Дата_рождения <= @DateEnd");
                        parameters.Add(new SqlParameter("@DateEnd", window.DatePickerEnd.SelectedDate.Value));
                    }
                    break;
                case "Сотрудники":
                    if (!string.IsNullOrEmpty(window.TextBoxText1.Text))
                    {
                        conditions.Add("ФИО LIKE @Fio");
                        parameters.Add(new SqlParameter("@Fio", $"%{window.TextBoxText1.Text}%"));
                    }
                    if (!string.IsNullOrEmpty(window.TextBoxText2.Text))
                    {
                        conditions.Add("Должность = @Position");
                        parameters.Add(new SqlParameter("@Position", window.TextBoxText2.Text));
                    }
                    break;
                case "Модели":
                    if (!string.IsNullOrEmpty(window.TextBoxText1.Text))
                    {
                        conditions.Add("Название_модели LIKE @ModelName");
                        parameters.Add(new SqlParameter("@ModelName", $"%{window.TextBoxText1.Text}%"));
                    }
                    if (!string.IsNullOrEmpty(window.TextBoxText2.Text))
                    {
                        conditions.Add("Производитель LIKE @Manufacturer");
                        parameters.Add(new SqlParameter("@Manufacturer", $"%{window.TextBoxText2.Text}%"));
                    }
                    if (!string.IsNullOrEmpty(window.TextBoxIntMin.Text) && int.TryParse(window.TextBoxIntMin.Text, out _))
                    {
                        conditions.Add("Год_начала_производства >= @YearMin");
                        parameters.Add(new SqlParameter("@YearMin", int.Parse(window.TextBoxIntMin.Text)));
                    }
                    if (!string.IsNullOrEmpty(window.TextBoxIntMax.Text) && int.TryParse(window.TextBoxIntMax.Text, out _))
                    {
                        conditions.Add("Год_начала_производства <= @YearMax");
                        parameters.Add(new SqlParameter("@YearMax", int.Parse(window.TextBoxIntMax.Text)));
                    }
                    break;
                case "Транспортные_средства":
                    if (!string.IsNullOrEmpty(window.TextBoxText1.Text))
                    {
                        conditions.Add("v.VIN LIKE @Vin");
                        parameters.Add(new SqlParameter("@Vin", $"%{window.TextBoxText1.Text}%"));
                    }
                    if (!string.IsNullOrEmpty(window.TextBoxText2.Text))
                    {
                        conditions.Add("v.Цвет = @Color");
                        parameters.Add(new SqlParameter("@Color", window.TextBoxText2.Text));
                    }
                    if (!string.IsNullOrEmpty(window.TextBoxIntMin.Text) && int.TryParse(window.TextBoxIntMin.Text, out _))
                    {
                        conditions.Add("v.Год_выпуска >= @YearMin");
                        parameters.Add(new SqlParameter("@YearMin", int.Parse(window.TextBoxIntMin.Text)));
                    }
                    if (!string.IsNullOrEmpty(window.TextBoxIntMax.Text) && int.TryParse(window.TextBoxIntMax.Text, out _))
                    {
                        conditions.Add("v.Год_выпуска <= @YearMax");
                        parameters.Add(new SqlParameter("@YearMax", int.Parse(window.TextBoxIntMax.Text)));
                    }
                    break;
                case "Журнал":
                    if (window.DatePickerStart.SelectedDate.HasValue)
                    {
                        conditions.Add("j.Дата_регистрации >= @DateStart");
                        parameters.Add(new SqlParameter("@DateStart", window.DatePickerStart.SelectedDate.Value));
                    }
                    if (window.DatePickerEnd.SelectedDate.HasValue)
                    {
                        conditions.Add("j.Дата_регистрации <= @DateEnd");
                        parameters.Add(new SqlParameter("@DateEnd", window.DatePickerEnd.SelectedDate.Value));
                    }
                    if (window.ComboBox1.SelectedValue != null)
                    {
                        conditions.Add("j.id_владельца = @OwnerId");
                        parameters.Add(new SqlParameter("@OwnerId", window.ComboBox1.SelectedValue));
                    }
                    if (window.ComboBox2.SelectedValue != null)
                    {
                        conditions.Add("j.id_транспортного_средства = @VehicleId");
                        parameters.Add(new SqlParameter("@VehicleId", window.ComboBox2.SelectedValue));
                    }
                    break;
            }

            return (conditions, parameters);
        }
    }
}