using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
namespace TaskSprite {
 public partial class Companion {
  static void StyleTime(ComboBox combo){
   combo.FontFamily=new System.Windows.Media.FontFamily("Microsoft YaHei UI");combo.FontSize=12;combo.Foreground=Ink;combo.FocusVisualStyle=null;combo.MinHeight=32;
   combo.Template=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBox'>
 <Grid><Border x:Name='surface' Background='White' BorderBrush='#E4DFEC' BorderThickness='1' CornerRadius='8'/>
  <ContentPresenter x:Name='selection' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' Margin='11,0,30,0' VerticalAlignment='Center' IsHitTestVisible='False'/>
  <TextBox x:Name='PART_EditableTextBox' Visibility='Hidden' Margin='11,3,31,3' VerticalContentAlignment='Center' Background='Transparent' BorderThickness='0' Foreground='#334155' FontSize='12' FontFamily='Microsoft YaHei UI' IsReadOnly='{TemplateBinding IsReadOnly}'/>
  <ToggleButton x:Name='toggle' Focusable='False' IsChecked='{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}' HorizontalAlignment='Stretch'>
   <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='Transparent'><Path Data='M 0,0 L 4,4 L 8,0' Stroke='#8A7C9C' StrokeThickness='1.3' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0'/></Border></ControlTemplate></ToggleButton.Template>
  </ToggleButton>
  <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
   <Border Background='White' BorderBrush='#E4DFEC' BorderThickness='1' CornerRadius='8' Padding='5' MinWidth='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}' Margin='0,5,0,0'><ScrollViewer MaxHeight='245' CanContentScroll='True' FocusVisualStyle='{x:Null}'><ItemsPresenter/></ScrollViewer></Border>
  </Popup>
 </Grid>
 <ControlTemplate.Triggers>
  <Trigger Property='IsEditable' Value='True'><Setter TargetName='PART_EditableTextBox' Property='Visibility' Value='Visible'/><Setter TargetName='selection' Property='Visibility' Value='Hidden'/></Trigger>
  <MultiTrigger><MultiTrigger.Conditions><Condition Property='IsEditable' Value='True'/><Condition Property='IsReadOnly' Value='False'/></MultiTrigger.Conditions><Setter TargetName='toggle' Property='Width' Value='29'/><Setter TargetName='toggle' Property='HorizontalAlignment' Value='Right'/></MultiTrigger>
  <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='surface' Property='BorderBrush' Value='#BBAED0'/></Trigger>
  <Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter TargetName='surface' Property='BorderBrush' Value='#A38DBF'/></Trigger>
  <Trigger Property='IsDropDownOpen' Value='True'><Setter TargetName='surface' Property='Background' Value='#FAF8FD'/></Trigger>
  <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>");
  }
 }
}
