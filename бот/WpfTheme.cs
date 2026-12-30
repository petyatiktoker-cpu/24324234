using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace StalcraftAuctionHelper
{
    internal static class WpfTheme
    {
        public static readonly SolidColorBrush BgWindow = Freeze("#0C0F14");
        public static readonly SolidColorBrush BgSidebar = Freeze("#11161F");
        public static readonly SolidColorBrush BgHeader = Freeze("#10141C");
        public static readonly SolidColorBrush BgCard = Freeze("#161C27");
        public static readonly SolidColorBrush BgCardAlt = Freeze("#1E2635");
        public static readonly SolidColorBrush BgInput = Freeze("#0B0E14");
        public static readonly SolidColorBrush BorderSubtle = Freeze("#263042");
        public static readonly SolidColorBrush TextPrimary = Freeze("#F0F4F8");
        public static readonly SolidColorBrush TextSecondary = Freeze("#9AA6BA");
        public static readonly SolidColorBrush TextMuted = Freeze("#66738A");
        public static readonly SolidColorBrush Amber = Freeze("#F2B632");
        public static readonly SolidColorBrush AmberDark = Freeze("#2B2314");
        public static readonly SolidColorBrush Gold = Freeze("#F2B632");
        public static readonly SolidColorBrush GoldHover = Freeze("#F7C652");
        public static readonly SolidColorBrush Green = Freeze("#2EB86C");
        public static readonly SolidColorBrush Red = Freeze("#D9484E");
        public static readonly SolidColorBrush Blue = Freeze("#3B82F6");

        private static SolidColorBrush Freeze(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public static ResourceDictionary BuildResources()
        {
            const string xaml = @"
<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">

  <SolidColorBrush x:Key=""BgInput"" Color=""#0B0E14""/>
  <SolidColorBrush x:Key=""BgCard"" Color=""#161C27""/>
  <SolidColorBrush x:Key=""BgCardAlt"" Color=""#1E2635""/>
  <SolidColorBrush x:Key=""BorderSubtle"" Color=""#283246""/>
  <SolidColorBrush x:Key=""BorderFocus"" Color=""#E89E2C""/>
  <SolidColorBrush x:Key=""TextPrimary"" Color=""#F0F4F8""/>
  <SolidColorBrush x:Key=""TextSecondary"" Color=""#9AA6BA""/>
  <SolidColorBrush x:Key=""TextMuted"" Color=""#66738A""/>
  <SolidColorBrush x:Key=""{x:Static SystemColors.ControlBrushKey}"" Color=""#0B0E14""/>

  <!-- TextBox -->
  <Style TargetType=""TextBox"">
    <Setter Property=""Background"" Value=""{StaticResource BgInput}""/>
    <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
    <Setter Property=""CaretBrush"" Value=""#E89E2C""/>
    <Setter Property=""BorderBrush"" Value=""{StaticResource BorderSubtle}""/>
    <Setter Property=""BorderThickness"" Value=""1""/>
    <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    <Setter Property=""FontSize"" Value=""13""/>
    <Setter Property=""Height"" Value=""36""/>
    <Setter Property=""Padding"" Value=""10,0""/>
    <Setter Property=""VerticalContentAlignment"" Value=""Center""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""TextBox"">
          <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}""
                  BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""7"">
            <ScrollViewer x:Name=""PART_ContentHost"" Margin=""{TemplateBinding Padding}"" VerticalAlignment=""{TemplateBinding VerticalContentAlignment}""/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property=""IsMouseOver"" Value=""True"">
              <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#3D4D6B""/>
            </Trigger>
            <Trigger Property=""IsKeyboardFocused"" Value=""True"">
              <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""{StaticResource BorderFocus}""/>
            </Trigger>
            <Trigger Property=""IsEnabled"" Value=""False"">
              <Setter Property=""Opacity"" Value=""0.5""/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- PasswordBox -->
  <Style TargetType=""PasswordBox"">
    <Setter Property=""Background"" Value=""{StaticResource BgInput}""/>
    <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
    <Setter Property=""CaretBrush"" Value=""#E89E2C""/>
    <Setter Property=""BorderBrush"" Value=""{StaticResource BorderSubtle}""/>
    <Setter Property=""BorderThickness"" Value=""1""/>
    <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    <Setter Property=""FontSize"" Value=""13""/>
    <Setter Property=""Height"" Value=""36""/>
    <Setter Property=""Padding"" Value=""10,0""/>
    <Setter Property=""VerticalContentAlignment"" Value=""Center""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""PasswordBox"">
          <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}""
                  BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""7"">
            <ScrollViewer x:Name=""PART_ContentHost"" Margin=""{TemplateBinding Padding}"" VerticalAlignment=""{TemplateBinding VerticalContentAlignment}""/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property=""IsKeyboardFocused"" Value=""True"">
              <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""{StaticResource BorderFocus}""/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Buttons -->
  <Style TargetType=""Button"">
    <Setter Property=""Background"" Value=""#1E2635""/>
    <Setter Property=""Foreground"" Value=""#F0F4F8""/>
    <Setter Property=""BorderBrush"" Value=""#2E394F""/>
    <Setter Property=""BorderThickness"" Value=""1""/>
    <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    <Setter Property=""FontSize"" Value=""12.5""/>
    <Setter Property=""FontWeight"" Value=""SemiBold""/>
    <Setter Property=""Height"" Value=""36""/>
    <Setter Property=""Padding"" Value=""12,0""/>
    <Setter Property=""Cursor"" Value=""Hand""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""Button"">
          <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}""
                  BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""7"" Padding=""{TemplateBinding Padding}"">
            <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property=""IsMouseOver"" Value=""True"">
              <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.88""/>
            </Trigger>
            <Trigger Property=""IsPressed"" Value=""True"">
              <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.75""/>
            </Trigger>
            <Trigger Property=""IsEnabled"" Value=""False"">
              <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.45""/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key=""BtnBlue"" TargetType=""Button"" BasedOn=""{StaticResource {x:Type Button}}"">
    <Setter Property=""Background"" Value=""#3B82F6""/>
    <Setter Property=""BorderThickness"" Value=""0""/>
    <Setter Property=""Foreground"" Value=""#FFFFFF""/>
  </Style>

  <Style x:Key=""BtnGreen"" TargetType=""Button"" BasedOn=""{StaticResource {x:Type Button}}"">
    <Setter Property=""Background"" Value=""#2EB86C""/>
    <Setter Property=""BorderThickness"" Value=""0""/>
    <Setter Property=""Foreground"" Value=""#FFFFFF""/>
  </Style>

  <Style x:Key=""BtnRed"" TargetType=""Button"" BasedOn=""{StaticResource {x:Type Button}}"">
    <Setter Property=""Background"" Value=""#D9484E""/>
    <Setter Property=""BorderThickness"" Value=""0""/>
    <Setter Property=""Foreground"" Value=""#FFFFFF""/>
  </Style>

  <Style x:Key=""BtnAmber"" TargetType=""Button"" BasedOn=""{StaticResource {x:Type Button}}"">
    <Setter Property=""Background"" Value=""#3A2A12""/>
    <Setter Property=""BorderBrush"" Value=""#E89E2C""/>
    <Setter Property=""Foreground"" Value=""#E89E2C""/>
  </Style>

  <Style x:Key=""BtnGhost"" TargetType=""Button"" BasedOn=""{StaticResource {x:Type Button}}"">
    <Setter Property=""Background"" Value=""#1B212D""/>
    <Setter Property=""BorderBrush"" Value=""#2A3242""/>
    <Setter Property=""BorderThickness"" Value=""1""/>
    <Setter Property=""Foreground"" Value=""#DCE3EE""/>
  </Style>

  <Style x:Key=""BtnGold"" TargetType=""Button"" BasedOn=""{StaticResource {x:Type Button}}"">
    <Setter Property=""Background"" Value=""#F2B632""/>
    <Setter Property=""BorderThickness"" Value=""0""/>
    <Setter Property=""Foreground"" Value=""#11141B""/>
    <Setter Property=""FontWeight"" Value=""Bold""/>
  </Style>

  <Style x:Key=""ChkGold"" TargetType=""CheckBox"">
    <Setter Property=""Foreground"" Value=""#DCE3EE""/>
    <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    <Setter Property=""FontSize"" Value=""12.5""/>
    <Setter Property=""Cursor"" Value=""Hand""/>
    <Setter Property=""VerticalAlignment"" Value=""Center""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""CheckBox"">
          <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
            <Border x:Name=""track"" Width=""38"" Height=""20"" CornerRadius=""10"" Background=""#2B3446"" Margin=""0,0,9,0"">
              <Border x:Name=""knob"" Width=""14"" Height=""14"" CornerRadius=""7"" Background=""#C8D2E3""
                      HorizontalAlignment=""Left"" Margin=""3,0,0,0""/>
            </Border>
            <ContentPresenter VerticalAlignment=""Center""/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property=""IsChecked"" Value=""True"">
              <Setter TargetName=""track"" Property=""Background"" Value=""#F2B632""/>
              <Setter TargetName=""knob"" Property=""HorizontalAlignment"" Value=""Right""/>
              <Setter TargetName=""knob"" Property=""Margin"" Value=""0,0,3,0""/>
              <Setter TargetName=""knob"" Property=""Background"" Value=""#11141B""/>
            </Trigger>
            <Trigger Property=""IsEnabled"" Value=""False"">
              <Setter Property=""Opacity"" Value=""0.45""/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Toggle CheckBox -->
  <Style TargetType=""CheckBox"">
    <Setter Property=""Foreground"" Value=""#DCE3EE""/>
    <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    <Setter Property=""FontSize"" Value=""12.5""/>
    <Setter Property=""Cursor"" Value=""Hand""/>
    <Setter Property=""VerticalAlignment"" Value=""Center""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""CheckBox"">
          <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
            <Border x:Name=""track"" Width=""38"" Height=""20"" CornerRadius=""10"" Background=""#2B3446"" Margin=""0,0,9,0"">
              <Border x:Name=""knob"" Width=""14"" Height=""14"" CornerRadius=""7"" Background=""#C8D2E3""
                      HorizontalAlignment=""Left"" Margin=""3,0,0,0""/>
            </Border>
            <ContentPresenter VerticalAlignment=""Center""/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property=""IsChecked"" Value=""True"">
              <Setter TargetName=""track"" Property=""Background"" Value=""#2EB86C""/>
              <Setter TargetName=""knob"" Property=""HorizontalAlignment"" Value=""Right""/>
              <Setter TargetName=""knob"" Property=""Margin"" Value=""0,0,3,0""/>
              <Setter TargetName=""knob"" Property=""Background"" Value=""#FFFFFF""/>
            </Trigger>
            <Trigger Property=""IsEnabled"" Value=""False"">
              <Setter Property=""Opacity"" Value=""0.45""/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- ComboBox -->
  <Style TargetType=""ComboBox"">
    <Setter Property=""Background"" Value=""{StaticResource BgInput}""/>
    <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
    <Setter Property=""BorderBrush"" Value=""{StaticResource BorderSubtle}""/>
    <Setter Property=""BorderThickness"" Value=""1""/>
    <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    <Setter Property=""FontSize"" Value=""12.5""/>
    <Setter Property=""Height"" Value=""36""/>
    <Setter Property=""Padding"" Value=""10,0,28,0""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""ComboBox"">
          <Grid>
            <ToggleButton x:Name=""toggle"" IsChecked=""{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}""
                          Focusable=""False"" ClickMode=""Press"" Background=""{TemplateBinding Background}""
                          BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"">
              <ToggleButton.Template>
                <ControlTemplate TargetType=""ToggleButton"">
                  <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}""
                          BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""7"">
                    <Path Data=""M 0 0 L 5 5 L 10 0"" Stroke=""#9AA6BA"" StrokeThickness=""1.6""
                          HorizontalAlignment=""Right"" VerticalAlignment=""Center"" Margin=""0,0,11,0""/>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property=""IsMouseOver"" Value=""True"">
                      <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#3D4D6B""/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <ContentPresenter IsHitTestVisible=""False"" Content=""{TemplateBinding SelectionBoxItem}""
                              ContentTemplate=""{TemplateBinding SelectionBoxItemTemplate}""
                              Margin=""11,0,28,0"" VerticalAlignment=""Center"" HorizontalAlignment=""Left""/>
            <Popup x:Name=""PART_Popup"" Placement=""Bottom"" IsOpen=""{TemplateBinding IsDropDownOpen}""
                   AllowsTransparency=""True"" Focusable=""False"" PopupAnimation=""Fade"">
              <Border MinWidth=""{TemplateBinding ActualWidth}"" MaxHeight=""260"" Margin=""0,3,0,0""
                      Background=""#171E2B"" BorderBrush=""#2E394F"" BorderThickness=""1"" CornerRadius=""7"" Padding=""3"">
                <ScrollViewer VerticalScrollBarVisibility=""Auto"">
                  <ItemsPresenter/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType=""ComboBoxItem"">
    <Setter Property=""Foreground"" Value=""#E8EDF5""/>
    <Setter Property=""Background"" Value=""Transparent""/>
    <Setter Property=""Padding"" Value=""8,7""/>
    <Setter Property=""FontSize"" Value=""12.5""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""ComboBoxItem"">
          <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" CornerRadius=""5"" Padding=""{TemplateBinding Padding}"">
            <ContentPresenter/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property=""IsHighlighted"" Value=""True"">
              <Setter TargetName=""bd"" Property=""Background"" Value=""#243147""/>
            </Trigger>
            <Trigger Property=""IsSelected"" Value=""True"">
              <Setter TargetName=""bd"" Property=""Background"" Value=""#2C3C57""/>
              <Setter Property=""Foreground"" Value=""#E89E2C""/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- ListBox & ListBoxItem (Dark, zero white glare) -->
  <Style TargetType=""ListBox"">
    <Setter Property=""Background"" Value=""#0D1119""/>
    <Setter Property=""Foreground"" Value=""#F0F4F8""/>
    <Setter Property=""BorderBrush"" Value=""#263042""/>
    <Setter Property=""BorderThickness"" Value=""1""/>
    <Setter Property=""Padding"" Value=""4""/>
    <Setter Property=""ScrollViewer.HorizontalScrollBarVisibility"" Value=""Disabled""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""ListBox"">
          <Border Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}""
                  BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""8"" Padding=""{TemplateBinding Padding}"">
            <ScrollViewer Focusable=""False"" Padding=""2"" Background=""Transparent"">
              <ItemsPresenter/>
            </ScrollViewer>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType=""ListBoxItem"">
    <Setter Property=""Background"" Value=""Transparent""/>
    <Setter Property=""Foreground"" Value=""#E8EDF5""/>
    <Setter Property=""Padding"" Value=""8,6""/>
    <Setter Property=""Margin"" Value=""0,1""/>
    <Setter Property=""Cursor"" Value=""Hand""/>
    <Setter Property=""HorizontalContentAlignment"" Value=""Stretch""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""ListBoxItem"">
          <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""Transparent""
                  BorderThickness=""1"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
            <ContentPresenter/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property=""IsMouseOver"" Value=""True"">
              <Setter TargetName=""bd"" Property=""Background"" Value=""#1B2333""/>
            </Trigger>
            <Trigger Property=""IsSelected"" Value=""True"">
              <Setter TargetName=""bd"" Property=""Background"" Value=""#2B2314""/>
              <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#F2B632""/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- ProgressBar -->
  <Style TargetType=""ProgressBar"">
    <Setter Property=""Height"" Value=""10""/>
    <Setter Property=""Background"" Value=""#0B0E14""/>
    <Setter Property=""Foreground"" Value=""#E89E2C""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""ProgressBar"">
          <Grid>
            <Border x:Name=""PART_Track"" Background=""{TemplateBinding Background}"" CornerRadius=""5""/>
            <Border x:Name=""PART_Indicator"" HorizontalAlignment=""Left"" Background=""{TemplateBinding Foreground}"" CornerRadius=""5""/>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- DataGrid -->
  <Style TargetType=""DataGrid"">
    <Setter Property=""Background"" Value=""#0B0E14""/>
    <Setter Property=""Foreground"" Value=""#F0F4F8""/>
    <Setter Property=""BorderThickness"" Value=""0""/>
    <Setter Property=""RowBackground"" Value=""#131822""/>
    <Setter Property=""AlternatingRowBackground"" Value=""#171D29""/>
    <Setter Property=""GridLinesVisibility"" Value=""Horizontal""/>
    <Setter Property=""HorizontalGridLinesBrush"" Value=""#202838""/>
    <Setter Property=""HeadersVisibility"" Value=""Column""/>
    <Setter Property=""AutoGenerateColumns"" Value=""False""/>
    <Setter Property=""IsReadOnly"" Value=""True""/>
    <Setter Property=""SelectionMode"" Value=""Single""/>
    <Setter Property=""RowHeight"" Value=""48""/>
    <Setter Property=""EnableRowVirtualization"" Value=""True""/>
    <Setter Property=""EnableColumnVirtualization"" Value=""True""/>
    <Setter Property=""VirtualizingPanel.IsVirtualizing"" Value=""True""/>
    <Setter Property=""VirtualizingPanel.VirtualizationMode"" Value=""Recycling""/>
    <Setter Property=""FontFamily"" Value=""Segoe UI""/>
    <Setter Property=""FontSize"" Value=""12.5""/>
  </Style>

  <Style TargetType=""DataGridColumnHeader"">
    <Setter Property=""Background"" Value=""#1B2332""/>
    <Setter Property=""Foreground"" Value=""#9AA6BA""/>
    <Setter Property=""FontSize"" Value=""11.5""/>
    <Setter Property=""FontWeight"" Value=""Bold""/>
    <Setter Property=""Height"" Value=""36""/>
    <Setter Property=""Padding"" Value=""10,0""/>
    <Setter Property=""BorderThickness"" Value=""0,0,0,1""/>
    <Setter Property=""BorderBrush"" Value=""#283246""/>
  </Style>

  <Style TargetType=""DataGridCell"">
    <Setter Property=""BorderThickness"" Value=""0""/>
    <Setter Property=""Padding"" Value=""10,0""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""DataGridCell"">
          <Border Background=""{TemplateBinding Background}"" Padding=""{TemplateBinding Padding}"">
            <ContentPresenter VerticalAlignment=""Center""/>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
    <Style.Triggers>
      <Trigger Property=""IsSelected"" Value=""True"">
        <Setter Property=""Background"" Value=""#24334C""/>
        <Setter Property=""Foreground"" Value=""#FFFFFF""/>
      </Trigger>
    </Style.Triggers>
  </Style>

  <!-- Custom Dark ScrollBar -->
  <Style x:Key=""ScrollBarPageBtn"" TargetType=""RepeatButton"">
    <Setter Property=""OverridesDefaultStyle"" Value=""True""/>
    <Setter Property=""Focusable"" Value=""False""/>
    <Setter Property=""IsTabStop"" Value=""False""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""RepeatButton"">
          <Border Background=""Transparent""/>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key=""ScrollBarThumbStyle"" TargetType=""Thumb"">
    <Setter Property=""OverridesDefaultStyle"" Value=""True""/>
    <Setter Property=""IsTabStop"" Value=""False""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""Thumb"">
          <Border x:Name=""thumbBd"" Background=""#2B364B"" CornerRadius=""4"" Margin=""1""/>
          <ControlTemplate.Triggers>
            <Trigger Property=""IsMouseOver"" Value=""True"">
              <Setter TargetName=""thumbBd"" Property=""Background"" Value=""#475A7D""/>
            </Trigger>
            <Trigger Property=""IsDragging"" Value=""True"">
              <Setter TargetName=""thumbBd"" Property=""Background"" Value=""#E89E2C""/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType=""ScrollBar"">
    <Setter Property=""OverridesDefaultStyle"" Value=""True""/>
    <Setter Property=""SnapsToDevicePixels"" Value=""True""/>
    <Style.Triggers>
      <Trigger Property=""Orientation"" Value=""Vertical"">
        <Setter Property=""Width"" Value=""9""/>
        <Setter Property=""Height"" Value=""Auto""/>
        <Setter Property=""Template"">
          <Setter.Value>
            <ControlTemplate TargetType=""ScrollBar"">
              <Border Background=""#0B0E14"" CornerRadius=""4"" Margin=""2,0,0,0"">
                <Track x:Name=""PART_Track"" IsDirectionReversed=""True"">
                  <Track.DecreaseRepeatButton>
                    <RepeatButton Style=""{StaticResource ScrollBarPageBtn}"" Command=""ScrollBar.PageUpCommand""/>
                  </Track.DecreaseRepeatButton>
                  <Track.Thumb>
                    <Thumb Style=""{StaticResource ScrollBarThumbStyle}""/>
                  </Track.Thumb>
                  <Track.IncreaseRepeatButton>
                    <RepeatButton Style=""{StaticResource ScrollBarPageBtn}"" Command=""ScrollBar.PageDownCommand""/>
                  </Track.IncreaseRepeatButton>
                </Track>
              </Border>
            </ControlTemplate>
          </Setter.Value>
        </Setter>
      </Trigger>
      <Trigger Property=""Orientation"" Value=""Horizontal"">
        <Setter Property=""Height"" Value=""9""/>
        <Setter Property=""Width"" Value=""Auto""/>
        <Setter Property=""Template"">
          <Setter.Value>
            <ControlTemplate TargetType=""ScrollBar"">
              <Border Background=""#0B0E14"" CornerRadius=""4"" Margin=""0,2,0,0"">
                <Track x:Name=""PART_Track"" IsDirectionReversed=""False"">
                  <Track.DecreaseRepeatButton>
                    <RepeatButton Style=""{StaticResource ScrollBarPageBtn}"" Command=""ScrollBar.PageLeftCommand""/>
                  </Track.DecreaseRepeatButton>
                  <Track.Thumb>
                    <Thumb Style=""{StaticResource ScrollBarThumbStyle}""/>
                  </Track.Thumb>
                  <Track.IncreaseRepeatButton>
                    <RepeatButton Style=""{StaticResource ScrollBarPageBtn}"" Command=""ScrollBar.PageRightCommand""/>
                  </Track.IncreaseRepeatButton>
                </Track>
              </Border>
            </ControlTemplate>
          </Setter.Value>
        </Setter>
      </Trigger>
    </Style.Triggers>
  </Style>

  <!-- Custom Dark Slider -->
  <Style TargetType=""Slider"">
    <Setter Property=""OverridesDefaultStyle"" Value=""True""/>
    <Setter Property=""SnapsToDevicePixels"" Value=""True""/>
    <Setter Property=""Height"" Value=""26""/>
    <Setter Property=""Cursor"" Value=""Hand""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""Slider"">
          <Grid VerticalAlignment=""Center"">
            <Border Height=""6"" CornerRadius=""3"" Background=""#1A2130"" BorderBrush=""#2B364B"" BorderThickness=""1""/>
            <Track x:Name=""PART_Track"">
              <Track.DecreaseRepeatButton>
                <RepeatButton Focusable=""False"" Command=""Slider.DecreaseLarge"">
                  <RepeatButton.Template>
                    <ControlTemplate TargetType=""RepeatButton"">
                      <Border Height=""6"" CornerRadius=""3,0,0,3"" Background=""#E89E2C""/>
                    </ControlTemplate>
                  </RepeatButton.Template>
                </RepeatButton>
              </Track.DecreaseRepeatButton>
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType=""Thumb"">
                      <Border x:Name=""sThumb"" Width=""18"" Height=""18"" CornerRadius=""9""
                              Background=""#E89E2C"" BorderBrush=""#0C0F14"" BorderThickness=""2""/>
                      <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                          <Setter TargetName=""sThumb"" Property=""Background"" Value=""#F7B245""/>
                        </Trigger>
                        <Trigger Property=""IsDragging"" Value=""True"">
                          <Setter TargetName=""sThumb"" Property=""Background"" Value=""#FFFFFF""/>
                        </Trigger>
                      </ControlTemplate.Triggers>
                    </ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
              <Track.IncreaseRepeatButton>
                <RepeatButton Style=""{StaticResource ScrollBarPageBtn}"" Command=""Slider.IncreaseLarge""/>
              </Track.IncreaseRepeatButton>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

</ResourceDictionary>";

            return (ResourceDictionary)XamlReader.Parse(xaml);
        }

        public static Border CreateCard(UIElement child, int padding = 16, string bgHex = "#161C27", string borderHex = "#263042")
        {
            return new Border
            {
                Background = Freeze(bgHex),
                BorderBrush = Freeze(borderHex),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(padding),
                Child = child
            };
        }

        public static StackPanel CreateField(string caption, FrameworkElement input)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = caption.ToUpperInvariant(),
                Foreground = TextSecondary,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 6)
            });
            sp.Children.Add(input);
            return sp;
        }

        public static DataTemplate CreateItemCellTemplate()
        {
            const string xaml = @"
<DataTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"">
  <StackPanel Orientation=""Horizontal"" Margin=""0,4"">
    <Border Width=""3"" CornerRadius=""1.5"" Background=""{Binding RarityBrush}"" Margin=""0,2,8,2""/>
    <Border Width=""36"" Height=""36"" CornerRadius=""7"" Background=""{Binding RarityTintBrush}""
            BorderBrush=""{Binding RarityBrush}"" BorderThickness=""1.2"" Margin=""0,0,10,0"">
      <Image Source=""{Binding IconSource}"" Width=""30"" Height=""30"" Stretch=""Uniform"" RenderOptions.BitmapScalingMode=""HighQuality""/>
    </Border>
    <StackPanel VerticalAlignment=""Center"">
      <TextBlock Text=""{Binding ItemName}"" Foreground=""{Binding RarityBrush}"" FontWeight=""Bold"" FontSize=""13""/>
      <Border Background=""{Binding RarityTintBrush}"" CornerRadius=""4"" Padding=""6,1"" HorizontalAlignment=""Left"" Margin=""0,2,0,0"">
        <TextBlock Text=""{Binding QualityName}"" Foreground=""{Binding RarityBrush}"" FontSize=""10.5"" FontWeight=""SemiBold""/>
      </Border>
    </StackPanel>
  </StackPanel>
</DataTemplate>";
            return (DataTemplate)XamlReader.Parse(xaml);
        }

        public static DataTemplate CreateProfitCellTemplate()
        {
            const string xaml = @"
<DataTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"">
  <Border Background=""{Binding ProfitTintBrush}"" BorderBrush=""{Binding ProfitBrush}"" BorderThickness=""1""
          CornerRadius=""6"" Padding=""8,4"" HorizontalAlignment=""Left"">
    <StackPanel Orientation=""Horizontal"">
      <TextBlock Text=""{Binding ProfitText}"" Foreground=""{Binding ProfitBrush}"" FontWeight=""Bold"" FontSize=""12.5""/>
      <TextBlock Text=""{Binding RoiBadgeText}"" Foreground=""{Binding ProfitBrush}"" FontSize=""11.5"" Margin=""6,0,0,0"" Opacity=""0.9""/>
    </StackPanel>
  </Border>
</DataTemplate>";
            return (DataTemplate)XamlReader.Parse(xaml);
        }

        public static DataTemplate CreateSearchItemTemplate()
        {
            const string xaml = @"
<DataTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"">
  <Grid Margin=""2,3"">
    <Grid.ColumnDefinitions>
      <ColumnDefinition Width=""34""/>
      <ColumnDefinition Width=""*""/>
      <ColumnDefinition Width=""Auto""/>
    </Grid.ColumnDefinitions>
    <Border Grid.Column=""0"" Width=""28"" Height=""28"" CornerRadius=""5"" Background=""{Binding RarityTintBrush}""
            BorderBrush=""{Binding RarityBrush}"" BorderThickness=""1"">
      <Image Source=""{Binding IconImage}"" Width=""24"" Height=""24"" Stretch=""Uniform"" RenderOptions.BitmapScalingMode=""HighQuality""/>
    </Border>
    <TextBlock Grid.Column=""1"" Text=""{Binding PrimaryName}"" Foreground=""{Binding RarityBrush}""
               FontWeight=""SemiBold"" FontSize=""12.5"" VerticalAlignment=""Center"" Margin=""8,0,8,0""/>
    <StackPanel Grid.Column=""2"" Orientation=""Horizontal"" VerticalAlignment=""Center"">
      <Border Background=""#1A2130"" CornerRadius=""4"" Padding=""6,2"" Margin=""0,0,6,0"">
        <TextBlock Text=""{Binding CategoryRu}"" Foreground=""#9AA6BA"" FontSize=""10.5""/>
      </Border>
      <Border Background=""{Binding RarityTintBrush}"" CornerRadius=""4"" Padding=""6,2"" Margin=""0,0,6,0"">
        <TextBlock Text=""{Binding RankLabelRu}"" Foreground=""{Binding RarityBrush}"" FontSize=""10.5"" FontWeight=""Bold""/>
      </Border>
      <TextBlock Text=""{Binding Id}"" Foreground=""#66738A"" FontFamily=""Consolas"" FontSize=""11"" VerticalAlignment=""Center""/>
    </StackPanel>
  </Grid>
</DataTemplate>";
            return (DataTemplate)XamlReader.Parse(xaml);
        }

        public static System.Windows.Shapes.Path CreateSvgIcon(string pathData, Brush stroke, double size = 15, double thickness = 1.6)
        {
            return new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(pathData),
                Stroke = stroke,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
        }

        public static void SetProgressSmooth(ProgressBar bar, double targetPct)
        {
            if (bar == null || !bar.IsVisible) return;
            if (targetPct < 0) targetPct = 0;
            if (targetPct > 100) targetPct = 100;
            double current = bar.Value;
            if (targetPct <= 0.05 || targetPct < current - 8.0)
            {
                bar.BeginAnimation(ProgressBar.ValueProperty, null);
                bar.Value = targetPct;
                return;
            }
            var anim = new DoubleAnimation(targetPct, TimeSpan.FromMilliseconds(210));
            bar.BeginAnimation(ProgressBar.ValueProperty, anim);
        }

        public static DataTemplate CreateOverlayDealTemplate()
        {
            const string xaml = @"
<DataTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"">
  <Border Background=""#141A25"" BorderBrush=""#222C3E"" BorderThickness=""1"" CornerRadius=""7"" Padding=""8,6"" Margin=""0,0,0,5"">
    <Grid>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width=""4""/>
        <ColumnDefinition Width=""38""/>
        <ColumnDefinition Width=""*""/>
        <ColumnDefinition Width=""72""/>
        <ColumnDefinition Width=""98""/>
        <ColumnDefinition Width=""Auto""/>
      </Grid.ColumnDefinitions>
      <Border Grid.Column=""0"" Background=""{Binding RarityBrush}"" CornerRadius=""2"" Margin=""0,1,0,1""/>
      <Border Grid.Column=""1"" Width=""30"" Height=""30"" CornerRadius=""6"" Background=""{Binding RarityTintBrush}""
              BorderBrush=""{Binding RarityBrush}"" BorderThickness=""1"" Margin=""6,0,0,0"">
        <Image Source=""{Binding IconSource}"" Width=""24"" Height=""24"" Stretch=""Uniform"" RenderOptions.BitmapScalingMode=""HighQuality""/>
      </Border>
      <StackPanel Grid.Column=""2"" VerticalAlignment=""Center"" Margin=""8,0,6,0"">
        <TextBlock Text=""{Binding ItemName}"" Foreground=""{Binding RarityBrush}"" FontWeight=""Bold"" FontSize=""12.5"" TextTrimming=""CharacterEllipsis""/>
        <TextBlock Text=""{Binding QualityName}"" Foreground=""#8B98AD"" FontSize=""10.5""/>
      </StackPanel>
      <TextBlock Grid.Column=""3"" Text=""{Binding AmountText}"" Foreground=""#E6ECF5"" FontWeight=""SemiBold"" FontSize=""12"" VerticalAlignment=""Center""/>
      <StackPanel Grid.Column=""4"" VerticalAlignment=""Center"">
        <TextBlock Text=""{Binding LotPriceText}"" Foreground=""#F0F4F8"" FontWeight=""SemiBold"" FontSize=""12""/>
        <TextBlock Text=""{Binding PerUnitText}"" Foreground=""#8B98AD"" FontSize=""10.5""/>
      </StackPanel>
      <Border Grid.Column=""5"" Background=""{Binding ProfitTintBrush}"" BorderBrush=""{Binding ProfitBrush}"" BorderThickness=""1""
              CornerRadius=""5"" Padding=""8,3"" VerticalAlignment=""Center"">
        <StackPanel Orientation=""Horizontal"">
          <TextBlock Text=""{Binding ProfitText}"" Foreground=""{Binding ProfitBrush}"" FontWeight=""Bold"" FontSize=""12""/>
          <TextBlock Text=""{Binding RoiBadgeText}"" Foreground=""{Binding ProfitBrush}"" FontSize=""11"" Margin=""5,0,0,0""/>
        </StackPanel>
      </Border>
    </Grid>
  </Border>
</DataTemplate>";
            return (DataTemplate)XamlReader.Parse(xaml);
        }
    }
}
