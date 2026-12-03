using System.Windows;
using System.Windows.Controls;
namespace TaskSprite {public partial class Companion {
 UIElement CompactCardMetadata(Todo t,bool full=true){var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(WeekLabel(t.category,t.category=="工作"?"#4A7B9E":"#4C856F","#FFFFFF"));row.Children.Add(WeekLabel(full?t.priority+"优先级":t.priority,t.priority=="高"?"#B56869":t.priority=="中"?"#A17C45":"#7D8696","#FFFFFF"));foreach(Border label in row.Children){label.Height=32;label.Padding=new Thickness(full?4:3,0,full?4:3,0);label.Margin=new Thickness(0,0,8,0);((TextBlock)label.Child).FontSize=full?11:10;((TextBlock)label.Child).VerticalAlignment=VerticalAlignment.Center;}((Border)row.Children[row.Children.Count-1]).Margin=new Thickness(0);return row;}
}}
