using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BuildMart.Models;

namespace BuildMart
{
    public partial class ProductsWindow : Window
    {
        private LoginWindow loginWindow;
        private List<Product> allProducts = new List<Product>();
        private bool isReady = false;

        public ProductsWindow(LoginWindow loginWindow)
        {
            InitializeComponent();
            this.loginWindow = loginWindow;

            ImageHelper.ApplyWindowStyle(this, LogoImage);
            UserNameTextBlock.Text = Session.DisplayName;

            FillSortAndFilterLists();
            ConfigureForRole();

            isReady = true;
            LoadProducts();
        }

        private void FillSortAndFilterLists()
        {
            SortComboBox.Items.Add("Без сортировки");
            SortComboBox.Items.Add("Количество на складе ↑");
            SortComboBox.Items.Add("Количество на складе ↓");
            SortComboBox.Items.Add("Цена ↑");
            SortComboBox.Items.Add("Цена ↓");
            SortComboBox.Items.Add("Скидка ↑");
            SortComboBox.Items.Add("Скидка ↓");
            SortComboBox.SelectedIndex = 0;

            ManufacturerComboBox.Items.Add("Все производители");
            ManufacturerComboBox.SelectedIndex = 0;
        }

        private void ConfigureForRole()
        {
            bool canSearch = Session.IsAdmin || Session.IsManager;

            ToolPanel.Visibility = canSearch ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = canSearch ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadProducts()
        {
            try
            {
                allProducts = DataAccess.GetProducts();
                FillManufacturerList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить товары из базы данных.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                allProducts = new List<Product>();
            }

            ApplyFilters();
        }

        private void FillManufacturerList()
        {
            string selected = ManufacturerComboBox.SelectedItem as string;
            bool wasReady = isReady;
            isReady = false;

            ManufacturerComboBox.Items.Clear();
            ManufacturerComboBox.Items.Add("Все производители");

            foreach (LookupItem manufacturer in DataAccess.GetManufacturers())
            {
                ManufacturerComboBox.Items.Add(manufacturer.Name);
            }

            int index = selected == null ? -1 : ManufacturerComboBox.Items.IndexOf(selected);
            ManufacturerComboBox.SelectedIndex = index < 0 ? 0 : index;
            isReady = wasReady;
        }

        private void ApplyFilters()
        {
            if (!isReady)
            {
                return;
            }

            IEnumerable<Product> result = allProducts;

            string[] words = SearchTextBox.Text.Trim().ToLower().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string word in words)
            {
                string currentWord = word;
                result = result.Where(p => GetSearchText(p).Contains(currentWord));
            }

            if (ManufacturerComboBox.SelectedIndex > 0)
            {
                string manufacturerName = ManufacturerComboBox.SelectedItem.ToString();
                result = result.Where(p => p.ManufacturerName == manufacturerName);
            }

            switch (SortComboBox.SelectedIndex)
            {
                case 1:
                    result = result.OrderBy(p => p.StockQuantity);
                    break;
                case 2:
                    result = result.OrderByDescending(p => p.StockQuantity);
                    break;
                case 3:
                    result = result.OrderBy(p => p.Price);
                    break;
                case 4:
                    result = result.OrderByDescending(p => p.Price);
                    break;
                case 5:
                    result = result.OrderBy(p => p.Discount);
                    break;
                case 6:
                    result = result.OrderByDescending(p => p.Discount);
                    break;
            }

            List<Product> shown = result.ToList();
            ProductsListBox.ItemsSource = shown;
            CountTextBlock.Text = "Показано товаров: " + shown.Count + " из " + allProducts.Count;
        }

        private string GetSearchText(Product p)
        {
            return (p.Article + " " + p.ProductName + " " + p.CategoryName + " " + p.Description + " " +
                    p.ManufacturerName + " " + p.SupplierName + " " + p.UnitName).ToLower();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void FilterOrSort_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!Session.IsAdmin)
            {
                return;
            }

            Product selected = ProductsListBox.SelectedItem as Product;

            if (selected == null)
            {
                return;
            }

            OpenEditWindow(selected.ProductId);
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void OpenEditWindow(int? productId)
        {
            ProductEditWindow editWindow = new ProductEditWindow(productId);
            editWindow.Owner = this;

            if (editWindow.ShowDialog() == true)
            {
                LoadProducts();
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Product selected = ProductsListBox.SelectedItem as Product;

            if (selected == null)
            {
                MessageBox.Show("Выберите в списке товар, который нужно удалить.",
                    "Товар не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                if (DataAccess.ProductIsInOrders(selected.ProductId))
                {
                    MessageBox.Show("Товар «" + selected.ProductName + "» присутствует в заказах, поэтому его нельзя удалить. " +
                                    "Сначала удалите или измените заказы с этим товаром.",
                        "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                MessageBoxResult answer = MessageBox.Show(
                    "Удалить товар «" + selected.ProductName + "»? Это действие нельзя отменить.",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (answer != MessageBoxResult.Yes)
                {
                    return;
                }

                DataAccess.DeleteProduct(selected.ProductId);
                ImageHelper.DeletePhoto(selected.Photo);
                LoadProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить товар.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            OrdersWindow ordersWindow = new OrdersWindow();
            ordersWindow.Owner = this;
            ordersWindow.ShowDialog();

            LoadProducts();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            Session.CurrentUser = null;
            loginWindow.Show();
        }
    }
}
