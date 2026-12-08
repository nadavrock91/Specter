using Specter.Services;

namespace Specter.Views;

public class SettingsPage : LocalizedContentPage
{
    private readonly Label _leadsHeading;
    private readonly Label _calendarExpiryLabel;
    private readonly Label _calendarExpiryStatusLabel;
    private readonly Switch _calendarExpirySwitch;
    private readonly Entry _calendarExpiryDaysEntry;

    public SettingsPage()
    {
        BackgroundColor = Color.FromArgb("#1A1A2E");

        var calendarExpiryPreference = CalendarLeadExpiryService.GetPreference();

        _leadsHeading = new Label
        {
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White
        };

        _calendarExpiryLabel = new Label
        {
            FontSize = 14,
            TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center
        };

        _calendarExpiryStatusLabel = new Label
        {
            FontSize = 12,
            TextColor = Color.FromArgb("#AAAAAA"),
            VerticalTextAlignment = TextAlignment.Center
        };

        _calendarExpiryDaysEntry = new Entry
        {
            Text = calendarExpiryPreference.Days.ToString(),
            Keyboard = Keyboard.Numeric,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            HorizontalTextAlignment = TextAlignment.End,
            WidthRequest = 90,
            IsEnabled = calendarExpiryPreference.ExpireOverdueLeads
        };
        _calendarExpiryDaysEntry.Completed += OnCalendarExpiryDaysCommitted;
        _calendarExpiryDaysEntry.Unfocused += OnCalendarExpiryDaysCommitted;

        _calendarExpirySwitch = new Switch
        {
            IsToggled = calendarExpiryPreference.ExpireOverdueLeads,
            VerticalOptions = LayoutOptions.Center
        };
        _calendarExpirySwitch.Toggled += OnCalendarExpiryToggled;

        var calendarExpiryHeader = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        calendarExpiryHeader.Add(_calendarExpiryLabel, 0, 0);
        calendarExpiryHeader.Add(_calendarExpirySwitch, 1, 0);

        var calendarExpirySection = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    calendarExpiryHeader,
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        HorizontalOptions = LayoutOptions.End,
                        Children =
                        {
                            _calendarExpiryStatusLabel,
                            _calendarExpiryDaysEntry
                        }
                    }
                }
            }
        };

        Content = new ScrollView
        {
            Orientation = ScrollOrientation.Vertical,
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(30),
                Spacing = 16,
                Children =
                {
                    _leadsHeading,
                    calendarExpirySection
                }
            }
        };

        ApplyLocalizedStrings();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SettingsTitle;
        _leadsHeading.Text = AppStrings.LeadsSettingsHeading;
        _calendarExpiryLabel.Text = AppStrings.ExpireOverdueCalendarLeads;
        UpdateCalendarExpiryStatus();
    }

    private void OnCalendarExpiryToggled(object? sender, ToggledEventArgs e)
    {
        CalendarLeadExpiryService.SetEnabled(e.Value);
        _calendarExpiryDaysEntry.IsEnabled = e.Value;
        UpdateCalendarExpiryStatus();
    }

    private void OnCalendarExpiryDaysCommitted(object? sender, EventArgs e)
    {
        int days = int.TryParse(_calendarExpiryDaysEntry.Text, out int parsedDays)
            ? Math.Clamp(parsedDays, 0, 36500)
            : CalendarLeadExpiryPreference.Default.Days;
        CalendarLeadExpiryService.SetDays(days);
        _calendarExpiryDaysEntry.Text = days.ToString();
        UpdateCalendarExpiryStatus();
    }

    private void UpdateCalendarExpiryStatus()
    {
        var preference = CalendarLeadExpiryService.GetPreference();
        _calendarExpiryStatusLabel.Text = preference.ExpireOverdueLeads
            ? AppStrings.CalendarLeadExpiryOn(preference.Days)
            : AppStrings.CalendarLeadExpiryOff;
    }
}
