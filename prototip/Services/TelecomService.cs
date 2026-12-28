using Microsoft.EntityFrameworkCore;
using prototip.Data;
using prototip.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace prototip.Services
{
    public class TelecomService
    {
        private DateTime _systemDate = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
        private int _accumulatedDays = 0;
        private readonly Func<TelecomDbContext> _contextFactory;

        public TelecomService() : this(() => new TelecomDbContext()) { }

        // Конструктор для Unit-тестов
        public TelecomService(Func<TelecomDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public Client 
        Authenticate(string login, string password)
        {
            using var db = _contextFactory();
            return db.Clients.FirstOrDefault(c => c.Login == login && c.Password == password);
        }

        public (bool Success, string Message, Client CreatedClient)
        RegisterClient(string fullName, string phone, string clientType, string login, string password,
               string country, string city)
        {
            using var db = _contextFactory();

            if (db.Clients.Any(c => c.Login == login))
                return (false, "Пользователь с таким логином уже существует.", null);

            if (db.Clients.Any(c => c.PhoneNumber == phone))
                return (false, "Пользователь с таким номером уже существует.", null);

            bool isEntrepreneur = IsEntrepreneur(clientType);
            var defaultTariff = db.Tariffs.ToList().FirstOrDefault(t =>
                isEntrepreneur ? IsCorporateTariff(t) : !IsCorporateTariff(t));

            int nextId = db.Clients.Any() ? db.Clients.Max(c => c.Id) + 1 : 1;

            var newClient = new Client
            {
                Id = nextId,
                FullName = fullName,
                PhoneNumber = phone,
                ClientType = clientType,
                Login = login,
                Password = password,
                Balance = 500,
                TariffId = defaultTariff?.Id,
                TariffStatus = true,
                Country = country?.Trim(),
                City = city?.Trim()
            };

            db.Clients.Add(newClient);
            db.SaveChanges();

            return (true, $"Аккаунт «{login}» зарегистрирован! Начислен стартовый баланс 500 ₽.", newClient);
        }

        public Client 
        GetClientById(int clientId)
        {
            using var db = _contextFactory();
            return db.Clients.Include(c => c.CurrentTariff).FirstOrDefault(c => c.Id == clientId);
        }

        public List<Tariff> 
        GetAvailableTariffs(Client client)
        {
            using var db = _contextFactory();
            var allTariffs = db.Tariffs.ToList();
            if (client == null) return allTariffs;

            bool isEntrepreneur = IsEntrepreneur(client.ClientType);
            return allTariffs
                .Where(t => (isEntrepreneur && IsCorporateTariff(t)) || (!isEntrepreneur && !IsCorporateTariff(t)))
                .ToList();
        }

        public List<ServiceItem> 
        GetAllServices()
        {
            using var db = _contextFactory();
            return db.Services.ToList();
        }

        public List<string> 
        GetConnectedServiceNames(int clientId)
        {
            using var db = _contextFactory();

            return (from cs in db.ClientServices
                    join s in db.Services on cs.ServiceId equals s.Id
                    where cs.ClientId == clientId
                    select s.Name).ToList();
        }

        public List<CallRecord> 
        GetClientCalls(int clientId)
        {
            using var db = _contextFactory();
            var phones = db.Clients.ToDictionary(c => c.Id, c => c.PhoneNumber ?? "—");

            var calls = db.Calls
                .Where(c => c.CallerId == clientId || c.ReceiverId == clientId)
                .ToList();

            foreach (var call in calls)
            {
                call.CallerPhone = call.CallerId.HasValue && phones.TryGetValue(call.CallerId.Value, out var from) ? from : "—";
                call.ReceiverPhone = call.ReceiverId.HasValue && phones.TryGetValue(call.ReceiverId.Value, out var to) ? to : "—";
            }

            return calls;
        }

        public bool 
        IsEntrepreneur(string clientType)
        {
            if (string.IsNullOrWhiteSpace(clientType)) return false;
            string type = clientType.Trim();
            return type.IndexOf("предприниматель", StringComparison.OrdinalIgnoreCase) >= 0
                || type.IndexOf("ип", StringComparison.OrdinalIgnoreCase) >= 0
                || type.IndexOf("юр", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool IsCorporateTariff(Tariff tariff) =>
            string.Equals(tariff?.TariffType?.Trim(), "Корпоративный", StringComparison.OrdinalIgnoreCase);

        public (bool Success, string Message) TopUpBalance(Client client, int amount)
        {
            if (amount <= 0)
                return (false, "Введите сумму больше 0 ₽.");

            using var db = _contextFactory();
            var dbClient = db.Clients.FirstOrDefault(c => c.Id == client.Id);
            if (dbClient == null) return (false, "Клиент не найден в БД.");

            dbClient.Balance = (dbClient.Balance ?? 0) + amount;
            if (dbClient.TariffId != null && dbClient.TariffStatus != true)
            {
                var tariff = db.Tariffs.FirstOrDefault(t => t.Id == dbClient.TariffId);
                if (tariff != null && dbClient.Balance >= (tariff.PriceInt ?? 0))
                    dbClient.TariffStatus = true;
            }

            var nowLocal = DateTime.Now;
            var utcDate = DateTime.SpecifyKind(nowLocal.Date, DateTimeKind.Utc);
            db.BillingRecords.Add(new BillingRecord
            {
                ClientId = dbClient.Id,
                Price = amount,
                Traffic = 0,
                StartDate = utcDate,
                EndDate = utcDate,
                StartTime = nowLocal.TimeOfDay,
                EndTime = nowLocal.TimeOfDay,
                OperationType = "Пополнение"
            });

            db.SaveChanges();
            client.Balance = dbClient.Balance;

            return (true, $"Баланс пополнен на {amount} ₽.");
        }

        public (bool Success, string Message) 
        TopUpBalanceAll(List<Client> clients, int amount)
        {

            //if (amount <= 0)
            //    return (false, "Введите сумму больше 0 ₽.");

            if (clients == null || !clients.Any())
                return (false, "Список клиентов пуст.");

            using var db = _contextFactory();

            var ids = clients.Select(c => c.Id).ToList();
            var dbClients = db.Clients.Where(c => ids.Contains(c.Id)).ToList();

            var utcDate = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
            var utcTime = DateTime.UtcNow.TimeOfDay;

            foreach (var dbClient in dbClients)
            {
                dbClient.Balance = (dbClient.Balance ?? 0) + amount;
                if (dbClient.TariffId != null && dbClient.TariffStatus != true)
                {
                    var tariff = db.Tariffs.FirstOrDefault(t => t.Id == dbClient.TariffId);
                    if (tariff != null && dbClient.Balance >= (tariff.PriceInt ?? 0))
                        dbClient.TariffStatus = true;
                }

                //db.BillingRecords.Add(new BillingRecord
                //{
                //    ClientId = dbClient.Id,
                //    Price = amount,
                //    Traffic = 0,
                //    StartDate = utcDate,
                //    EndDate = utcDate,
                //    StartTime = utcTime,
                //    EndTime = utcTime,
                //    OperationType = "Пополнение"
                //});
                // В TopUpBalance:

            }

            db.SaveChanges();

            foreach (var c in clients)
            {
                var updated = dbClients.FirstOrDefault(x => x.Id == c.Id);
                if (updated != null)
                    c.Balance = updated.Balance;
            }

            return (true, $"Баланс пополнен на {amount} ₽ у {dbClients.Count} клиентов.");
        }

        public (bool Success, string Message) 
        ChangeTariff(Client client, Tariff newTariff)
        {
            if (client.TariffId == newTariff.Id)
                return (false, "Этот тариф уже подключен на вашем номере.");

            int cost = (int)newTariff.SwitchPrice;
            if (client.Balance < cost)
                return (false, $"Недостаточно средств. Стоимость перехода: {cost} ₽, ваш баланс: {client.Balance} ₽.");

            using var db = _contextFactory();
            var dbClient = db.Clients.FirstOrDefault(c => c.Id == client.Id);

            dbClient.Balance -= cost;
            dbClient.TariffId = newTariff.Id;
            dbClient.TariffStatus = true;
            var nowLocal = DateTime.Now;
            var utcDate = DateTime.SpecifyKind(nowLocal.Date, DateTimeKind.Utc);
            dbClient.GigabytesBalance = (int)newTariff.GigabytesCount;
            dbClient.MinutesBalance = (int)newTariff.MinutesCount;

            client.GigabytesBalance = (int)newTariff.GigabytesCount;
            client.MinutesBalance = (int)newTariff.MinutesCount;

            db.BillingRecords.Add(new BillingRecord
            {
                ClientId = dbClient.Id,
                Price = -cost,
                Traffic = 0,
                StartDate = utcDate,
                EndDate = utcDate,
                StartTime = nowLocal.TimeOfDay,
                OperationType = "Смена тарифа",
                EndTime = nowLocal.TimeOfDay
            });

            db.SaveChanges();

            client.Balance = dbClient.Balance;
            client.TariffId = newTariff.Id;
            client.CurrentTariff = newTariff;
            client.TariffStatus = true;

            return (true, $"Тариф изменён на «{newTariff.Name}». Списано: {cost} ₽.");
        }

        public (bool Success, string Message) 
        ConnectService(Client client, ServiceItem service)
        {
            if (client.ConnectedServices.Contains(service.Name))
                return (false, $"Услуга «{service.Name}» уже подключена.");

            int cost = (int)service.Price;
            if (client.Balance < cost)
                return (false, $"Недостаточно средств. Стоимость услуги: {cost} ₽, ваш баланс: {client.Balance} ₽.");

            using var db = _contextFactory();
            var dbClient = db.Clients.FirstOrDefault(c => c.Id == client.Id);
            if (dbClient == null)
                return (false, "Клиент не найден в БД.");

            bool alreadyConnected = db.ClientServices.Any(cs => cs.ClientId == dbClient.Id && cs.ServiceId == service.Id);
            if (alreadyConnected)
                return (false, $"Услуга «{service.Name}» уже подключена.");

            dbClient.Balance -= cost;
            var nowLocal = DateTime.Now;
            var utcDate = DateTime.SpecifyKind(nowLocal.Date, DateTimeKind.Utc);

            db.BillingRecords.Add(new BillingRecord
            {
                ClientId = dbClient.Id,
                Price = -cost,
                Traffic = 0,
                StartDate = utcDate,
                EndDate = utcDate,
                StartTime = nowLocal.TimeOfDay,
                EndTime = nowLocal.TimeOfDay,
                OperationType = $"Подключение услуги ({service.Name})"
            });

            db.ClientServices.Add(new ClientServiceLink
            {
                ClientId = dbClient.Id,
                ServiceId = service.Id,
                ConnectedAt = DateTime.UtcNow
            });

            db.SaveChanges();

            client.Balance = dbClient.Balance;
            client.ConnectedServices.Add(service.Name);
            service.IsConnected = true;

            return (true, $"Услуга «{service.Name}» успешно подключена! Списано: {cost} ₽.");
        }

        public List<CallRecord> 
        GetFilteredCalls(int clientId, DateTime startDate, DateTime endDate)
        {
            using var db = _contextFactory();
            var phones = db.Clients.ToDictionary(c => c.Id, c => c.PhoneNumber ?? "—");

            var calls = db.Calls
                .Where(c => c.CallerId == clientId || c.ReceiverId == clientId)
                .ToList()
                .Where(c => c.CallTime.Date >= startDate.Date && c.CallTime.Date <= endDate.Date)
                .ToList();

            foreach (var call in calls)
            {
                call.CallerPhone = call.CallerId.HasValue && phones.TryGetValue(call.CallerId.Value, out var from) ? from : "—";
                call.ReceiverPhone = call.ReceiverId.HasValue && phones.TryGetValue(call.ReceiverId.Value, out var to) ? to : "—";
            }

            return calls;
        }
        private static string 
        DetermineConnectionType(Client caller, Client receiver)
        {
            if (string.IsNullOrWhiteSpace(caller.Country) || string.IsNullOrWhiteSpace(receiver.Country))
                return "По городу";

            if (!string.Equals(caller.Country.Trim(), receiver.Country.Trim(), StringComparison.OrdinalIgnoreCase))
                return "Международный";

            if (string.IsNullOrWhiteSpace(caller.City) || string.IsNullOrWhiteSpace(receiver.City))
                return "По городу";

            if (!string.Equals(caller.City.Trim(), receiver.City.Trim(), StringComparison.OrdinalIgnoreCase))
                return "Междугородний";

            return "По городу";
        }

        public (bool Success, string Message, CallRecord CreatedCall)
        SimulateCall(Client caller, string receiverPhone, int durationMinutes)
        {
            if (string.IsNullOrWhiteSpace(receiverPhone))
                return (false, "Введите номер телефона собеседника.", null);

            if (durationMinutes <= 0)
                return (false, "Длительность звонка должна быть больше 0 минут.", null);

            string NormalizePhone(string p)
            {
                var digits = new string((p ?? "").Where(char.IsDigit).ToArray());
                return digits.Length >= 10 ? digits.Substring(digits.Length - 10) : digits;
            }

            string targetNorm = NormalizePhone(receiverPhone);
            if (targetNorm.Length < 10)
                return (false, "Введите корректный 10-значный номер телефона.", null);

            using var db = _contextFactory();

            var receiver = db.Clients.ToList()
                .FirstOrDefault(c => NormalizePhone(c.PhoneNumber) == targetNorm);

            if (receiver == null)
                return (false, $"Абонент с номером «{receiverPhone}» не найден в базе.", null);

            if (receiver.Id == caller.Id)
                return (false, "Нельзя позвонить самому себе.", null);

            var dbClient = db.Clients
                .Include(c => c.CurrentTariff)
                .FirstOrDefault(c => c.Id == caller.Id);
            if (dbClient == null) return (false, "Клиент не найден в БД.", null);

            string connectionType = DetermineConnectionType(dbClient, receiver);

            decimal ratePerMinute;
            int packageMinutesNeeded;

            switch (connectionType)
            {
                case "Международный":
                    ratePerMinute = dbClient.CurrentTariff?.InternationalMinuteCost ?? 25.0m;
                    packageMinutesNeeded = 0; 
                    break;
                case "Междугородний":
                    ratePerMinute = dbClient.CurrentTariff?.IntercityMinuteCost ?? 4.0m;
                    packageMinutesNeeded = durationMinutes * 2; 
                    break;
                default:
                    ratePerMinute = dbClient.CurrentTariff?.CityMinuteCost ?? 1.5m;
                    packageMinutesNeeded = durationMinutes; 
                    break;
            }

            int packageMinutesSpent = 0;
            int minutesToPay = durationMinutes;

            if (packageMinutesNeeded > 0 && dbClient.MinutesBalance > 0)
            {
                int multiplier = connectionType == "Междугородний" ? 2 : 1;
                int coveredCallMinutes = Math.Min(durationMinutes, dbClient.MinutesBalance / multiplier);

                packageMinutesSpent = coveredCallMinutes * multiplier;
                minutesToPay = durationMinutes - coveredCallMinutes;
            }

            int totalCost = minutesToPay > 0 ? (int)Math.Ceiling(ratePerMinute * minutesToPay) : 0;

            if (totalCost > 0 && (dbClient.Balance ?? 0) < totalCost)
                return (false,
                    $"Недостаточно средств ({connectionType}, {ratePerMinute} ₽/мин). " +
                    $"Минут в пакете: {dbClient.MinutesBalance}, нужно доплатить: {totalCost} ₽, баланс: {dbClient.Balance ?? 0} ₽.",
                    null);

            dbClient.MinutesBalance -= packageMinutesSpent;
            dbClient.Balance = (dbClient.Balance ?? 0) - totalCost;

            int nextCallId = db.Calls.Any() ? db.Calls.Max(c => c.Id) + 1 : 1;
            var nowLocal = DateTime.Now;
            var utcDate = DateTime.SpecifyKind(SystemDate.Date, DateTimeKind.Utc);

            var callRecord = new CallRecord
            {
                Id = nextCallId,
                CallerId = dbClient.Id,
                ReceiverId = receiver.Id,
                CallDate = utcDate,
                CallTimeRaw = nowLocal.TimeOfDay,
                Attribute = $"|{durationMinutes}|{totalCost}|{receiver.PhoneNumber}|{connectionType}",
                DurationMinutes = durationMinutes,
                Cost = totalCost,
                ConnectionType = connectionType
            };
            db.Calls.Add(callRecord);

            string opType = packageMinutesSpent > 0 && totalCost == 0
                ? $"Звонок ({connectionType}, списано мин.: {packageMinutesSpent})"
                : packageMinutesSpent > 0
                    ? $"Звонок ({connectionType}, мин.: {packageMinutesSpent}, доплата: {totalCost} ₽)"
                    : $"Звонок ({connectionType})";

            db.BillingRecords.Add(new BillingRecord
            {
                ClientId = dbClient.Id,
                Price = -totalCost,
                Traffic = 0,
                StartDate = utcDate,
                EndDate = utcDate,
                StartTime = nowLocal.TimeOfDay,
                EndTime = nowLocal.TimeOfDay,
                OperationType = opType
            });

            db.SaveChanges();

            caller.MinutesBalance = dbClient.MinutesBalance;
            caller.Balance = dbClient.Balance;

            string details = packageMinutesSpent > 0
                ? $"Списано мин. из пакета: {packageMinutesSpent}, с баланса: {totalCost} ₽."
                : $"Списано с баланса: {totalCost} ₽ ({ratePerMinute} ₽/мин).";

            return (true,
                $"Звонок ({connectionType}) абоненту {receiver.FullName} ({receiver.City}, {receiver.Country}, {durationMinutes} мин.) выполнен. {details}",
                callRecord);
        }

        public List<Client> 
        GetAllClients()
        {
            using var db = _contextFactory();
            return db.Clients
                .Include(c => c.CurrentTariff)
                .OrderBy(c => c.Id)
                .ToList();
        }

        public DateTime SystemDate
        {
            get => _systemDate;
            private set => _systemDate = value.Date;
        }

        public void 
        SetSystemDate(DateTime date)
        {
            SystemDate = date;
        }

        public (bool Success, string Message, int ChargedClients) 
        AdvanceTime(int days)
        {
            if (days <= 0)
                return (false, "Количество дней должно быть больше 0.", 0);

            var oldDate = SystemDate;
            SystemDate = SystemDate.AddDays(days);

            var utcDate = DateTime.SpecifyKind(SystemDate.Date, DateTimeKind.Utc);
            var utcTime = DateTime.UtcNow.TimeOfDay;

            _accumulatedDays += days;
            int periods = _accumulatedDays / 30;
            _accumulatedDays %= 30;

            if (periods == 0)
            {
                return (true,
                    $"Время сдвинуто: {oldDate:dd.MM.yyyy} → {SystemDate:dd.MM.yyyy}.\n" +
                    $"До следующего списания осталось {30 - _accumulatedDays} дн.",
                    0);
            }

            int chargedCount = 0;

            using var db = _contextFactory();
            var clientServiceIds = db.ClientServices.Select(cs => cs.ClientId).Distinct().ToList();
            var clients = db.Clients
                .Include(c => c.CurrentTariff)
                .Where(c => (c.TariffStatus == true && c.TariffId != null) || clientServiceIds.Contains(c.Id))
                .ToList();

            var allServices = db.Services.ToList();

            foreach (var client in clients)
            {
                if (string.Equals(client.ClientType?.Trim(), "Администратор", StringComparison.OrdinalIgnoreCase))
                    continue;

                bool wasCharged = false;

                for (int periods_t = periods; periods_t > 0; periods_t--)
                {
                    if (client.TariffStatus == true && client.CurrentTariff != null)
                    {
                        int fee = client.CurrentTariff.PriceInt ?? 0;
                        if (fee > 0)
                        {
                            if ((client.Balance ?? 0) < fee)
                            {
                                client.TariffStatus = false;
                                db.BillingRecords.Add(new BillingRecord
                                {
                                    ClientId = client.Id,
                                    Price = 0,
                                    Traffic = 0,
                                    StartDate = utcDate,
                                    EndDate = utcDate,
                                    StartTime = utcTime,
                                    OperationType = "Отказ в списании (тариф)",
                                    EndTime = utcTime
                                });
                            }
                            else
                            {
                                client.Balance = (client.Balance ?? 0) - fee;
                                wasCharged = true;
                                db.BillingRecords.Add(new BillingRecord
                                {
                                    ClientId = client.Id,
                                    Price = -fee,
                                    Traffic = 0,
                                    StartDate = utcDate,
                                    EndDate = utcDate,
                                    StartTime = utcTime,
                                    OperationType = "Абонплата (тариф)",
                                    EndTime = utcTime
                                });
                            }
                        }
                    }

                    var activeLinks = db.ClientServices.Where(cs => cs.ClientId == client.Id).ToList();
                    foreach (var link in activeLinks)
                    {
                        var clientService = allServices.FirstOrDefault(s => s.Id == link.ServiceId);
                        if (clientService == null) continue;

                        int serviceFee = (int)Math.Ceiling(clientService.Price);
                        if (serviceFee > 0)
                        {
                            if ((client.Balance ?? 0) < serviceFee)
                            {
                                db.ClientServices.Remove(link);
                                db.BillingRecords.Add(new BillingRecord
                                {
                                    ClientId = client.Id,
                                    Price = 0,
                                    Traffic = 0,
                                    StartDate = utcDate,
                                    EndDate = utcDate,
                                    StartTime = utcTime,
                                    OperationType = $"Отказ в списании ({clientService.Name})",
                                    EndTime = utcTime
                                });
                            }
                            else
                            {
                                client.Balance = (client.Balance ?? 0) - serviceFee;
                                wasCharged = true;
                                db.BillingRecords.Add(new BillingRecord
                                {
                                    ClientId = client.Id,
                                    Price = -serviceFee,
                                    Traffic = 0,
                                    StartDate = utcDate,
                                    EndDate = utcDate,
                                    StartTime = utcTime,
                                    OperationType = $"Абонплата ({clientService.Name})",
                                    EndTime = utcTime
                                });
                            }
                        }
                    }
                    if (client.TariffStatus != true && !db.ClientServices.Any(cs => cs.ClientId == client.Id))
                        break;
                }

                if (wasCharged)
                    chargedCount++;
            }

            db.SaveChanges();

            return (true,
                $"Время сдвинуто с {oldDate:dd.MM.yyyy} на {SystemDate:dd.MM.yyyy}.\n" +
                $"Списания проведены у {chargedCount} клиентов.",
                chargedCount);
        }

        public List<BillingRecord> 
        GetBillingRecords(int clientId, DateTime startDate, DateTime endDate)
        {
            using var db = _contextFactory();

            var startUtc = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc);
            var endUtc = DateTime.SpecifyKind(endDate.Date, DateTimeKind.Utc);

            return db.BillingRecords
                .Where(b => b.ClientId == clientId &&
                            b.StartDate.HasValue &&
                            b.StartDate.Value >= startUtc &&
                            b.StartDate.Value <= endUtc)
                .OrderByDescending(b => b.StartDate)
                .ThenByDescending(b => b.StartTime)
                .ToList();
        }

        public (bool Success, string Message) 
        DisconnectService(Client client, ServiceItem service)
        {
            if (service == null)
                return (false, "Выберите услугу для отключения.");

            using var db = _contextFactory();
            var dbClient = db.Clients.FirstOrDefault(c => c.Id == client.Id);
            if (dbClient == null)
                return (false, "Клиент не найден в БД.");

            var link = db.ClientServices.FirstOrDefault(cs => cs.ClientId == dbClient.Id && cs.ServiceId == service.Id);
            if (link == null)
                return (false, $"Услуга «{service.Name}» не подключена.");

            db.ClientServices.Remove(link);

            var nowLocal = DateTime.Now;
            var utcDate = DateTime.SpecifyKind(SystemDate.Date, DateTimeKind.Utc);

            db.BillingRecords.Add(new BillingRecord
            {
                ClientId = dbClient.Id,
                Price = 0,
                Traffic = 0,
                StartDate = utcDate,
                EndDate = utcDate,
                StartTime = nowLocal.TimeOfDay,
                EndTime = nowLocal.TimeOfDay,
                OperationType = $"Отключение услуги ({service.Name})"
            });

            db.SaveChanges();

            client.ConnectedServices.Remove(service.Name);
            service.IsConnected = false;

            return (true, $"Услуга «{service.Name}» успешно отключена.");
        }

        public (double TotalRevenue, int OperationsCount, List<BillingRecord> Records) 
        GetRevenueReport(DateTime startDate, DateTime endDate)
        {
            using var db = _contextFactory();

            var start = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc);
            var end = DateTime.SpecifyKind(endDate.Date, DateTimeKind.Utc);

            var records = db.BillingRecords
                .Where(b => b.StartDate != null &&
                            b.StartDate.Value.Date >= start.Date &&
                            b.StartDate.Value.Date <= end.Date &&
                            b.Price < 0)
                .OrderByDescending(b => b.StartDate)
                .ThenByDescending(b => b.StartTime)
                .ToList();

            return (records.Sum(r => Math.Abs(r.Price ?? 0)), records.Count, records);
        }

        public int 
        CleanupFutureBillingRecords()
        {
            using var db = _contextFactory();

            var todayUtc = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Utc);
            var nowTime = DateTime.Now.TimeOfDay;
            var futureRecords = db.BillingRecords
                .Where(b => b.StartDate != null &&
                           (b.StartDate.Value.Date > todayUtc.Date ||
                           (b.StartDate.Value.Date == todayUtc.Date && b.StartTime > nowTime)))
                .ToList();

            if (futureRecords.Count == 0)
                return 0;

            db.BillingRecords.RemoveRange(futureRecords);
            db.SaveChanges();

            return futureRecords.Count;
        }
    }
}