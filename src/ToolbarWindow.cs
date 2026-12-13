using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace MythicPen
{
    /// <summary>One thing the user can do. Makes both a toolbar button and a Ctrl+Alt shortcut.</summary>
    public sealed class Command
    {
        public string Name, Hint, Icon, Group, KeyLabel;
        public Key Key;
        public bool FilledIcon, HasShortcut = true;
        public Action Run;
        public Func<bool> IsOn = () => false;
        public Func<bool> IsEnabled = () => true;
    }

    public sealed class ToolbarWindow : Window
    {
        readonly Studio _studio;
        readonly List<Action> _sync = new List<Action>();
        readonly FrameworkElement _root;
        readonly TextBlock _status;
        readonly IntPtr _handle;
        Action _statusClick;

        public event Action HideRequested;

        public ToolbarWindow(Studio studio, IList<Command> commands)
        {
            _studio = studio;
            Title = "Mythic Pen";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = null;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.Manual;

            _root = (FrameworkElement)XamlReader.Parse(Layout);
            Content = _root;
            foreach (string group in new[] { "Tools", "Actions" })
            {
                Panel panel = Find<Panel>(group);
                foreach (Command command in commands)
                    if (command.Group == group) panel.Children.Add(MakeButton(command));
            }
            MakeSwatches(Find<Panel>("Colours"));

            Slider size = Find<Slider>("Size");
            TextBlock sizeLabel = Find<TextBlock>("SizeLabel");
            size.Minimum = Studio.MinSize;
            size.Maximum = Studio.MaxSize;
            size.ValueChanged += delegate { _studio.SetSize(size.Value); };
            _sync.Add(delegate { size.Value = _studio.Size; sizeLabel.Text = "Size " + _studio.Size; });

            Find<FrameworkElement>("Header").MouseLeftButtonDown += delegate { DragMove(); };
            Find<Button>("Hide").Click += delegate { if (HideRequested != null) HideRequested(); };
            _status = Find<TextBlock>("Status");
            _status.MouseLeftButtonUp += delegate { if (_statusClick != null) _statusClick(); };

            _handle = new WindowInteropHelper(this).EnsureHandle();
            Win.HideFromAltTab(_handle);
            Win.SetNoActivate(_handle, true);
            studio.Changed += Sync;
            Sync();
        }

        public IntPtr Handle { get { return _handle; } }

        T Find<T>(string name) where T : class { return (T)_root.FindName(name); }

        public void Sync() { foreach (Action action in _sync) action(); }

        public void SetStatus(string text, Action click)
        {
            _status.Text = text;
            _status.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
            _statusClick = click;
            _status.Cursor = click == null ? Cursors.Arrow : Cursors.Hand;
            _status.TextDecorations = click == null ? null : TextDecorations.Underline;
        }

        /// <summary>Right side, clear of most apps' menus. Also used to rescue the toolbar when a screen goes away.</summary>
        public void PlaceOnScreen(bool reset)
        {
            UpdateLayout();
            Rect area = SystemParameters.WorkArea;
            if (reset)
            {
                Left = area.Right - ActualWidth - 8;
                Top = Math.Max(area.Top, area.Top + (area.Height - ActualHeight) / 2);
                return;
            }
            double right = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth;
            double bottom = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight;
            if (Left + 40 > right || Top + 40 > bottom || Left + ActualWidth < SystemParameters.VirtualScreenLeft + 40 || Top < SystemParameters.VirtualScreenTop)
                PlaceOnScreen(true);
        }

        ButtonBase MakeButton(Command command)
        {
            Path icon = new Path
            {
                Data = System.Windows.Media.Geometry.Parse(command.Icon),
                Width = 20, Height = 20, StrokeThickness = 1.6,
                StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            };
            Binding foreground = new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ButtonBase), 1) };
            icon.SetBinding(Shape.StrokeProperty, foreground);
            if (command.FilledIcon) icon.SetBinding(Shape.FillProperty, foreground);

            StackPanel content = new StackPanel();
            content.Children.Add(icon);
            content.Children.Add(new TextBlock { Text = command.Name, FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) });

            ToggleButton button = new ToggleButton { Content = content, Style = (Style)_root.FindResource("Tool") };
            AutomationProperties.SetName(button, command.Name);
            button.Click += delegate { command.Run(); Sync(); };
            _sync.Add(delegate
            {
                button.IsChecked = command.IsOn();
                button.IsEnabled = command.IsEnabled();
                button.ToolTip = command.Hint + (command.HasShortcut ? "\nCtrl+Alt+" + command.KeyLabel : "");
            });
            return button;
        }

        void MakeSwatches(Panel panel)
        {
            string[] names = { "Red", "Gold", "Green", "Blue", "Black", "White" };
            for (int i = 0; i < Studio.Palette.Length; i++)
            {
                Color color = Studio.Palette[i];
                ToggleButton swatch = MakeSwatch(names[i], new SolidColorBrush(color));
                swatch.Click += delegate { _studio.SetColor(color); Sync(); };
                _sync.Add(delegate { swatch.IsChecked = _studio.Color == color; });
                panel.Children.Add(swatch);
            }
            LinearGradientBrush rainbow = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            Color[] stops = { Colors.Red, Colors.Gold, Colors.LimeGreen, Colors.DeepSkyBlue, Colors.Magenta };
            for (int i = 0; i < stops.Length; i++) rainbow.GradientStops.Add(new GradientStop(stops[i], i / 4.0));
            ToggleButton any = MakeSwatch("Any colour", rainbow);
            any.Click += delegate { PickAnyColour(); Sync(); };
            _sync.Add(delegate
            {
                bool custom = Array.IndexOf(Studio.Palette, _studio.Color) < 0;
                any.IsChecked = custom;
                any.Background = custom ? (Brush)new SolidColorBrush(_studio.Color) : rainbow;
            });
            panel.Children.Add(any);
        }

        ToggleButton MakeSwatch(string name, Brush brush)
        {
            ToggleButton swatch = new ToggleButton { Background = brush, ToolTip = name, Style = (Style)_root.FindResource("Swatch") };
            AutomationProperties.SetName(swatch, name);
            return swatch;
        }

        sealed class DialogOwner : System.Windows.Forms.IWin32Window
        {
            public IntPtr Handle { get; set; }
        }

        void PickAnyColour()
        {
            Color now = _studio.Color;
            using (System.Windows.Forms.ColorDialog dialog = new System.Windows.Forms.ColorDialog())
            {
                dialog.FullOpen = true;
                dialog.Color = System.Drawing.Color.FromArgb(now.R, now.G, now.B);
                if (dialog.ShowDialog(new DialogOwner { Handle = _handle }) == System.Windows.Forms.DialogResult.OK)
                    _studio.SetColor(Color.FromRgb(dialog.Color.R, dialog.Color.G, dialog.Color.B));
            }
        }

        const string Layout = @"
<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Background='#FF1C1330' BorderBrush='#FF4A3675' BorderThickness='1' CornerRadius='14' Padding='6' Margin='8' Width='158'
        TextElement.Foreground='#FFE9E2F8' TextElement.FontFamily='Segoe UI' UseLayoutRounding='True'>
  <Border.Effect><DropShadowEffect BlurRadius='10' ShadowDepth='1' Opacity='0.45'/></Border.Effect>
  <Border.Resources>
    <ControlTemplate x:Key='Face' TargetType='ButtonBase'>
      <Border x:Name='Box' Background='{TemplateBinding Background}' CornerRadius='8'>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
      </Border>
    </ControlTemplate>
    <Style x:Key='Tool' TargetType='ToggleButton'>
      <Setter Property='Width' Value='68'/><Setter Property='Height' Value='42'/><Setter Property='Margin' Value='2'/>
      <Setter Property='Background' Value='Transparent'/><Setter Property='Foreground' Value='#FFE9E2F8'/>
      <Setter Property='Focusable' Value='False'/><Setter Property='Template' Value='{StaticResource Face}'/>
      <Style.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter Property='Background' Value='#FF35265A'/></Trigger>
        <Trigger Property='IsChecked' Value='True'>
          <Setter Property='Background' Value='#FFE8B84A'/><Setter Property='Foreground' Value='#FF1C1330'/>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.35'/></Trigger>
      </Style.Triggers>
    </Style>
    <Style x:Key='Swatch' TargetType='ToggleButton'>
      <Setter Property='Width' Value='20'/><Setter Property='Height' Value='20'/><Setter Property='Focusable' Value='False'/>
      <Setter Property='Template'><Setter.Value>
        <ControlTemplate TargetType='ToggleButton'>
          <Grid Background='Transparent'>
            <Ellipse x:Name='Ring' Stroke='#FF6B589A' StrokeThickness='1' Margin='1'/>
            <Ellipse x:Name='Dot' Fill='{TemplateBinding Background}' Margin='2'/>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Ring' Property='Stroke' Value='White'/></Trigger>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='Ring' Property='Stroke' Value='#FFE8B84A'/><Setter TargetName='Ring' Property='StrokeThickness' Value='2'/>
              <Setter TargetName='Ring' Property='Margin' Value='0'/><Setter TargetName='Dot' Property='Margin' Value='4'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value></Setter>
    </Style>
    <Style x:Key='Groove' TargetType='RepeatButton'>
      <Setter Property='Focusable' Value='False'/>
      <Setter Property='Template'><Setter.Value>
        <ControlTemplate TargetType='RepeatButton'>
          <Border Background='Transparent'><Border Height='4' CornerRadius='2' Background='{TemplateBinding Background}'/></Border>
        </ControlTemplate>
      </Setter.Value></Setter>
    </Style>
  </Border.Resources>
  <StackPanel>
    <DockPanel x:Name='Header' Background='Transparent' Cursor='SizeAll' Margin='6,2,2,4'>
      <Button x:Name='Hide' DockPanel.Dock='Right' Width='24' Height='22' Cursor='Arrow' Focusable='False' Background='Transparent'
              Template='{StaticResource Face}' ToolTip='Hide to the icon near the clock' AutomationProperties.Name='Hide toolbar'>
        <Path Data='M0,0 L10,0' Stroke='#FFE9E2F8' StrokeThickness='1.6' StrokeStartLineCap='Round' StrokeEndLineCap='Round'/>
      </Button>
      <TextBlock Text='Mythic Pen' FontWeight='SemiBold' FontSize='13' Foreground='#FFE8B84A' VerticalAlignment='Center'/>
    </DockPanel>
    <WrapPanel x:Name='Tools'/>
    <Border Height='1' Background='#FF3A2A60' Margin='6,5'/>
    <UniformGrid x:Name='Colours' Rows='1' Margin='1,2'/>
    <TextBlock x:Name='SizeLabel' FontSize='10' Margin='6,5,0,0' Opacity='0.8'/>
    <Slider x:Name='Size' Margin='6,0,6,2' Height='20' Focusable='False' IsMoveToPointEnabled='True' AutomationProperties.Name='Size'>
      <Slider.Template>
        <ControlTemplate TargetType='Slider'>
          <Track x:Name='PART_Track'>
            <Track.DecreaseRepeatButton><RepeatButton Style='{StaticResource Groove}' Background='#FFE8B84A' Command='Slider.DecreaseLarge'/></Track.DecreaseRepeatButton>
            <Track.IncreaseRepeatButton><RepeatButton Style='{StaticResource Groove}' Background='#FF3A2A60' Command='Slider.IncreaseLarge'/></Track.IncreaseRepeatButton>
            <Track.Thumb><Thumb Focusable='False'><Thumb.Template>
              <ControlTemplate TargetType='Thumb'><Ellipse Width='14' Height='14' Fill='#FFE9E2F8'/></ControlTemplate>
            </Thumb.Template></Thumb></Track.Thumb>
          </Track>
        </ControlTemplate>
      </Slider.Template>
    </Slider>
    <Border Height='1' Background='#FF3A2A60' Margin='6,5'/>
    <WrapPanel x:Name='Actions'/>
    <TextBlock x:Name='Status' Visibility='Collapsed' TextWrapping='Wrap' FontSize='11' Margin='6,5,6,3' Foreground='#FFE8B84A'/>
  </StackPanel>
</Border>";
    }
}
