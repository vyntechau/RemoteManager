using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using RemoteManager.Core.Logging;
using Wpf.Ui.Controls;
using TextBlock = Wpf.Ui.Controls.TextBlock;
using UiMessageBoxResult = Wpf.Ui.Controls.MessageBoxResult;

namespace RemoteManager.App.Views;

/// <summary>
/// Fluent UI confirmation dialog provider using WPF-UI's native MessageBox component.
/// Provides Windows 11 Mica/Acrylic backdrops, Fluent buttons, and native Win32 window
/// layering to completely prevent RDP/VNC WinForms airspace occlusion.
/// </summary>
public static class ConfirmationDialog
{
    /// <summary>
    /// Displays a Fluent UI simple confirmation dialog (e.g. for closing tabs or disconnecting).
    /// </summary>
    public static async Task<bool> ShowSimpleAsync(
        Window? owner,
        string title,
        string message,
        string actionText = "Confirm",
        bool isDanger = true)
    {
        if (Application.Current != null && !Application.Current.Dispatcher.CheckAccess())
        {
            return await Application.Current.Dispatcher.InvokeAsync(() => ShowSimpleAsync(owner, title, message, actionText, isDanger)).Task.Unwrap();
        }

        LogEngine.Instance.Debug("UI", $"ConfirmationDialog.ShowSimpleAsync: title='{title}', action='{actionText}'");

        var parent = owner ?? Application.Current?.MainWindow;
        var uiMessageBox = new Wpf.Ui.Controls.MessageBox
        {
            Title = title,
            Content = message,
            PrimaryButtonText = actionText,
            PrimaryButtonAppearance = isDanger ? ControlAppearance.Danger : ControlAppearance.Primary,
            CloseButtonText = "Cancel",
            CloseButtonAppearance = ControlAppearance.Secondary,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        if (parent != null && parent.IsVisible)
        {
            uiMessageBox.Owner = parent;
        }
        else
        {
            uiMessageBox.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        var result = await uiMessageBox.ShowDialogAsync();
        return result == UiMessageBoxResult.Primary;
    }

    private static Brush GetBrushResource(string key, Brush fallback)
    {
        return Application.Current?.TryFindResource(key) as Brush ?? fallback;
    }

    /// <summary>
    /// Displays a Fluent UI confirm-with-name dialog where the user must type the exact item name.
    /// </summary>
    public static async Task<bool> ShowConfirmWithNameAsync(
        Window? owner,
        string title,
        string message,
        string itemName,
        string actionText = "Delete")
    {
        if (Application.Current != null && !Application.Current.Dispatcher.CheckAccess())
        {
            return await Application.Current.Dispatcher.InvokeAsync(() => ShowConfirmWithNameAsync(owner, title, message, itemName, actionText)).Task.Unwrap();
        }

        var expectedName = (itemName ?? string.Empty).Trim();
        LogEngine.Instance.Debug("UI", $"ConfirmationDialog.ShowConfirmWithNameAsync: title='{title}', itemName='{expectedName}', action='{actionText}'");

        var (dialog, _, _, _) = CreateConfirmWithNameDialog(owner, title, message, expectedName, actionText);
        return dialog.ShowDialog() == true;
    }

    internal static (Window Dialog, Wpf.Ui.Controls.TextBox InputBox, Wpf.Ui.Controls.Button ConfirmButton, Wpf.Ui.Controls.Button CancelButton) CreateConfirmWithNameDialog(
        Window? owner,
        string title,
        string message,
        string expectedName,
        string actionText = "Delete")
    {
        var parent = owner ?? Application.Current?.MainWindow;
        var secondaryBrush = GetBrushResource("TextFillColorSecondaryBrush", Brushes.Gray);
        var primaryBrush = GetBrushResource("TextFillColorPrimaryBrush", Brushes.White);
        var borderBrush = GetBrushResource("ControlElevationBorderBrush", new SolidColorBrush(Color.FromArgb(0x28, 0xFF, 0xFF, 0xFF)));
        var cardBgBrush = GetBrushResource("SubtleFillColorSecondaryBrush", new SolidColorBrush(Color.FromArgb(0x15, 0xFF, 0xFF, 0xFF)));
        var appBgBrush = GetBrushResource("ApplicationBackgroundBrush", new SolidColorBrush(Color.FromRgb(0x20, 0x20, 0x20)));

        var rootGrid = new Grid { Margin = new Thickness(24, 20, 24, 20), MinWidth = 390, MaxWidth = 460 };
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var contentPanel = new StackPanel();

        var headerBlock = new TextBlock
        {
            Text = title,
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 8),
            Foreground = primaryBrush
        };
        contentPanel.Children.Add(headerBlock);

        var messageBlock = new TextBlock
        {
            Text = message,
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 14),
            Foreground = secondaryBrush
        };
        contentPanel.Children.Add(messageBlock);

        var promptBlock = new TextBlock
        {
            Text = "Type the name below to confirm:",
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 6),
            Foreground = secondaryBrush
        };
        contentPanel.Children.Add(promptBlock);

        // Name display with copy button inside a subtle card
        var nameGrid = new Grid();
        nameGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        nameGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var nameBlock = new TextBlock
        {
            Text = expectedName,
            FontWeight = FontWeights.SemiBold,
            FontSize = 13,
            FontFamily = new FontFamily("Consolas, Cascadia Code, monospace"),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = primaryBrush
        };
        Grid.SetColumn(nameBlock, 0);
        nameGrid.Children.Add(nameBlock);

        var copyIcon = new SymbolIcon { Symbol = SymbolRegular.Copy24, FontSize = 14 };
        var copyBtn = new Wpf.Ui.Controls.Button
        {
            Icon = copyIcon,
            Appearance = ControlAppearance.Transparent,
            Height = 28,
            Width = 28,
            Padding = new Thickness(0),
            ToolTip = "Copy name to clipboard",
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center
        };
        copyBtn.Click += (s, e) =>
        {
            try
            {
                Clipboard.SetText(expectedName);
                copyIcon.Symbol = SymbolRegular.Checkmark24;
                copyIcon.Foreground = new SolidColorBrush(Color.FromRgb(0x10, 0x7C, 0x41));
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                timer.Tick += (ts, te) =>
                {
                    timer.Stop();
                    copyIcon.Symbol = SymbolRegular.Copy24;
                    copyIcon.Foreground = secondaryBrush;
                };
                timer.Start();
            }
            catch (Exception ex)
            {
                LogEngine.Instance.Error("UI", "Failed to copy item name to clipboard", ex);
            }
        };
        Grid.SetColumn(copyBtn, 1);
        nameGrid.Children.Add(copyBtn);

        var nameBorder = new Border
        {
            Background = cardBgBrush,
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 6, 10, 6),
            Child = nameGrid
        };
        contentPanel.Children.Add(nameBorder);

        var inputBox = new Wpf.Ui.Controls.TextBox
        {
            PlaceholderText = "Type the name to confirm...",
            Margin = new Thickness(0, 10, 0, 18),
            Height = 36
        };
        contentPanel.Children.Add(inputBox);

        Grid.SetRow(contentPanel, 0);
        rootGrid.Children.Add(contentPanel);

        // Footer action buttons (always visible; Delete enabled once name matches)
        var footerBorder = new Border
        {
            BorderThickness = new Thickness(0, 1, 0, 0),
            BorderBrush = borderBrush,
            Padding = new Thickness(0, 14, 0, 0)
        };

        var buttonPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var cancelButton = new Wpf.Ui.Controls.Button
        {
            Content = "Cancel",
            Appearance = ControlAppearance.Secondary,
            MinWidth = 96,
            Height = 32,
            Margin = new Thickness(0, 0, 8, 0),
            IsCancel = true,
            Cursor = Cursors.Hand
        };

        var confirmButton = new Wpf.Ui.Controls.Button
        {
            Content = actionText,
            Appearance = ControlAppearance.Danger,
            MinWidth = 104,
            Height = 32,
            IsEnabled = string.IsNullOrEmpty(expectedName),
            Cursor = Cursors.Hand
        };

        buttonPanel.Children.Add(cancelButton);
        buttonPanel.Children.Add(confirmButton);
        footerBorder.Child = buttonPanel;
        Grid.SetRow(footerBorder, 1);
        rootGrid.Children.Add(footerBorder);

        var dialog = new Window
        {
            Title = title,
            Content = rootGrid,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            Background = appBgBrush,
            WindowStartupLocation = parent != null && parent.IsVisible ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen
        };

        if (parent != null && parent.IsVisible)
        {
            dialog.Owner = parent;
        }

        cancelButton.Click += (s, e) =>
        {
            dialog.DialogResult = false;
            dialog.Close();
        };

        confirmButton.Click += (s, e) =>
        {
            if (confirmButton.IsEnabled)
            {
                dialog.DialogResult = true;
                dialog.Close();
            }
        };

        inputBox.TextChanged += (s, e) =>
        {
            var typed = inputBox.Text?.Trim() ?? string.Empty;
            confirmButton.IsEnabled = string.Equals(typed, expectedName, StringComparison.Ordinal);
        };

        inputBox.KeyDown += (s, e) =>
        {
            if (e.Key == Key.Enter && confirmButton.IsEnabled)
            {
                dialog.DialogResult = true;
                dialog.Close();
                e.Handled = true;
            }
        };

        dialog.Loaded += (s, e) =>
        {
            inputBox.Focus();
        };

        return (dialog, inputBox, confirmButton, cancelButton);
    }
}
