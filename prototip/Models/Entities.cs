using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;

namespace prototip.Models
{
    [Table("tariffs", Schema = "public")]
    public class Tariff
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("name")]
        public string Name { get; set; }

        [Column("price_int")]
        public int? PriceInt { get; set; }

        [Column("gigabytes_count")]
        public int? GigabytesCount { get; set; }

        [Column("minutes_count")]
        public int? MinutesCount { get; set; }

        [Column("tariff_type")]
        public string TariffType { get; set; }

        [Column("price_str")]
        public string PriceStr { get; set; }

        [Column("payment_date")]
        public DateTime? PaymentDate { get; set; }

        [Column("validity_period")]
        public TimeSpan? ValidityPeriod { get; set; }

        [Column("payment_time")]
        public TimeSpan? PaymentTime { get; set; }

        [Column("additional_services_id")]
        public int? AdditionalServicesId { get; set; }

        [NotMapped]
        public int SwitchPrice => PriceInt ?? 0;

        [NotMapped]
        public decimal CityMinuteCost => ParseRate(0, 1.5m);

        [NotMapped]
        public decimal IntercityMinuteCost => ParseRate(1, 4.0m);

        [NotMapped]
        public decimal InternationalMinuteCost => ParseRate(2, 25.0m);

        [NotMapped]
        public string DisplayTitle => $"{Name} — переход {SwitchPrice} ₽ ({GigabytesCount ?? 0} ГБ)";

        private decimal ParseRate(int index, decimal fallback)
        {
            if (string.IsNullOrWhiteSpace(PriceStr)) return fallback;
            var parts = PriceStr.Replace(',', '.').Split(';');
            return parts.Length > index && decimal.TryParse(parts[index], NumberStyles.Any, CultureInfo.InvariantCulture, out var val)
                ? val
                : fallback;
        }
    }

    [Table("services", Schema = "public")]
    public class ServiceItem
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("price")]
        public string PriceStr { get; set; }

        [Column("description")]
        public string Description { get; set; }

        [Column("payment_date")]
        public DateTime? PaymentDate { get; set; }

        [Column("payment_time")]
        public TimeSpan? PaymentTime { get; set; }

        [Column("validity_period")]
        public TimeSpan? ValidityPeriodRaw { get; set; }

        [NotMapped]
        public string Name => !string.IsNullOrEmpty(Description) && Description.Contains(':')
            ? Description.Split(':')[0]
            : (Description ?? $"Услуга #{Id}");

        [NotMapped]
        public decimal Price
        {
            get
            {
                if (string.IsNullOrWhiteSpace(PriceStr)) return 0m;
                var numericChars = new string(PriceStr.Where(c => char.IsDigit(c) || c == '.' || c == ',').ToArray());
                numericChars = numericChars.Replace(',', '.');

                return decimal.TryParse(numericChars, NumberStyles.Any, CultureInfo.InvariantCulture, out var p) ? p : 0m;
            }
        }
        [NotMapped]
        public string ValidityPeriod => ValidityPeriodRaw?.ToString(@"hh\:mm\:ss") ?? "30 дней";

        [NotMapped]
        public bool IsConnected { get; set; }

        [NotMapped]
        public string StatusText => IsConnected ? "Подключено ✓" : "Доступно";

        [NotMapped]
        public string DisplayTitle => $"{Name} ({Price} ₽)";
    }

    [Table("client_services")]
    public class ClientServiceLink
    {
        [Column("client_id")]
        public int ClientId { get; set; }

        [Column("service_id")]
        public int ServiceId { get; set; }

        [Column("connected_at")]
        public DateTime ConnectedAt { get; set; } = DateTime.UtcNow;
    }

    [Table("clients", Schema = "public")]
    public class Client
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("tariff_id")]
        public int? TariffId { get; set; }

        [ForeignKey(nameof(TariffId))]
        public virtual Tariff CurrentTariff { get; set; }

        [Column("full_name")]
        public string FullName { get; set; }

        [Column("phone_number")]
        public string PhoneNumber { get; set; }

        [Column("balance")]
        public int? Balance { get; set; }

        [Column("client_type")]
        public string ClientType { get; set; }

        [Column("additional_services_id")]
        public int? AdditionalServicesId { get; set; }

        [Column("tariff_status")]
        public bool? TariffStatus { get; set; }

        [Column("login")]
        public string Login { get; set; }

        [Column("password")]
        public string Password { get; set; }

        [Column("gigabytes_balance")]
        public int GigabytesBalance { get; set; }

        [Column("minutes_balance")]
        public int MinutesBalance { get; set; }

        [Column("country")]
        public string Country { get; set; }

        [Column("city")]
        public string City { get; set; }

        [NotMapped]
        public List<string> ConnectedServices { get; set; } = new List<string>();

        [NotMapped]
        public string DisplayInfo => $"{FullName} ({ClientType ?? "Физ. лицо"})";
    }

    [Table("calls", Schema = "public")]
    public class CallRecord
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("call_time")]
        public TimeSpan? CallTimeRaw { get; set; }

        [Column("caller_id")]
        public int? CallerId { get; set; }

        [Column("receiver_id")]
        public int? ReceiverId { get; set; }

        [Column("attribute")]
        public string Attribute { get; set; }

        [Column("duration_minutes")]
        public int DurationMinutes { get; set; }

        [Column("cost")]
        public decimal Cost { get; set; }

        [Column("call_date")]
        public DateTime? CallDate { get; set; }

        [Column("connection_type")]
        public string ConnectionType { get; set; }

        [NotMapped]
        public DateTime CallTime => (CallDate?.Date ?? DateTime.Today).Add(CallTimeRaw ?? TimeSpan.Zero);

        [NotMapped]
        public string CallTimeFormatted => CallTime.ToString("dd.MM.yyyy HH:mm");

        [NotMapped]
        public string CallerPhone { get; set; } = "—";

        [NotMapped]
        public string ReceiverPhone { get; set; } = "—";

    }

    [Table("billing_system", Schema = "public")]
    public class BillingRecord
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("client_id")]
        public int? ClientId { get; set; }

        [Column("price")]
        public double? Price { get; set; }

        [Column("traffic")]
        public double? Traffic { get; set; }

        [Column("start_time")]
        public TimeSpan? StartTime { get; set; }

        [Column("start_date")]
        public DateTime? StartDate { get; set; }

        [Column("end_date")]
        public DateTime? EndDate { get; set; }

        [Column("end_time")]
        public TimeSpan? EndTime { get; set; }

        [Column("operation_type")]
        public string OperationType { get; set; } = "";

        [NotMapped]
        public string StartTimeFormatted => StartTime?.ToString(@"hh\:mm") ?? "—";
    }
}