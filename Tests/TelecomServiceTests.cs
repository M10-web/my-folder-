using Moq;
using NUnit.Framework;
using prototip.Data;
using prototip.Models;
using prototip.Services;
using System;
using System.Collections.Generic;
using Tests;
using prototip.Infrastructure;

namespace Tests
{
    [TestFixture]
    public class TelecomServiceTests
    {
        private Mock<TelecomDbContext> _mockContext;
        private TelecomService _service;

        private List<Client> _clientsData;
        private List<Tariff> _tariffsData;
        private List<ServiceItem> _servicesData;
        private List<CallRecord> _callsData;
        private List<BillingRecord> _billingData;

        [SetUp]
        public void Setup()
        {
            // 1. Подготавливаем подменные списки данных (вместо реальной БД)
            _tariffsData = new List<Tariff>
            {
                new Tariff { Id = 1, Name = "Старт", PriceInt = 200, TariffType = "Физ. лицо" },
                new Tariff { Id = 2, Name = "Максимум", PriceInt = 600, TariffType = "Физ. лицо" },
                new Tariff { Id = 3, Name = "Бизнес Про", PriceInt = 500, TariffType = "Корпоративный" }
            };

            _clientsData = new List<Client>
            {
                new Client { Id = 1, FullName = "Иванов И.И.", Login = "ivan", Password = "123", ClientType = "Физ. лицо", Balance = 500, TariffId = 1 },
                new Client { Id = 2, FullName = "ООО Вектор", Login = "biz", Password = "123", ClientType = "Предприниматель", Balance = 1000, TariffId = null }
            };

            _servicesData = new List<ServiceItem>
            {
                new ServiceItem { Id = 1, Description = "Безлимит: интернет", PriceStr = "150 руб." }
            };

            _callsData = new List<CallRecord>
            {
                new CallRecord { Id = 1, CallerId = 1, ReceiverId = 2, CallTimeRaw = TimeSpan.FromHours(10), Attribute = "По городу|5|7.5|+79001112233" },
                new CallRecord { Id = 2, CallerId = 1, ReceiverId = 3, CallTimeRaw = TimeSpan.FromHours(14), Attribute = "Межгород|2|8.0|+79004445566" }
            };

            _billingData = new List<BillingRecord>();


            _mockContext = new Mock<TelecomDbContext>();
            _mockContext.Setup(c => c.Clients).Returns(MockDbSetHelper.CreateMockDbSet(_clientsData).Object);
            _mockContext.Setup(c => c.Tariffs).Returns(MockDbSetHelper.CreateMockDbSet(_tariffsData).Object);
            _mockContext.Setup(c => c.Services).Returns(MockDbSetHelper.CreateMockDbSet(_servicesData).Object);
            _mockContext.Setup(c => c.Calls).Returns(MockDbSetHelper.CreateMockDbSet(_callsData).Object);
            _mockContext.Setup(c => c.BillingRecords).Returns(MockDbSetHelper.CreateMockDbSet(_billingData).Object);

            // 3. Передаем мок в тестируемый сервис
            _service = new TelecomService(() => _mockContext.Object);
        }

        // --- ТЕСТЫ ОСНОВНОЙ БИЗНЕС-ЛОГИКИ (Смена тарифа и подключение услуг) ---

        [Test]
        public void ChangeTariff_ValidClientAndTariff_SuccessAndDeductsBalance()
        {
            var client = _clientsData[1]; // Предприниматель без тарифа, баланс 1000
            var newTariff = _tariffsData[2]; // Бизнес Про, цена 500

            var result = _service.ChangeTariff(client, newTariff);

            Assert.That(result.Success, Is.True);
            Assert.That(client.TariffId, Is.EqualTo(3));
            Assert.That(client.Balance, Is.EqualTo(500));
            Assert.That(_billingData.Count, Is.EqualTo(1));
        }

        [Test]
        public void ChangeTariff_InsufficientBalance_ReturnsFalse()
        {
            var client = _clientsData[0]; // Баланс 500
            var expensiveTariff = _tariffsData[1]; // Максимум, цена 600

            var result = _service.ChangeTariff(client, expensiveTariff);

            Assert.That(result.Success, Is.False);
            Assert.That(client.Balance, Is.EqualTo(500)); // Баланс не списался
            Assert.That(client.TariffId, Is.EqualTo(1)); // Тариф не изменился
        }

        [Test]
        public void ChangeTariff_SameTariff_ReturnsFalse()
        {
            var client = _clientsData[0]; // Уже на тарифе Id = 1
            var sameTariff = _tariffsData[0];

            var result = _service.ChangeTariff(client, sameTariff);

            Assert.That(result.Success, Is.False);
        }

        [Test]
        public void TopUpBalance_NegativeAmount_ReturnsFalse()
        {
            var client = _clientsData[0];

            var result = _service.TopUpBalance(client, -100);

            Assert.That(result.Success, Is.False);
            Assert.That(client.Balance, Is.EqualTo(500));
        }

        [Test]
        public void ConnectService_ValidService_SuccessAndAddsToClient()
        {
            var client = _clientsData[0]; // Баланс 500
            var serviceItem = _servicesData[0]; // Цена 150

            var result = _service.ConnectService(client, serviceItem);

            Assert.That(result.Success, Is.True);
            Assert.That(client.Balance, Is.EqualTo(350));
            Assert.That(client.ConnectedServices, Contains.Item(serviceItem.Name));
        }

        [Test]
        public void GetAvailableTariffs_ForEntrepreneur_ReturnsOnlyCorporateTariffs()
        {
            var entrepreneur = _clientsData[1];

            var tariffs = _service.GetAvailableTariffs(entrepreneur);

            Assert.That(tariffs.Count, Is.EqualTo(1));
            Assert.That(tariffs[0].Name, Is.EqualTo("Бизнес Про"));
        }

        [Test]
        public void GetFilteredCalls_TodayDateRange_ReturnsExpectedCallsCount()
        {
            var calls = _service.GetFilteredCalls(1, DateTime.Today, DateTime.Today);

            Assert.That(calls.Count, Is.EqualTo(2));
        }

        [Test]
        public void AdvanceTime_ThreeCallsOfTenDays_ChargesOnlyOnThirdCall()
        {
            var client = _clientsData[0];
            client.TariffStatus = true;
            client.CurrentTariff = _tariffsData[0];
            client.AdditionalServicesId = 1;

            var startDate = _service.SystemDate;

            var r1 = _service.AdvanceTime(10);
            Assert.That(r1.Success, Is.True);
            Assert.That(r1.ChargedClients, Is.EqualTo(0));
            Assert.That(client.Balance, Is.EqualTo(500));
            Assert.That(_billingData.Count, Is.EqualTo(0));

            var r2 = _service.AdvanceTime(10);
            Assert.That(r2.Success, Is.True);
            Assert.That(r2.ChargedClients, Is.EqualTo(0));
            Assert.That(client.Balance, Is.EqualTo(500));
            Assert.That(_billingData.Count, Is.EqualTo(0));

            var r3 = _service.AdvanceTime(10);
            Assert.That(r3.Success, Is.True);
            Assert.That(r3.ChargedClients, Is.EqualTo(1));
            Assert.That(_service.SystemDate, Is.EqualTo(startDate.AddDays(30)));
            Assert.That(client.Balance, Is.EqualTo(150)); 
            Assert.That(client.TariffStatus, Is.True);
            Assert.That(client.AdditionalServicesId, Is.EqualTo(1));
            Assert.That(_billingData.Count, Is.EqualTo(2)); 
        }

        [Test]
        public void AdvanceTime_TwoMonths_ChargesAllClientsAndDisablesWhenInsufficientFunds()
        {
            var client1 = _clientsData[0];
            client1.TariffStatus = true;
            client1.CurrentTariff = _tariffsData[0];

            var client2 = _clientsData[1]; 
            client2.Balance = 700;
            client2.TariffId = 3;
            client2.TariffStatus = true;
            client2.CurrentTariff = _tariffsData[2];

            var startDate = _service.SystemDate;

            var result = _service.AdvanceTime(60);

            Assert.That(result.Success, Is.True);
            Assert.That(result.ChargedClients, Is.EqualTo(2));
            Assert.That(_service.SystemDate, Is.EqualTo(startDate.AddDays(60)));

            Assert.That(client1.Balance, Is.EqualTo(100));
            Assert.That(client1.TariffStatus, Is.True);

            Assert.That(client2.Balance, Is.EqualTo(200));
            Assert.That(client2.TariffStatus, Is.False);

            Assert.That(_billingData.Count, Is.EqualTo(4));
        }

        [Test]
        public void TopUpValidator_ValidAmount_SetsValue()
        {
            var validator = new TopUpValidator();

            validator.Amount = 500;

            Assert.That(validator.Amount, Is.EqualTo(500));
        }

        [Test]
        public void TopUpValidator_NegativeAmount_ThrowsArgumentException()
        {
            var validator = new TopUpValidator();

            Assert.Throws<ArgumentException>(() => validator.Amount = -100);
        }
    }
}