using Microsoft.Data.Sqlite;
using Megazine.Model;
using Megazine.MVVM;
using System.Collections.ObjectModel;
using System.Windows;
using Microsoft.Win32;

namespace Megazine.ViewModel
{
    internal class MainWindowViewModel : ViewModelBase
    {
        public ObservableCollection<Item> Items { get; set; }

        public RelayCommand AddCommand => new RelayCommand(execute => AddItem());
        public RelayCommand DeleteCommand => new RelayCommand(execute => DeleteItem(), canExecute => SelectedItem != null);
        public RelayCommand SaveCommand => new RelayCommand(execute => Save(), canExecute => CanSave());
        public RelayCommand ClearCommand => new RelayCommand(execute => Clear(), canExecute => CanClear());
        public RelayCommand ReloadCommand => new RelayCommand(execute => LoadItems(true));
        public RelayCommand ChangeDatabaseCommand => new RelayCommand(execute => ChangeDatabase());

        private string _connectionString = "Data Source=inventory.db";

        private void LoadItems(bool withPrompt)
        {
            if (withPrompt)
            {
                MessageBoxResult result = MessageBox.Show("Loading will overwrite current unsaved changes. Do you want to continue?", "Confirm Load", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result != MessageBoxResult.Yes)
                {
                    return;
                }
            }
            Items.Clear();
            using (var connection = new SqliteConnection(_connectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT Name, SerialNumber, Quantity FROM Inventory";
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Items.Add(new Item
                        {
                            Name = reader.GetString(0),
                            SerialNumber = reader.GetString(1),
                            Quantity = reader.GetInt32(2)
                        });
                    }
                }
            }
        }

        public MainWindowViewModel()
        {
            Items = new ObservableCollection<Item>();
            LoadItems(false);
        }

        private Item selectedItem;

        public Item SelectedItem
        {
            get { return selectedItem; }
            set {
                selectedItem = value;
                OnPropertyChanged();
            }
        }

        private void AddItem()
        {
            Items.Add(new Item
            {
                Name = "New Item",
                SerialNumber = "XXXXXX",
                Quantity = 0
            });
        }
        private void DeleteItem()
        {
            MessageBoxResult result = MessageBox.Show("Are you sure you want to delete this item?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                Items.Remove(SelectedItem);
            }
        }

        private void SaveDatabase(bool Overwrite)
        {
            using (var connection = new SqliteConnection(_connectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                if (Overwrite)
                {
                    command.CommandText = @"
                                            DELETE FROM Inventory;
                                            DELETE FROM sqlite_sequence WHERE name='Inventory';
                                            CREATE TABLE IF NOT EXISTS Inventory (
                                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                            Name TEXT NOT NULL,
                                            SerialNumber TEXT NOT NULL,
                                            Quantity INTEGER NOT NULL
                                        )";
                }
                else
                {
                    command.CommandText = @"
                                            CREATE TABLE IF NOT EXISTS Inventory (
                                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                            Name TEXT NOT NULL,
                                            SerialNumber TEXT NOT NULL,
                                            Quantity INTEGER NOT NULL
                                        )";
                }
                command.ExecuteNonQuery();
                command.CommandText = @"
                        INSERT INTO Inventory (Name, SerialNumber, Quantity)
                        VALUES ($name, $serialNumber, $quantity)";
                command.Parameters.Add("$name", SqliteType.Text);
                command.Parameters.Add("$serialNumber", SqliteType.Text);
                command.Parameters.Add("$quantity", SqliteType.Integer);

                foreach (var item in Items)
                {
                    command.Parameters["$name"].Value = item.Name;
                    command.Parameters["$serialNumber"].Value = item.SerialNumber;
                    command.Parameters["$quantity"].Value = item.Quantity;
                    command.ExecuteNonQuery();
                }
                LoadItems(false);
            }
        }

        private void Save()
        {
            MessageBoxResult overwrite = MessageBox.Show("Do you want to overwrite the existing inventory?", "Confirm Save", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (overwrite == MessageBoxResult.Yes)
            {
                SaveDatabase(true);
                MessageBox.Show("Inventory saved successfully.", "Save Successful", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else {
                MessageBoxResult toSave = MessageBox.Show("Do you want to add the new items without overwriting?", "Confirm Save", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (toSave == MessageBoxResult.Yes)
                {
                    SaveDatabase(false);
                    MessageBox.Show("Items saved without overwriting existing inventory.", "Save Successful", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private bool CanSave()
        {
            return Items.Count > 0;
        }

        private void Clear()
        {
            Items.Clear();
        }

        private bool CanClear()
        {
            return Items.Count > 0;
        }

        private void ChangeDatabase()
        {
            OpenFileDialog databasePicker = new OpenFileDialog();
            databasePicker.Filter = "SQLite Database Files (*.db;*.sqlite)|*.db;*.sqlite|All Files (*.*)|*.*";
            databasePicker.ShowDialog();
            if (!string.IsNullOrEmpty(databasePicker.FileName))
            {
                _connectionString = $"Data Source={databasePicker.FileName}";
                LoadItems(false);
            }
        }
    }
}
