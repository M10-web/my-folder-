using System.Windows;

namespace prototip.Infrastructure
{
    public class InputValidator : DependencyObject
    {
        public static readonly DependencyProperty AmountProperty;
        public static readonly DependencyProperty CallDurationProperty;
        public static readonly DependencyProperty AdvanceDaysProperty;

        static InputValidator()
        {
            AmountProperty = DependencyProperty.Register(
                "Amount",
                typeof(int),
                typeof(InputValidator),
                new FrameworkPropertyMetadata(0),
                new ValidateValueCallback(ValidateAmount));

            CallDurationProperty = DependencyProperty.Register(
                "CallDuration",
                typeof(int),
                typeof(InputValidator),
                new FrameworkPropertyMetadata(0),
                new ValidateValueCallback(ValidateCallDuration));

            AdvanceDaysProperty = DependencyProperty.Register(
                "AdvanceDays",
                typeof(int),
                typeof(InputValidator),
                new FrameworkPropertyMetadata(0),
                new ValidateValueCallback(ValidateAdvanceDays));
        }
        public int Amount
        {
            get => (int)GetValue(AmountProperty);
            set => SetValue(AmountProperty, value);
        }

     
        public int CallDuration
        {
            get => (int)GetValue(CallDurationProperty);
            set => SetValue(CallDurationProperty, value);
        }

     
        public int AdvanceDays
        {
            get => (int)GetValue(AdvanceDaysProperty);
            set => SetValue(AdvanceDaysProperty, value);
        }

        private static bool ValidateAmount(object value)
        {
            int v = (int)value;
            return v >= 0 && v <= 1_000_000;
        }

        private static bool ValidateCallDuration(object value)
        {
            int v = (int)value;
            return v >= 0 && v <= 1440;
        }

        private static bool ValidateAdvanceDays(object value)
        {
            int v = (int)value;
            return v >= 0 && v <= 3650;
        }
    }
}