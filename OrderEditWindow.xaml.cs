using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using ToyStore.Models;

namespace ToyStore
{
    public partial class OrderEditWindow : Window
    {
        private Order order;

        public OrderEditWindow(int? orderId)
        {
            InitializeComponent();
            ImageHelper.ApplyWindowStyle(this, null);

            try
            {
                StatusComboBox.ItemsSource = DataAccess.GetStatuses();
                PickupComboBox.ItemsSource = DataAccess.GetPickupPoints();
                ClientComboBox.ItemsSource = DataAccess.GetClients();

                if (orderId == null)
                {
                    order = new Order();
                    HeaderTextBlock.Text = "Добавление заказа";
                    Title = "ToyStore — Добавление заказа";
                    OrderDatePicker.SelectedDate = DateTime.Today;
                }
                else
                {
                    order = DataAccess.GetOrder(orderId.Value);
                    HeaderTextBlock.Text = "Редактирование заказа №" + order.OrderId;
                    Title = "ToyStore — Редактирование заказа";
                    FillFields();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить данные.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FillFields()
        {
            ArticleTextBox.Text = order.OrderArticle;
            StatusComboBox.SelectedValue = order.StatusId;
            PickupComboBox.SelectedValue = order.PickupPointId;
            ClientComboBox.SelectedValue = order.UserId;
            OrderDatePicker.SelectedDate = order.OrderDate;
            DeliveryDatePicker.SelectedDate = order.DeliveryDate;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            List<OrderLine> lines = ParseArticle(ArticleTextBox.Text);

            if (lines == null)
            {
                return;
            }

            if (StatusComboBox.SelectedValue == null)
            {
                ShowWarning("Выберите статус заказа из списка.");
                return;
            }

            if (PickupComboBox.SelectedValue == null)
            {
                ShowWarning("Выберите адрес пункта выдачи из списка.");
                return;
            }

            if (ClientComboBox.SelectedValue == null)
            {
                ShowWarning("Выберите клиента из списка.");
                return;
            }

            if (OrderDatePicker.SelectedDate == null)
            {
                ShowWarning("Укажите дату заказа.");
                return;
            }

            if (DeliveryDatePicker.SelectedDate == null)
            {
                ShowWarning("Укажите дату выдачи.");
                return;
            }

            if (DeliveryDatePicker.SelectedDate < OrderDatePicker.SelectedDate)
            {
                ShowWarning("Дата выдачи не может быть раньше даты заказа. Исправьте одну из дат.");
                return;
            }

            order.StatusId = (int)StatusComboBox.SelectedValue;
            order.PickupPointId = (int)PickupComboBox.SelectedValue;
            order.UserId = (int)ClientComboBox.SelectedValue;
            order.OrderDate = OrderDatePicker.SelectedDate.Value;
            order.DeliveryDate = DeliveryDatePicker.SelectedDate.Value;

            try
            {
                DataAccess.SaveOrder(order, lines);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить заказ.\n\n" + ex.Message,
                    "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private List<OrderLine> ParseArticle(string text)
        {
            string[] parts = text.Split(new char[] { ',' });

            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = parts[i].Trim();
            }

            if (text.Trim() == "")
            {
                ShowWarning("Введите артикул заказа: артикул товара и количество через запятую, например «А112Т4, 2».");
                return null;
            }

            if (parts.Length % 2 != 0)
            {
                ShowWarning("После каждого артикула должно стоять количество. Например: «А112Т4, 2, G843H5, 1».");
                return null;
            }

            HashSet<string> knownArticles;

            try
            {
                knownArticles = DataAccess.GetAllArticles();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось проверить артикулы в базе данных.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }

            List<OrderLine> lines = new List<OrderLine>();

            for (int i = 0; i < parts.Length; i += 2)
            {
                string article = parts[i];
                int quantity;

                if (!knownArticles.Contains(article))
                {
                    ShowWarning("Товар с артикулом «" + article + "» не найден. Проверьте артикул (русские и латинские буквы различаются).");
                    return null;
                }

                if (!int.TryParse(parts[i + 1], out quantity) || quantity <= 0)
                {
                    ShowWarning("Количество для артикула «" + article + "» должно быть целым числом больше 0.");
                    return null;
                }

                if (lines.Any(l => string.Equals(l.Article, article, StringComparison.OrdinalIgnoreCase)))
                {
                    ShowWarning("Артикул «" + article + "» указан дважды. Объедините количество в одну позицию.");
                    return null;
                }

                OrderLine line = new OrderLine();
                line.Article = article;
                line.Quantity = quantity;
                lines.Add(line);
            }

            return lines;
        }

        private void ShowWarning(string message)
        {
            MessageBox.Show(message, "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
