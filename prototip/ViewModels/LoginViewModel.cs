using prototip.Infrastructure;
using prototip.Services;
using System;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace prototip.ViewModels
{
    public class LoginViewModel : ObservableObject
    {
        private readonly TelecomService _telecomService = new TelecomService();

        private string _login;
        public string Login
        {
            get => _login;
            set => SetProperty(ref _login, value);
        }

        private string _regFullName;
        public string RegFullName
        {
            get => _regFullName;
            set => SetProperty(ref _regFullName, value);
        }

        private string _regPhone = "+7 (900) 000-00-00";
        public string RegPhone
        {
            get => _regPhone;
            set => SetProperty(ref _regPhone, value);
        }

        private string _regClientType = "Физ. лицо";
        public string RegClientType
        {
            get => _regClientType;
            set => SetProperty(ref _regClientType, value);
        }

        private string _regLogin;
        public string RegLogin
        {
            get => _regLogin;
            set => SetProperty(ref _regLogin, value);
        }

        private string _regCountry;
        public string RegCountry
        {
            get => _regCountry;
            set => SetProperty(ref _regCountry, value);
        }

        private string _regCity;
        public string RegCity
        {
            get => _regCity;
            set => SetProperty(ref _regCity, value);
        }

        public ICommand LoginCommand { get; }
        public ICommand RegisterCommand { get; }

        public LoginViewModel()
        {
            LoginCommand = new RelayCommand(param => ExecuteLogin(param as PasswordBox));
            RegisterCommand = new RelayCommand(param => ExecuteRegister(param as PasswordBox));
        }

        private void ExecuteLogin(PasswordBox passwordBox)
        {
            string login = Login?.Trim();
            string password = passwordBox?.Password?.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите логин и пароль.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var client = _telecomService.Authenticate(login, password);

                if (client == null)
                {
                    MessageBox.Show("Неверный логин или пароль.", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                OpenMainWindow(client.Id);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к БД:\n{ex.GetBaseException().Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteRegister(PasswordBox passwordBox)
        {
            string fullName = RegFullName?.Trim();
            string phone = RegPhone?.Trim();
            string clientType = RegClientType ?? "Физ. лицо";
            string login = RegLogin?.Trim();
            string password = passwordBox?.Password?.Trim();
            string country = RegCountry?.Trim();
            string city = RegCity?.Trim();

            if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password) ||
                string.IsNullOrEmpty(country) || string.IsNullOrEmpty(city))
            {
                MessageBox.Show("Заполните ФИО, страну, город, логин и пароль.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var result = _telecomService.RegisterClient(fullName, phone, clientType, login, password, country, city);

                if (!result.Success)
                {
                    MessageBox.Show(result.Message, "Ошибка регистрации", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBox.Show(result.Message, "Регистрация завершена", MessageBoxButton.OK, MessageBoxImage.Information);
                OpenMainWindow(result.CreatedClient.Id);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при регистрации:\n{ex.GetBaseException().Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenMainWindow(int clientId)
        {
            var mainWindow = new MainWindow(clientId);
            mainWindow.Show();

            Application.Current.Windows.OfType<LoginWindow>().FirstOrDefault()?.Close();
        }

    }
}