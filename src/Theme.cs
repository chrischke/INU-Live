using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace INULive
{
    // Goldener Ring, blau schimmernder Grund, Nieten an den Ecken.
    public static class Theme
    {
        public static readonly Brush Field = Solid("#0C1226"), Text = Solid("#FBF3DC"), Muted = Solid("#A9B4D0"),
            Accent = Solid("#F6C945"), Bad = Solid("#FF9466"), Good = Solid("#9ADB7C"), Bronze = Solid("#8A5E22");
        public static readonly Brush Gold = Linear("#FFE98A", "#F0B72F", "#A8661A", "#E9AE35");
        static readonly Brush TitleGold = Vertical("#FFF0A0", "#F9CC45", "#DB8E22");
        // Licht oben links, Braun unten rechts
        public static readonly Brush Back = Radial(new Point(0.2, 0), 1.25, "#34487F", "#1B2650", "#10152C", "#1C1315");
        public static readonly FontFamily Body = new FontFamily("Segoe UI"), Heading = new FontFamily("Palatino Linotype, Constantia, Georgia");

        static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
        static Brush Solid(string hex) { var b = new SolidColorBrush(C(hex)); b.Freeze(); return b; }
        static GradientStopCollection Stops(string[] colors)
        {
            var s = new GradientStopCollection();
            for (int i = 0; i < colors.Length; i++) s.Add(new GradientStop(C(colors[i]), i / (double)(colors.Length - 1)));
            return s;
        }
        static Brush Linear(params string[] colors) { var b = new LinearGradientBrush(Stops(colors), new Point(0, 0), new Point(0.35, 1)); b.Freeze(); return b; }
        static Brush Vertical(params string[] colors) { var b = new LinearGradientBrush(Stops(colors), 90); b.Freeze(); return b; }
        static Brush Radial(Point center, double radius, params string[] colors)
        {
            var b = new RadialGradientBrush(Stops(colors)) { Center = center, GradientOrigin = center, RadiusX = radius, RadiusY = radius }; b.Freeze(); return b;
        }

        public static TextBlock Label(string text, double size, Brush color)
        {
            return new TextBlock { Text = text, FontSize = size, Foreground = color, TextWrapping = TextWrapping.Wrap };
        }

        public static TextBlock Title(string text, double size)
        {
            return new TextBlock
            {
                Text = text, FontSize = size, FontFamily = Heading, FontWeight = FontWeights.Bold, Foreground = TitleGold, VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect { Color = C("#5A1A08"), BlurRadius = 3, ShadowDepth = 1.2, Opacity = 1 }
            };
        }

        public static Button Button(string text, string tip, Action click)
        {
            var button = new Button { Content = text, ToolTip = tip };
            System.Windows.Automation.AutomationProperties.SetName(button, tip ?? text);
            button.Click += delegate { click(); };
            return button;
        }

        public static TextBox Box(string text)
        {
            return new TextBox { Text = text, Padding = new Thickness(5, 4, 5, 4) };
        }

        // Rahmen mit Goldkante und vier Nieten; außen bleibt etwas Platz für die Nieten.
        public static FrameworkElement Frame(UIElement content)
        {
            var grid = new Grid();
            grid.Children.Add(new Border
            {
                Margin = new Thickness(5), CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(3), BorderBrush = Gold, Background = Back,
                Child = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), BorderBrush = Solid("#4A2C0E"), Child = content }
            });
            foreach (var h in new[] { HorizontalAlignment.Left, HorizontalAlignment.Right })
                foreach (var v in new[] { VerticalAlignment.Top, VerticalAlignment.Bottom })
                    grid.Children.Add(new System.Windows.Shapes.Ellipse
                    {
                        Width = 13, Height = 13, Margin = new Thickness(2), HorizontalAlignment = h, VerticalAlignment = v, IsHitTestVisible = false,
                        Stroke = Solid("#4A2C0E"), StrokeThickness = 1, Fill = Radial(new Point(0.35, 0.3), 0.8, "#FFF0A8", "#EBAF30", "#8A4F12")
                    });
            return grid;
        }

        // Gemeinsame Grundeinstellung beider Fenster
        public static void Apply(Window w)
        {
            w.WindowStyle = WindowStyle.None; w.AllowsTransparency = true; w.Background = Brushes.Transparent;
            w.FontFamily = Body; w.Foreground = Text; w.UseLayoutRounding = true;
            w.Icon = Picture(64);
            w.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Styles));
        }

        public static DockPanel Header(Window w, string text, UIElement right)
        {
            var header = new DockPanel { Background = Brushes.Transparent, Margin = new Thickness(10, 8, 10, 4), Cursor = Cursors.SizeAll };
            header.MouseLeftButtonDown += delegate { w.DragMove(); };
            DockPanel.SetDock(right, Dock.Right); header.Children.Add(right);
            var emblem = new Image { Source = Picture(64), Width = 30, Height = 30, Margin = new Thickness(0, 0, 8, 0) };
            RenderOptions.SetBitmapScalingMode(emblem, BitmapScalingMode.HighQuality);
            DockPanel.SetDock(emblem, Dock.Left); header.Children.Add(emblem);
            header.Children.Add(Title(text, 17));
            return header;
        }

        // Eigenes Emblem: Ring als Sprechblase, darüber INU in Gold. Klein (Symbol neben der Uhr) zählen nur die Buchstaben.
        public static BitmapSource Picture(int size)
        {
            bool tiny = size <= 24;
            var v = new DrawingVisual();
            using (var d = v.RenderOpen())
            {
                d.PushTransform(new ScaleTransform(size / 64.0, size / 64.0));
                var dark = new Pen(Solid("#3A1F08"), 1.2);
                if (tiny)
                    d.DrawRoundedRectangle(Linear("#3F5696", "#18204A"), new Pen(Solid("#EBAF30"), 4), new Rect(2, 6, 60, 52), 10, 10);
                else
                {
                    var stud = Radial(new Point(0.35, 0.3), 0.8, "#FFF0A8", "#EBAF30", "#8A4F12");
                    foreach (var p in new[] { new Point(10, 10), new Point(54, 10), new Point(54, 50) }) d.DrawEllipse(stud, dark, p, 4.4, 4.4);
                    d.DrawGeometry(Gold, dark, Geometry.Parse("M 12,40 L 5,62 L 30,55 Z")); // Spitze der Sprechblase
                    d.DrawEllipse(Gold, dark, new Point(32, 30), 28, 28);
                    d.DrawEllipse(Radial(new Point(0.3, 0.2), 0.95, "#A9BEEB", "#3F5696", "#18204A", "#24161A"), dark, new Point(32, 30), 23.5, 23.5);
                }
#pragma warning disable 618
                var text = new FormattedText("INU", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(tiny ? new FontFamily("Arial") : Heading, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 39, Brushes.White);
#pragma warning restore 618
                var g = text.BuildGeometry(new Point(0, 0));
                var b = g.Bounds;
                double width = tiny ? 50 : 57, height = tiny ? 32 : 27, x = width / b.Width, y = height / b.Height; // schmal und hoch, damit es groß wirkt
                g.Transform = new MatrixTransform(x, 0, 0, y, 32 - x * (b.X + b.Width / 2), (tiny ? 32 : 30) - y * (b.Y + b.Height / 2));
                if (!tiny)
                {
                    d.DrawGeometry(null, new Pen(Solid("#5E1607"), 5.4) { LineJoin = PenLineJoin.Round }, g);
                    d.DrawGeometry(null, new Pen(Solid("#E8661E"), 2) { LineJoin = PenLineJoin.Round }, g);
                }
                d.DrawGeometry(Linear("#FFF59A", "#FFD93B", "#F2A51E"), null, g);
            }
            var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(v); bmp.Freeze();
            return bmp;
        }

        public static void WritePng(Stream to, int size)
        {
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(Picture(size))); e.Save(to);
        }

        // Schreibt das Programmsymbol (PNG-Bilder in einer ICO-Datei)
        public static void WriteIcon(string file)
        {
            int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
            var images = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++)
                using (var m = new MemoryStream()) { WritePng(m, sizes[i]); images[i] = m.ToArray(); }
            using (var w = new BinaryWriter(File.Create(file)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    byte s = (byte)(sizes[i] == 256 ? 0 : sizes[i]);
                    w.Write(s); w.Write(s); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(images[i].Length); w.Write(offset);
                    offset += images[i].Length;
                }
                foreach (var image in images) w.Write(image);
            }
        }

        const string Styles = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <SolidColorBrush x:Key='Bronze' Color='#A87830'/>
  <SolidColorBrush x:Key='Bright' Color='#FFE07A'/>
  <SolidColorBrush x:Key='Ivory' Color='#FBF3DC'/>
  <SolidColorBrush x:Key='Deep' Color='#0C1226'/>
  <LinearGradientBrush x:Key='Plate' StartPoint='0,0' EndPoint='0,1'><GradientStop Color='#3D5394' Offset='0'/><GradientStop Color='#1B2553' Offset='1'/></LinearGradientBrush>
  <LinearGradientBrush x:Key='Metal' StartPoint='0,0' EndPoint='0,1'><GradientStop Color='#FFE98A' Offset='0'/><GradientStop Color='#E3A52C' Offset='0.5'/><GradientStop Color='#9A5E1A' Offset='1'/></LinearGradientBrush>
  <Style TargetType='Button'>
    <Setter Property='Foreground' Value='#FFE07A'/><Setter Property='MinHeight' Value='28'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' Background='{StaticResource Plate}' BorderBrush='{StaticResource Bronze}' BorderThickness='1.5' CornerRadius='5'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' Margin='10,3,10,4'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Bright}'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Bright}'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='{StaticResource Deep}'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='TextBox'>
    <Setter Property='Foreground' Value='{StaticResource Ivory}'/><Setter Property='CaretBrush' Value='#FFE07A'/><Setter Property='SelectionBrush' Value='#E3A52C'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
      <Border x:Name='b' Background='{StaticResource Deep}' BorderBrush='{StaticResource Bronze}' BorderThickness='1' CornerRadius='4' Padding='{TemplateBinding Padding}'><ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='{TemplateBinding VerticalContentAlignment}'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Bright}'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='PasswordBox'>
    <Setter Property='Foreground' Value='{StaticResource Ivory}'/><Setter Property='CaretBrush' Value='#FFE07A'/><Setter Property='Padding' Value='5,4'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='PasswordBox'>
      <Border x:Name='b' Background='{StaticResource Deep}' BorderBrush='{StaticResource Bronze}' BorderThickness='1' CornerRadius='4' Padding='{TemplateBinding Padding}'><ScrollViewer x:Name='PART_ContentHost'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Bright}'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='CheckBox'>
    <Setter Property='Foreground' Value='{StaticResource Ivory}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <StackPanel Orientation='Horizontal' Background='Transparent'>
        <Border x:Name='b' Width='16' Height='16' CornerRadius='3' Background='{StaticResource Deep}' BorderBrush='{StaticResource Bronze}' BorderThickness='1.5' VerticalAlignment='Center'><Path x:Name='m' Data='M 2.5,6.5 L 5.5,10 L 11,2.5' Stroke='{StaticResource Bright}' StrokeThickness='2.4' Visibility='Hidden'/></Border>
        <ContentPresenter Margin='7,0,0,0' VerticalAlignment='Center'/></StackPanel>
      <ControlTemplate.Triggers>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='m' Property='Visibility' Value='Visible'/></Trigger>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Bright}'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Bright}'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.55'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='RadioButton'>
    <Setter Property='Foreground' Value='{StaticResource Ivory}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'>
      <StackPanel Orientation='Horizontal' Background='Transparent'>
        <Grid Width='17' Height='17' VerticalAlignment='Center'><Ellipse x:Name='b' Fill='{StaticResource Deep}' Stroke='{StaticResource Bronze}' StrokeThickness='1.5'/><Ellipse x:Name='m' Width='9' Height='9' Fill='{StaticResource Metal}' Visibility='Hidden'/></Grid>
        <ContentPresenter Margin='7,0,0,0' VerticalAlignment='Center'/></StackPanel>
      <ControlTemplate.Triggers>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='m' Property='Visibility' Value='Visible'/></Trigger>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Stroke' Value='{StaticResource Bright}'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='Stroke' Value='{StaticResource Bright}'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='ComboBoxItem'>
    <Setter Property='Foreground' Value='{StaticResource Ivory}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'>
      <Border x:Name='b' Background='Transparent' Padding='8,4'><ContentPresenter/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='#34487F'/><Setter Property='Foreground' Value='#FFE07A'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='ComboBox'>
    <Setter Property='Foreground' Value='{StaticResource Ivory}'/><Setter Property='MinHeight' Value='28'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'>
      <Grid>
        <ToggleButton Focusable='False' ClickMode='Press' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
          <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='Transparent'/></ControlTemplate></ToggleButton.Template></ToggleButton>
        <Border x:Name='b' IsHitTestVisible='False' Background='{StaticResource Plate}' BorderBrush='{StaticResource Bronze}' BorderThickness='1.5' CornerRadius='5'>
          <DockPanel><Path DockPanel.Dock='Right' Data='M 0,0 L 4.5,5 L 9,0 Z' Fill='{StaticResource Metal}' VerticalAlignment='Center' Margin='4,0,9,0'/>
            <ContentPresenter Margin='9,3,0,4' VerticalAlignment='Center' Content='{TemplateBinding SelectionBoxItem}'/></DockPanel></Border>
        <Popup x:Name='PART_Popup' IsOpen='{TemplateBinding IsDropDownOpen}' Placement='Bottom' AllowsTransparency='True' Focusable='False'>
          <Border Background='#10183A' BorderBrush='{StaticResource Metal}' BorderThickness='1.5' CornerRadius='4' MinWidth='{TemplateBinding ActualWidth}' MaxHeight='340'><ScrollViewer VerticalScrollBarVisibility='Auto'><ItemsPresenter/></ScrollViewer></Border></Popup>
      </Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Bright}'/></Trigger>
        <Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{StaticResource Bright}'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Quiet' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='10'/><Setter Property='MinWidth' Value='10'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
      <Border Background='#66080C1C' CornerRadius='5'><Track x:Name='PART_Track' IsDirectionReversed='True'>
        <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Style='{StaticResource Quiet}'/></Track.DecreaseRepeatButton>
        <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Style='{StaticResource Quiet}'/></Track.IncreaseRepeatButton>
        <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='{StaticResource Bronze}' CornerRadius='4' Margin='1.5'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
      </Track></Border></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='Slider'>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
      <Grid Height='20' Background='Transparent'><Border Height='5' CornerRadius='2.5' Background='{StaticResource Deep}' BorderBrush='{StaticResource Bronze}' BorderThickness='1'/>
        <Track x:Name='PART_Track'>
          <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Style='{StaticResource Quiet}'/></Track.DecreaseRepeatButton>
          <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Style='{StaticResource Quiet}'/></Track.IncreaseRepeatButton>
          <Track.Thumb><Thumb Width='16' Height='16'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Fill='{StaticResource Metal}' Stroke='#4A2C0E'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid>
      </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='ToolTip'><Setter Property='Background' Value='#10183A'/><Setter Property='Foreground' Value='{StaticResource Ivory}'/><Setter Property='BorderBrush' Value='{StaticResource Bronze}'/></Style>
</ResourceDictionary>";
    }
}
