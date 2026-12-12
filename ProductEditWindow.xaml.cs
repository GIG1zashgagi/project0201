using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using ToyStore.Models;

namespace ToyStore
{
    public partial class ProductEditWindow : Window
    {
        private Product product;          
        private string oldPhoto;          
        private string chosenPhotoPath;   

        public ProductEditWindow(int? productId)
        {
            InitializeComponent();
            ImageHelper.ApplyWindowStyle(this, null);

            try
            {
                LoadLists();

                if (productId == null)
                {
                    product = new Product();
                    HeaderTextBlock.Text = "Добавление товара";
                    Title = "ToyStore — Добавление товара";
                    IdPanel.Visibility = Visibility.Collapsed;
                    DiscountTextBox.Text = "0";
                    StockTextBox.Text = "0";
                    PhotoImage.Source = ImageHelper.LoadImage(null);
                }
                else
                {
                    product = DataAccess.GetProduct(productId.Value);
                    HeaderTextBlock.Text = "Редактирование товара";
                    Title = "ToyStore — Редактирование товара";
                    FillFields();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить данные.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadLists()
        {
            CategoryComboBox.ItemsSource = DataAccess.GetCategories();
            SupplierComboBox.ItemsSource = DataAccess.GetSuppliers();
            ManufacturerComboBox.ItemsSource = DataAccess.GetManufacturers();
            UnitComboBox.ItemsSource = DataAccess.GetUnits();
        }

        private void FillFields()
        {
            oldPhoto = product.Photo;

            IdTextBox.Text = product.ProductId.ToString();
            ArticleTextBox.Text = product.Article;
            NameTextBox.Text = product.ProductName;
            CategoryComboBox.SelectedValue = product.CategoryId;
            DescriptionTextBox.Text = product.Description;
            ManufacturerComboBox.Text = product.ManufacturerName;
            SupplierComboBox.SelectedValue = product.SupplierId;
            PriceTextBox.Text = product.Price.ToString("F2", CultureInfo.InvariantCulture);
            UnitComboBox.Text = product.UnitName;
            StockTextBox.Text = product.StockQuantity.ToString();
            DiscountTextBox.Text = product.Discount.ToString("0.##", CultureInfo.InvariantCulture);
            PhotoImage.Source = ImageHelper.LoadImage(product.Photo);
        }

        private void ChoosePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Выберите фото товара";
            dialog.Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png";

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                PhotoImage.Source = ImageHelper.LoadFromFile(dialog.FileName);
                chosenPhotoPath = dialog.FileName;
            }
            catch (Exception)
            {
                MessageBox.Show("Не удалось открыть выбранный файл. Выберите другое изображение в формате JPG или PNG.",
                    "Ошибка изображения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateFields())
            {
                return;
            }

            string newPhoto = null;

            try
            {
                newPhoto = oldPhoto;

                if (chosenPhotoPath != null)
                {
                    newPhoto = ImageHelper.SaveResizedPhoto(chosenPhotoPath);
                }

                product.Photo = newPhoto;
                DataAccess.SaveProduct(product);

                if (chosenPhotoPath != null && oldPhoto != newPhoto)
                {
                    ImageHelper.DeletePhoto(oldPhoto);
                }

                DialogResult = true;
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
            {
                if (chosenPhotoPath != null)
                {
                    ImageHelper.DeletePhoto(newPhoto);
                }

                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    MessageBox.Show("Товар с артикулом «" + product.Article + "» уже существует. Укажите другой артикул.",
                        "Повторяющийся артикул", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                else
                {
                    MessageBox.Show("Не удалось сохранить товар.\n\n" + ex.Message,
                        "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить товар.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateFields()
        {
            string article = ArticleTextBox.Text.Trim();
            string name = NameTextBox.Text.Trim();
            string manufacturer = ManufacturerComboBox.Text.Trim();
            string unit = UnitComboBox.Text.Trim();

            if (article == "")
            {
                return ShowWarning("Введите артикул товара.");
            }

            if (name == "")
            {
                return ShowWarning("Введите наименование товара.");
            }

            if (CategoryComboBox.SelectedValue == null)
            {
                return ShowWarning("Выберите категорию товара из списка.");
            }

            if (manufacturer == "")
            {
                return ShowWarning("Укажите производителя товара.");
            }

            if (SupplierComboBox.SelectedValue == null)
            {
                return ShowWarning("Выберите поставщика из списка.");
            }

            if (unit == "")
            {
                return ShowWarning("Укажите единицу измерения, например «шт.».");
            }

            decimal price;

            if (!TryParseDecimal(PriceTextBox.Text, out price) || price < 0)
            {
                return ShowWarning("Цена должна быть числом не меньше 0. Копейки указываются через точку или запятую, например 1999.90.");
            }

            int stock;

            if (!int.TryParse(StockTextBox.Text.Trim(), out stock) || stock < 0)
            {
                return ShowWarning("Количество на складе должно быть целым числом не меньше 0.");
            }

            decimal discount;

            if (!TryParseDecimal(DiscountTextBox.Text, out discount) || discount < 0 || discount > 100)
            {
                return ShowWarning("Скидка должна быть числом от 0 до 100.");
            }

            product.Article = article;
            product.ProductName = name;
            product.CategoryId = (int)CategoryComboBox.SelectedValue;
            product.Description = DescriptionTextBox.Text.Trim();
            product.ManufacturerName = manufacturer;
            product.SupplierId = (int)SupplierComboBox.SelectedValue;
            product.UnitName = unit;
            product.Price = price;
            product.StockQuantity = stock;
            product.Discount = discount;
            return true;
        }

        private bool ShowWarning(string message)
        {
            MessageBox.Show(message, "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        private bool TryParseDecimal(string text, out decimal value)
        {
            string fixedText = text.Trim().Replace(',', '.');
            return decimal.TryParse(fixedText, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
