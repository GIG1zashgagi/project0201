using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using BuildMart.Models;

namespace BuildMart
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            ImageHelper.ApplyWindowStyle(this, LogoImage);
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (login == "" || password == "")
            {
                MessageBox.Show("Введите логин и пароль, затем нажмите «Войти».",
                    "Не все поля заполнены", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                User user = DataAccess.Authorize(login, password);

                if (user == null)
                {
                    MessageBox.Show("Пользователь с таким логином и паролем не найден. " +
                                    "Проверьте раскладку клавиатуры и повторите ввод.",
                        "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                OpenProducts(user);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось подключиться к базе данных. " +
                                "Проверьте, что сервер SQL Server запущен и база BuildMart создана.\n\n" + ex.Message,
                    "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            OpenProducts(null);
        }

        private void OpenProducts(User user)
        {
            Session.CurrentUser = user;

            ProductsWindow productsWindow = new ProductsWindow(this);
            productsWindow.Show();

            LoginTextBox.Clear();
            PasswordBox.Clear();
            Hide();
        }
    }
}
