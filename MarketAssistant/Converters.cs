using System;
using System.Globalization;
using System.Windows.Data;

namespace MarketAssistant
{
    public class ComparisonConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value?.ToString() == parameter?.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isChecked && isChecked)
            {
                return Enum.Parse(targetType, parameter.ToString());
            }
            return Binding.DoNothing;
        }
    }

    public class BooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }



    public class EnumDescriptionConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is QualityTarget q)
            {
                switch (q) {
                    case QualityTarget.All: return "全部 (最低)";
                    case QualityTarget.Auto: return "自動識別 🔍";
                    case QualityTarget.HQOnly: return "僅限 HQ ⭐";
                    case QualityTarget.NQOnly: return "僅限 NQ";
                }
            }
            if (value is PricingStrategy s)
            {
                switch (s) {
                    case PricingStrategy.Exact: return "減價 (-X)";
                    case PricingStrategy.Match: return "相同金額";
                    case PricingStrategy.Round10: return "個位取零";
                    case PricingStrategy.Round100: return "百位取零";
                    case PricingStrategy.Round1000: return "千位取零";
                }
            }
            return value?.ToString();
        }
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => throw new NotImplementedException();
    }
}


