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
    public partial class OrdersWindow : Window
    {
        public OrdersWindow()
        {
            InitializeComponent();
            ImageHelper.ApplyWindowStyle(this, null);

            UserNameTextBlock.Text = Session.DisplayName;

            AdminPanel.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                OrdersListBox.ItemsSource = DataAccess.GetOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить заказы из базы данных.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!Session.IsAdmin)
            {
                return;
            }

            Order selected = OrdersListBox.SelectedItem as Order;

            if (selected == null)
            {
                return;
            }

            OpenEditWindow(selected.OrderId);
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void OpenEditWindow(int? orderId)
        {
            OrderEditWindow editWindow = new OrderEditWindow(orderId);
            editWindow.Owner = this;

            if (editWindow.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Order selected = OrdersListBox.SelectedItem as Order;

            if (selected == null)
            {
                MessageBox.Show("Выберите в списке заказ, который нужно удалить.",
                    "Заказ не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                "Удалить заказ №" + selected.OrderId + "? Это действие нельзя отменить.",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                DataAccess.DeleteOrder(selected.OrderId);
                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить заказ.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
