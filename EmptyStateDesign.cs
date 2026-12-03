using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace TaskSprite {
 public partial class Companion {
  UIElement EmptyStateGraphic(bool filtered,bool archive){var grid=new Grid{Width=64,Height=64,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,19)};grid.Children.Add(new Border{Background=B("#F1F5FC"),CornerRadius=new CornerRadius(20)});string geometry=filtered?"M23,15 A10,10 0 1 0 23,35 A10,10 0 1 0 23,15 M31,32 L41,42":archive?"M30,12 A18,18 0 1 0 30,48 A18,18 0 1 0 30,12 M30,20 L30,31 38,36":"M14,17 L46,17 52,38 52,47 8,47 8,38 Z M8,38 L21,38 25,43 35,43 39,38 52,38 M20,25 L40,25 M22,31 L38,31";grid.Children.Add(new Path{Data=Geometry.Parse(geometry),Stroke=B("#8EA5CA"),StrokeThickness=1.6,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Width=38,Height=38,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});return grid;}
  void RenderDesignedEmptyState(bool archive){bool filtered=HasTaskFilters();var content=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,MaxWidth=400};content.Children.Add(EmptyStateGraphic(filtered,archive));var title=Text(filtered?"没有找到匹配的事项":archive?"还没有完成记录":"暂无待办任务",20,Ink);title.FontWeight=FontWeights.SemiBold;title.TextAlignment=TextAlignment.Center;content.Children.Add(title);var hint=Text(filtered?"换个关键词，或调整筛选条件试试。":archive?"任务标记为已完成后，会按日期保存在这里。":"新任务会显示在这里，已完成的事项可在完成记录中查看。",13,Muted);hint.TextAlignment=TextAlignment.Center;hint.LineHeight=22;hint.Margin=new Thickness(0,10,0,23);hint.MaxWidth=350;content.Children.Add(hint);
   var action=Btn(filtered?"清除筛选":archive?"查看待办清单":"＋ 新建任务",()=>{if(filtered)ResetTaskFilters();else if(archive)SelectView("全部任务");else EditTask(null);},true);action.Height=38;action.MinWidth=126;action.Padding=new Thickness(18,8,18,8);action.Margin=new Thickness(0);action.HorizontalAlignment=HorizontalAlignment.Center;content.Children.Add(action);
   taskList.Children.Add(new Border{Child=content,Background=Brushes.Transparent,MinHeight=340,Padding=new Thickness(15,25,15,20),Margin=new Thickness(0,12,0,0)});
  }
 }
}
