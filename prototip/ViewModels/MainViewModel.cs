using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using prototip.Infrastructure;
using prototip.Models;
using prototip.Services;

namespace prototip.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private readonly TelecomService _telecomService = new TelecomService();

        private Client _selectedClient;
        private Tariff _selectedTariffToSwitch;
        private ServiceItem _selectedServiceToConnect;
        private int _selectedTabIndex;
        private string _topUpAmountText = "500";
        private string _adminTopUpAmountText = "500";
        private DateTime _filterStartDate = DateTime.Today.AddMonths(-1);
        private DateTime _filterEndDate = DateTime.Today;
        private bool _isAdmin;
        private Client _selectedUserToImpersonate;

        private string _receiverPhoneText = "";
        private string _callDurationText = "3";

        private string _advanceDaysText = "30";
        private DateTime _systemDateDisplay = DateTime.Today;

        public ObservableCollection<Tariff> AvailableTariffs { get; } = new ObservableCollection<Tariff>();
        public ObservableCollection<ServiceItem> Services { get; } = new ObservableCollection<ServiceItem>();
        public ObservableCollection<CallRecord> DetailingCalls { get; } = new ObservableCollection<CallRecord>();
        public ObservableCollection<BillingRecord> ProfileBillingRecords { get; } = new ObservableCollection<BillingRecord>();
        public ObservableCollection<CallRecord> HistoryCalls { get; } = new ObservableCollection<CallRecord>();

        public ObservableCollection<BillingRecord> ReportRecords { get; } = new();

        private DateTime _reportStartDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        public DateTime ReportStartDate
        {
            get => _reportStartDate;
            set { _reportStartDate = value; OnPropertyChanged(); }
        }

        private DateTime _reportEndDate = DateTime.Today;
        public DateTime ReportEndDate
        {
            get => _reportEndDate;
            set { _reportEndDate = value; OnPropertyChanged(); }
        }

        private string _reportTotalText = "Итого за период: 0,00 ₽";
        public string ReportTotalText
        {
            get => _reportTotalText;
            set { _reportTotalText = value; OnPropertyChanged(); }
        }

        public ICommand GenerateReportCommand { get; }

        public Client SelectedClient
        {
            get => _selectedClient;
            set
            {
                if (SetProperty(ref _selectedClient, value))
                    OnClientChanged();
            }
        }
        public string AdminTopUpAmountText
        {
            get => _adminTopUpAmountText;
            set => SetProperty(ref _adminTopUpAmountText, value);
        }

        public Tariff SelectedTariffToSwitch
        {
            get => _selectedTariffToSwitch;
            set => SetProperty(ref _selectedTariffToSwitch, value);
        }

        public ServiceItem SelectedServiceToConnect
        {
            get => _selectedServiceToConnect;
            set => SetProperty(ref _selectedServiceToConnect, value);
        }

        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set => SetProperty(ref _selectedTabIndex, value);
        }

        public string TopUpAmountText
        {
            get => _topUpAmountText;
            set => SetProperty(ref _topUpAmountText, value);
        }

        public bool IsAdmin
        {
            get => _isAdmin;
            set => SetProperty(ref _isAdmin, value);
        }

        public ObservableCollection<Client> AllClients { get; } = new ObservableCollection<Client>();

        public Client SelectedUserToImpersonate
        {
            get => _selectedUserToImpersonate;
            set => SetProperty(ref _selectedUserToImpersonate, value);
        }

        public DateTime FilterStartDate
        {
            get => _filterStartDate;
            set => SetProperty(ref _filterStartDate, value);
        }

        public DateTime FilterEndDate
        {
            get => _filterEndDate;
            set => SetProperty(ref _filterEndDate, value);
        }
        public string BalanceFormatted => $"{SelectedClient?.Balance ?? 0} ₽";

        public string CurrentTariffTitle => SelectedClient?.CurrentTariff != null
            ? $"Тариф: {SelectedClient.CurrentTariff.Name} ({SelectedClient.CurrentTariff.GigabytesCount ?? 0} ГБ, {SelectedClient.CurrentTariff.MinutesCount ?? 0} мин.)"
            : "Тариф: не подключён";

        public string ConnectedServicesText => ConnectedServicesSummary;

        public string TopUpAmount
        {
            get => TopUpAmountText;
            set => TopUpAmountText = value;
        }

        public DateTime DetailingFrom
        {
            get => FilterStartDate;
            set => FilterStartDate = value;
        }

        public DateTime DetailingTo
        {
            get => FilterEndDate;
            set => FilterEndDate = value;
        }

        public string AdvanceDaysText
        {
            get => _advanceDaysText;
            set => SetProperty(ref _advanceDaysText, value);
        }

        public DateTime SystemDateDisplay
        {
            get => _systemDateDisplay;
            set => SetProperty(ref _systemDateDisplay, value);
        }

        public string SystemDateText => $"Системная дата: {SystemDateDisplay:dd.MM.yyyy}";

        public ObservableCollection<CallRecord> ProfileDetailingCalls => DetailingCalls;
        public ObservableCollection<CallRecord> FullHistoryCalls => HistoryCalls;

        public string TariffsTitle => $"Тарифы для категории «{SelectedClient?.ClientType}»";
        public string TariffsSubtitle => _telecomService.IsEntrepreneur(SelectedClient?.ClientType)
            ? "Вам доступны только корпоративные тарифные планы"
            : "Вам доступны только некорпоративные тарифные планы";

        public string ConnectedServicesSummary =>
            SelectedClient != null && SelectedClient.ConnectedServices.Any()
                ? string.Join(", ", SelectedClient.ConnectedServices)
                : "Нет подключённых услуг";

        public string ReceiverPhoneText
        {
            get => _receiverPhoneText;
            set => SetProperty(ref _receiverPhoneText, value);
        }

        public string CallDurationText
        {
            get => _callDurationText;
            set => SetProperty(ref _callDurationText, value);
        }
        public ICommand SimulateCallCommand { get; }
        public ICommand NavigateCommand { get; }
        public ICommand ExitCommand { get; }
        public ICommand TopUpCommand { get; }
        public ICommand ChangeTariffCommand { get; }
        public ICommand ConnectServiceCommand { get; }
        public ICommand FilterDetailingCommand { get; }
        public ICommand FilterHistoryCommand { get; }
        public ICommand ImpersonateCommand { get; }
        public ICommand AdvanceTimeCommand { get; }
        public ICommand TopUpAllCommand { get; }
        public ICommand AdminTopUpSelectedCommand { get; }

        public ICommand DisconnectServiceCommand { get; }

        public MainViewModel(int loggedInClientId)
        {
            NavigateCommand = new RelayCommand(param => SelectedTabIndex = Convert.ToInt32(param));
            ExitCommand = new RelayCommand(_ => ExecuteExit());
            TopUpCommand = new RelayCommand(_ => ExecuteTopUp());
            ChangeTariffCommand = new RelayCommand(_ => ExecuteChangeTariff());
            ConnectServiceCommand = new RelayCommand(_ => ExecuteConnectService());
            FilterDetailingCommand = new RelayCommand(_ => RefreshDetailing());
            FilterHistoryCommand = new RelayCommand(_ => RefreshHistory());
            SimulateCallCommand = new RelayCommand(_ => ExecuteSimulateCall());
            ImpersonateCommand = new RelayCommand(_ => ExecuteImpersonate());
            AdvanceTimeCommand = new RelayCommand(_ => ExecuteAdvanceTime());
            TopUpAllCommand = new RelayCommand(_ => ExecuteTopUpAll());
            AdminTopUpSelectedCommand = new RelayCommand(_ => ExecuteAdminTopUpSelected());
            DisconnectServiceCommand = new RelayCommand(_ => ExecuteDisconnectService());
            GenerateReportCommand = new RelayCommand(_ => ExecuteGenerateReport());

            LoadInitialData(loggedInClientId);
        }

        private void LoadInitialData(int clientId)
        {
            try
            {
                Services.Clear();
                foreach (var service in _telecomService.GetAllServices())
                    Services.Add(service);

                SelectedServiceToConnect = Services.FirstOrDefault();
                SelectedClient = _telecomService.GetClientById(clientId);

                IsAdmin = SelectedClient != null &&
                          string.Equals(SelectedClient.ClientType?.Trim(), "Администратор",
                                        StringComparison.OrdinalIgnoreCase);

                if (IsAdmin)
                {
                    AllClients.Clear();
                    foreach (var c in _telecomService.GetAllClients())
                        AllClients.Add(c);

                    SelectedUserToImpersonate = AllClients.FirstOrDefault(c => c.Id != SelectedClient.Id);
                }

                SystemDateDisplay = _telecomService.SystemDate;
                OnPropertyChanged(nameof(SystemDateText));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных:\n{ex.GetBaseException().Message}",
                                "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteImpersonate()
        {
            if (SelectedUserToImpersonate == null)
            {
                MessageBox.Show("Выберите пользователя.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (SelectedUserToImpersonate.Id == SelectedClient?.Id)
            {
                MessageBox.Show("Вы уже работаете от лица этого пользователя.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var target = _telecomService.GetClientById(SelectedUserToImpersonate.Id);
            if (target == null)
            {
                MessageBox.Show("Пользователь не найден.", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            SelectedClient = target;
            SelectedTabIndex = 0;

            MessageBox.Show($"Вы вошли от лица: {target.FullName} ({target.PhoneNumber})",
                            "Режим администратора", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnClientChanged()
        {
            if (SelectedClient == null) return;

            AvailableTariffs.Clear();
            foreach (var tariff in _telecomService.GetAvailableTariffs(SelectedClient))
                AvailableTariffs.Add(tariff);

            SelectedTariffToSwitch = AvailableTariffs.FirstOrDefault();

            SelectedClient.ConnectedServices.Clear();
            foreach (var serviceName in _telecomService.GetConnectedServiceNames(SelectedClient.Id))
                SelectedClient.ConnectedServices.Add(serviceName);

            RefreshServicesList();

            NotifyClientProperties();
            RefreshDetailing();
            RefreshHistory();
        }
        private void RefreshAdminClientsList()
        {
            int? selectedId = SelectedUserToImpersonate?.Id;
            AllClients.Clear();
            foreach (var c in _telecomService.GetAllClients())
                AllClients.Add(c);

            SelectedUserToImpersonate = AllClients.FirstOrDefault(c => c.Id == selectedId)
                                        ?? AllClients.FirstOrDefault(c => c.Id != SelectedClient?.Id);
        }

        private void ExecuteTopUp()
        {
            if (SelectedClient == null) return;

            if (!int.TryParse(TopUpAmountText, out int amount))
            {
                MessageBox.Show("Введите корректную целую сумму пополнения.", "Ошибка ввода",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var validator = new InputValidator();
            try
            {
                validator.Amount = amount;
            }
            catch (ArgumentException)
            {
                MessageBox.Show("Сумма должна быть от 1 до 1 000 000 ₽.", "Ошибка валидации",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var result = _telecomService.TopUpBalance(SelectedClient, validator.Amount);
                if (result.Success)
                {
                    NotifyClientProperties();
                    RefreshDetailing();
                    RefreshHistory();
                    MessageBox.Show(result.Message, "Баланс пополнен", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(result.Message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при пополнении:\n{ex.GetBaseException().Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteAdminTopUpSelected()
        {
            if (!IsAdmin)
            {
                MessageBox.Show("Доступно только администратору.", "Отказ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (SelectedUserToImpersonate == null)
            {
                MessageBox.Show("Выберите пользователя в таблице.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(AdminTopUpAmountText, out int amount) || amount <= 0)
            {
                MessageBox.Show("Введите корректную целую сумму больше 0 ₽.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var result = _telecomService.TopUpBalance(SelectedUserToImpersonate, amount);
                if (result.Success)
                {
                    RefreshAdminClientsList();

                    if (SelectedClient != null && SelectedClient.Id == SelectedUserToImpersonate.Id)
                    {
                        SelectedClient.Balance = SelectedUserToImpersonate.Balance;
                        NotifyClientProperties();
                    }

                    MessageBox.Show(
                        $"Пользователю {SelectedUserToImpersonate.FullName} начислено {amount} ₽.\nНовый баланс: {SelectedUserToImpersonate.Balance} ₽.",
                        "Пополнение выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(result.Message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при пополнении:\n{ex.GetBaseException().Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteTopUpAll()
        {
            if (!IsAdmin)
            {
                MessageBox.Show("Доступно только администратору.", "Отказ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(AdminTopUpAmountText, out int amount) || amount <= 0)
            {
                MessageBox.Show("Введите корректную целую сумму больше 0 ₽.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var clientsToTopUp = AllClients
                .Where(c => !string.Equals(c.ClientType?.Trim(), "Администратор", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (!clientsToTopUp.Any())
            {
                MessageBox.Show("Нет клиентов для пополнения.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"Пополнить баланс на {amount} ₽ у {clientsToTopUp.Count} клиентов?",
                "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var result = _telecomService.TopUpBalanceAll(clientsToTopUp, amount);
                if (result.Success)
                {
                    int? selectedId = SelectedUserToImpersonate?.Id;
                    AllClients.Clear();
                    foreach (var c in _telecomService.GetAllClients())
                        AllClients.Add(c);

                    SelectedUserToImpersonate = AllClients.FirstOrDefault(c => c.Id == selectedId);

                    if (SelectedClient != null)
                    {
                        var refreshed = _telecomService.GetClientById(SelectedClient.Id);
                        if (refreshed != null)
                        {
                            SelectedClient.Balance = refreshed.Balance;
                            NotifyClientProperties();
                        }
                    }

                    MessageBox.Show(result.Message, "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(result.Message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при массовом пополнении:\n{ex.GetBaseException().Message}",
                                "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void ExecuteChangeTariff()
        {
            if (SelectedClient == null || SelectedTariffToSwitch == null) return;

            if (SelectedClient.TariffId == SelectedTariffToSwitch.Id)
            {
                MessageBox.Show("Этот тариф уже подключён на вашем номере.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Вы действительно хотите сменить тариф на «{SelectedTariffToSwitch.Name}»?\n" +
                $"Стоимость перехода: {SelectedTariffToSwitch.SwitchPrice} ₽.",
                "Подтверждение смены тарифа",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var result = _telecomService.ChangeTariff(SelectedClient, SelectedTariffToSwitch);
                if (result.Success)
                {
                    NotifyClientProperties();
                    RefreshDetailing();
                    RefreshHistory();
                    MessageBox.Show(result.Message, "Тариф изменён", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(result.Message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при смене тарифа:\n{ex.GetBaseException().Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteConnectService()
        {
            if (SelectedClient == null || SelectedServiceToConnect == null) return;

 
            if (SelectedClient.ConnectedServices.Contains(SelectedServiceToConnect.Name))
            {
                MessageBox.Show($"Услуга «{SelectedServiceToConnect.Name}» уже подключена.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Вы действительно хотите подключить услугу «{SelectedServiceToConnect.Name}»?\n" +
                $"Стоимость подключения: {SelectedServiceToConnect.Price} ₽.",
                "Подтверждение подключения услуги",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var result = _telecomService.ConnectService(SelectedClient, SelectedServiceToConnect);
                if (result.Success)
                {
                    var refreshed = Services.ToList();
                    Services.Clear();
                    foreach (var s in refreshed)
                    {
                        s.IsConnected = SelectedClient.ConnectedServices.Contains(s.Name);
                        Services.Add(s);
                    }

                    RefreshServicesList();

                    NotifyClientProperties();
                    RefreshDetailing();
                    RefreshHistory();
                    MessageBox.Show(result.Message, "Услуга подключена", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(result.Message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при подключении услуги:\n{ex.GetBaseException().Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshDetailing()
        {
            if (SelectedClient == null) return;
            ProfileBillingRecords.Clear();
            foreach (var record in _telecomService.GetBillingRecords(SelectedClient.Id, FilterStartDate, FilterEndDate))
                ProfileBillingRecords.Add(record);
        }

        private void RefreshHistory()
        {
            if (SelectedClient == null) return;
            HistoryCalls.Clear();
            foreach (var call in _telecomService.GetClientCalls(SelectedClient.Id))
                HistoryCalls.Add(call);
        }

        private void ExecuteExit()
        {
            new LoginWindow().Show();
            Application.Current.Windows.OfType<MainWindow>().FirstOrDefault()?.Close();
        }

        private void NotifyClientProperties()
        {
            OnPropertyChanged(nameof(SelectedClient));
            OnPropertyChanged(nameof(BalanceFormatted));
            OnPropertyChanged(nameof(CurrentTariffTitle));
            OnPropertyChanged(nameof(TariffsTitle));
            OnPropertyChanged(nameof(TariffsSubtitle));
            OnPropertyChanged(nameof(ConnectedServicesSummary));
            OnPropertyChanged(nameof(ConnectedServicesText));
        }

        private void ExecuteSimulateCall()
        {
            if (SelectedClient == null) return;

            if (!int.TryParse(CallDurationText, out int minutes) || minutes <= 0)
            {
                MessageBox.Show("Введите длительность звонка (целое число минут больше 0).", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var validator = new InputValidator();
            try
            {
                validator.CallDuration = minutes;
            }
            catch (ArgumentException)
            {
                MessageBox.Show("Длительность звонка должна быть от 1 до 1440 минут.", "Ошибка валидации",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var result = _telecomService.SimulateCall(SelectedClient, ReceiverPhoneText, minutes);
                if (result.Success)
                {
                    NotifyClientProperties();
                    RefreshDetailing();
                    RefreshHistory();
                    MessageBox.Show(result.Message, "Звонок совершён", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(result.Message, "Не удалось позвонить", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при совершении звонка:\n{ex.GetBaseException().Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteAdvanceTime()
        {
            if (!IsAdmin)
            {
                MessageBox.Show("Доступно только администратору.", "Отказ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(AdvanceDaysText, out int days) || days <= 0)
            {
                MessageBox.Show("Введите целое число дней больше 0.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var validator = new InputValidator();
            try
            {
                validator.AdvanceDays = days;
            }
            catch (ArgumentException)
            {
                MessageBox.Show("Количество дней должно быть от 1 до 3650.", "Ошибка валидации",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var result = _telecomService.AdvanceTime(days);
                SystemDateDisplay = _telecomService.SystemDate;
                OnPropertyChanged(nameof(SystemDateText));

                if (FilterEndDate.Date < SystemDateDisplay.Date)
                    FilterEndDate = SystemDateDisplay.Date;

                if (ReportEndDate.Date < SystemDateDisplay.Date)
                    ReportEndDate = SystemDateDisplay.Date;

                if (IsAdmin)
                {
                    AllClients.Clear();
                    foreach (var c in _telecomService.GetAllClients())
                        AllClients.Add(c);
                }

                if (SelectedClient != null)
                {
                    var refreshed = _telecomService.GetClientById(SelectedClient.Id);
                    if (refreshed != null)
                        SelectedClient = refreshed;
                }

                MessageBox.Show(result.Message, result.Success ? "Время сдвинуто" : "Ошибка",
                                MessageBoxButton.OK,
                                result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сдвиге времени:\n{ex.GetBaseException().Message}",
                                "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteDisconnectService()
        {
            if (SelectedClient == null || SelectedServiceToConnect == null) return;

            if (!SelectedClient.ConnectedServices.Contains(SelectedServiceToConnect.Name))
            {
                MessageBox.Show($"Услуга «{SelectedServiceToConnect.Name}» не подключена на вашем номере.",
                                "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Вы действительно хотите отключить услугу «{SelectedServiceToConnect.Name}»?",
                "Подтверждение отключения услуги",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var result = _telecomService.DisconnectService(SelectedClient, SelectedServiceToConnect);
                if (result.Success)
                {
                    var refreshed = Services.ToList();
                    Services.Clear();
                    foreach (var s in refreshed)
                    {
                        s.IsConnected = SelectedClient.ConnectedServices.Contains(s.Name);
                        Services.Add(s);
                    }

                    RefreshServicesList();

                    NotifyClientProperties();
                    RefreshDetailing();
                    RefreshHistory();
                    MessageBox.Show(result.Message, "Услуга отключена", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(result.Message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при отключении услуги:\n{ex.GetBaseException().Message}",
                                "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteGenerateReport()
        {
            if (!IsAdmin) return;

            if (ReportStartDate.Date > ReportEndDate.Date)
            {
                MessageBox.Show("Дата начала периода не может быть позже даты окончания.",
                                "Ошибка фильтра", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = _telecomService.GetRevenueReport(ReportStartDate, ReportEndDate);
            ReportRecords.Clear();
            foreach (var record in result.Records)
                ReportRecords.Add(record);

            ReportTotalText = $"Итого за период с {ReportStartDate:dd.MM.yyyy} по {ReportEndDate:dd.MM.yyyy}: " +
                              $"{result.TotalRevenue:N2} ₽ (операций: {result.OperationsCount})";
        }
        private void RefreshServicesList()
        {
            if (SelectedClient == null) return;

            int? selectedId = SelectedServiceToConnect?.Id;
            var currentServices = Services.ToList();

            foreach (var service in currentServices)
                service.IsConnected = SelectedClient.ConnectedServices.Contains(service.Name);

            var sortedServices = currentServices
                .OrderByDescending(s => s.IsConnected) 
                .ThenBy(s => s.Name)                   
                .ToList();

            Services.Clear();
            foreach (var service in sortedServices)
                Services.Add(service);

            SelectedServiceToConnect = Services.FirstOrDefault(s => s.Id == selectedId)
                                       ?? Services.FirstOrDefault();
        }
    }
}