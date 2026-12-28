using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using NIM.ApplicationLayer;

namespace NIM.UI.Preview
{
    /// <summary>
    /// Renders one owner-aware NIM modal interaction with explicit semantic severity.
    /// </summary>
    public partial class PreviewDialogWindow : Window
    {
        /// <summary>
        /// Creates a visual dialog for a complete user-safe request.
        /// </summary>
        /// <param name="request">The localized modal interaction.</param>
        internal PreviewDialogWindow(PreviewDialogRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            InitializeComponent();
            Title = request.Title;
            DialogTitle.Text = request.Title;
            DialogMessage.Text = request.Message;
            SeverityText.Text = GetSeverityText(request.Severity);
            SeverityBorder.BorderBrush = GetSeverityBrush(request.Severity);
            CancelButton.Content = PreviewMessageCatalog.Get("Common_Action_Cancel");
            CancelButton.Visibility = request.RequiresConfirmation ? Visibility.Visible : Visibility.Collapsed;
            AcceptButton.Content = PreviewMessageCatalog.Get(
                request.RequiresConfirmation ? "Common_Action_Confirm" : "Common_Action_OK");
            AcceptButton.Style = (Style)FindResource(
                request.Severity == PreviewDialogSeverity.Destructive
                    ? "PreviewButtonDanger"
                    : "PreviewButtonPrimary");
        }

        private static string GetSeverityText(PreviewDialogSeverity severity)
        {
            switch (severity)
            {
                case PreviewDialogSeverity.Warning:
                case PreviewDialogSeverity.Destructive:
                    return PreviewMessageCatalog.Get("Common_Severity_Warning");
                case PreviewDialogSeverity.Error:
                    return PreviewMessageCatalog.Get("Common_Severity_Error");
                default:
                    return PreviewMessageCatalog.Get("Common_Severity_Information");
            }
        }

        private Brush GetSeverityBrush(PreviewDialogSeverity severity)
        {
            switch (severity)
            {
                case PreviewDialogSeverity.Warning:
                case PreviewDialogSeverity.Destructive:
                    return (Brush)FindResource("PreviewBrushWarning");
                case PreviewDialogSeverity.Error:
                    return (Brush)FindResource("PreviewBrushError");
                default:
                    return (Brush)FindResource("PreviewBrushInformation");
            }
        }

        private void AcceptButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                MessageScrollViewer.ScrollToTop();
                AcceptButton.Focus();
            }));

            #region Temporary code
            // TODO: Temporary code ¡ª remove once the resource dictionaries are consolidated.
            //¡ý
            if (Button_Background != null)
            {
                AcceptButton.Background = Button_Background; ;
                AcceptButton.BorderBrush = Button_BorderBrush;

                CancelButton.Background = Button_Background;
                CancelButton.BorderBrush = Button_BorderBrush;

                AcceptButton.Template = Button_Template;
                CancelButton.Template = Button_Template;

                CancelButton.Opacity = 0.7;
            }

            if (Button_Foreground != null)
            {
                AcceptButton.Foreground = Button_Foreground;
                CancelButton.Foreground = Button_Foreground;
            }
            #endregion
        }

        #region Temporary code
        // TODO: Temporary code ¡ª remove once the resource dictionaries are consolidated.
        //¡ý
        private static SolidColorBrush Button_Background = null;
        private static SolidColorBrush Button_BorderBrush = null;
        private static SolidColorBrush Button_Foreground = null;

        private static ControlTemplate Button_Template = null;

        public static void SetButtonColor(SolidColorBrush Background, SolidColorBrush BorderBrush, SolidColorBrush Foreground)
        {
            Button_Background = Background;
            Button_BorderBrush = BorderBrush;
            Button_Foreground = Foreground;

            var Template = new ControlTemplate(typeof(Button));
            var Chrome = new FrameworkElementFactory(typeof(Border), "Chrome");
            Chrome.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            Chrome.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            Chrome.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            Chrome.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            Chrome.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));

            var Presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            Presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            Presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            Presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
            Chrome.AppendChild(Presenter);

            Template.VisualTree = Chrome;

            var HoverBorder = new SolidColorBrush(Color.FromArgb(0xB3, BorderBrush.Color.R, BorderBrush.Color.G, BorderBrush.Color.B));
            HoverBorder.Freeze();

            var Hover = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            Hover.Setters.Add(new Setter(Border.BorderBrushProperty, HoverBorder) { TargetName = "Chrome" });
            Template.Triggers.Add(Hover);

            var Pressed = new Trigger { Property = Button.IsPressedProperty, Value = true };
            Pressed.Setters.Add(new Setter(Border.BackgroundProperty, HoverBorder) { TargetName = "Chrome" });
            Template.Triggers.Add(Pressed);

            var Disabled = new Trigger { Property = Button.IsEnabledProperty, Value = false };
            Disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
            Template.Triggers.Add(Disabled);

            Button_Template = Template;
        }
        #endregion
    }
}
