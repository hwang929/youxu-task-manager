using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
namespace TaskSprite {public partial class Companion {
 static string CleanNotes(Todo t){return t.isDemo&&new[]{"演示任务，可清除。","这是可清除的演示任务，可以自由编辑体验。","演示任务，可清除。"}.Contains(t.notes)?"":t.notes;}
 Button planPickButton;
 void CompactHeader(){planPickButton.Visibility=Visibility.Collapsed;RenderPeriodHeader();}
 void RenderCleanDay(List<Todo> visible,List<Todo> all){
  visible=DayItems(visible,all);renderedTaskIds=visible.Select(t=>t.id).ToList();var timeline=new StackPanel();taskList.Children.Add(timeline);
  if(visible.Count==0){var empty=Text("今天还没有安排",18,Ink);empty.Margin=new Thickness(40,40,0,12);timeline.Children.Add(empty);var hint=Text("从任务中选择今天准备做的事。",13,Muted);hint.Margin=new Thickness(40,0,0,20);timeline.Children.Add(hint);}
  for(int i=0;i<visible.Count;i++){
   var t=visible[i];var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(42)});row.ColumnDefinitions.Add(new ColumnDefinition());
   var rail=new Grid();rail.Children.Add(new Border{Width=1,Background=B("#D4C9E5"),HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,0,11,0)});var priority=Text(t.priority,11,PriorityInk(t.priority));priority.Margin=new Thickness(0,23,0,0);rail.Children.Add(priority);rail.Children.Add(new Ellipse{Width=8,Height=8,Fill=Brushes.White,Stroke=Blue,StrokeThickness=2,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,27,7,0)});row.Children.Add(rail);
   var card=CleanTodayCard(t,visible.Take(i).Count(Store.Active));Grid.SetColumn(card,1);row.Children.Add(card);timeline.Children.Add(row);
  }

 }
 UIElement CleanTodayCard(Todo t,int color){
  var content=new StackPanel();var header=new DockPanel();var more=QuietButton("···",()=>{});more.Height=32;more.Width=32;more.Padding=new Thickness(0);more.Margin=new Thickness(8,-6,-4,0);more.ToolTip="更多操作";TaskMenu(more,t);DockPanel.SetDock(more,Dock.Right);header.Children.Add(more);
  var title=Text(t.title,17,t.status=="已完成"?Muted:Ink);title.FontWeight=FontWeights.SemiBold;if(t.status=="已完成")title.TextDecorations=TextDecorations.Strikethrough;var open=new Border{Child=title,Background=Brushes.Transparent,Cursor=Cursors.Hand};ConfigureTaskTitle(open,t);open.MouseLeftButtonUp+=(o,e)=>InspectTask(t);header.Children.Add(open);content.Children.Add(header);
  
  var footer=new DockPanel{Margin=new Thickness(0,15,0,0)};var actions=new StackPanel{Orientation=Orientation.Horizontal};
  if(!string.IsNullOrEmpty(t.dueAt))actions.Children.Add(DeadlineBadge(t));
  var status=StateControl(t);status.Margin=new Thickness(0);actions.Children.Add(status);DockPanel.SetDock(actions,Dock.Right);footer.Children.Add(actions);
  var metadata=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};metadata.Children.Add(CategoryControl(t));var pri=PriorityText(t,true);pri.Margin=new Thickness(0);pri.Height=32;pri.MinHeight=32;pri.Padding=new Thickness(10,0,10,0);metadata.Children.Add(pri);footer.Children.Add(metadata);content.Children.Add(footer);
  if(t.steps!=null&&t.steps.Count>0){var steps=Text(t.steps.Count(x=>StepState(x)=="已完成")+" / "+t.steps.Count+" 子任务",11,Muted);steps.Margin=new Thickness(0,10,0,0);content.Children.Add(steps);}
  return new Border{Child=content,Padding=new Thickness(18),Background=B(t.status=="已完成"?"#F0F1F5":Pastels[color%4]),BorderBrush=B("#EAE7F0"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Margin=new Thickness(0,0,0,12)};
 }
 Button CategoryControl(Todo task){var brush=B(task.category=="工作"?"#4A7B9E":"#4C856F");var b=Btn("",()=>{});b.Content=DropdownLabel(task.category,brush);b.Height=32;b.MinHeight=32;b.Padding=new Thickness(10,0,10,0);b.Margin=new Thickness(0,0,8,0);b.Background=Brushes.White;b.BorderBrush=B(task.category=="工作"?"#CEDDE9":"#D0E2D9");b.BorderThickness=new Thickness(1);b.ToolTip="调整所属空间";var menu=new ContextMenu();foreach(string value in new[]{"个人","工作"}){string category=value;var item=new MenuItem{Header=category,IsCheckable=true,IsChecked=task.category==category};item.Click+=(o,e)=>Change(d=>{var t=d.tasks.First(x=>x.id==task.id);t.category=category;t.updatedAt=Store.Stamp;});menu.Items.Add(item);}b.ContextMenu=menu;b.Click+=(o,e)=>{menu.PlacementTarget=b;menu.IsOpen=true;};return b;}
 UIElement DeadlineBadge(Todo t){var due=Store.Parse(t.dueAt);bool overdue=OverdueDay(t),today=Store.Active(t)&&due.HasValue&&due.Value.Date==Store.Now.Date;var ink=B(overdue?"#B94D56":today?"#9B651E":"#5F4E79");var fill=B(overdue?"#FCE8EB":today?"#FFF0D8":"#FFFFFF");string label=overdue?"已逾期 · "+DayText(due.Value):today?"今天截止":"截止 "+DayText(due.Value);var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};var icon=Text("◷",15,ink);icon.Margin=new Thickness(0,0,6,0);row.Children.Add(icon);var text=Text(label,13,ink);text.FontWeight=FontWeights.SemiBold;text.TextWrapping=TextWrapping.NoWrap;row.Children.Add(text);return new Border{Child=row,Height=32,Padding=new Thickness(10,0,10,0),CornerRadius=new CornerRadius(8),Background=fill,BorderBrush=B(overdue?"#EFC6CD":today?"#EDD7AB":"#DED5EA"),BorderThickness=new Thickness(1),Margin=new Thickness(12,0,10,0),ToolTip=due.HasValue?"截止："+due.Value.ToString(t.dueDateOnly?"yyyy年M月d日":"yyyy年M月d日 HH:mm"):null};}
 UIElement CleanCompletedRow(Todo t){var row=new DockPanel{Margin=new Thickness(14,11,14,11)};var category=Text(t.category,12,Muted);category.Width=48;category.VerticalAlignment=VerticalAlignment.Center;DockPanel.SetDock(category,Dock.Right);row.Children.Add(category);var title=Text("✓  "+t.title,14,Ink);title.FontWeight=FontWeights.Medium;title.VerticalAlignment=VerticalAlignment.Center;var open=new Border{Child=title,Cursor=Cursors.Hand,Background=Brushes.Transparent};ConfigureTaskTitle(open,t);open.MouseLeftButtonUp+=(s,e)=>InspectTask(t);row.Children.Add(open);return new Border{Child=row,MinHeight=54,Background=Brushes.White,BorderBrush=B("#ECEAF1"),BorderThickness=new Thickness(0,0,0,1)};}
 UIElement CalendarTask(Todo t,int color){var body=new DockPanel();var label=Text(t.title,12,Ink);label.FontWeight=FontWeights.Medium;label.TextWrapping=TextWrapping.Wrap;label.MaxHeight=38;label.TextTrimming=TextTrimming.CharacterEllipsis;body.Children.Add(label);var card=new Border{Child=body,Padding=new Thickness(10,12,9,12),Background=B(Pastels[color%4]),BorderBrush=B("#E7E5EE"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Margin=new Thickness(0,0,0,8),Cursor=Cursors.Hand,ToolTip=t.title+"\n"+t.category+" · "+t.priority+"优先级\n"+DueText(t)};card.MouseLeftButtonUp+=(s,e)=>{if(e.OriginalSource is TextBlock||e.OriginalSource==card){InspectTask(t);e.Handled=true;}};System.Windows.Automation.AutomationProperties.SetName(card,t.title);return card;}
 void RenderCleanKanban(List<Todo> all){var grid=new Grid();string[] states={"待办","进行中","等待中","已完成"};for(int i=0;i<7;i++)grid.ColumnDefinitions.Add(new ColumnDefinition{Width=i%2==0?new GridLength(1,GridUnitType.Star):new GridLength(12)});for(int i=0;i<4;i++){string state=states[i];var col=new StackPanel();var items=PriorityOrder(all.Where(t=>t.status==state));col.Children.Add(new Border{Child=Text((i==0?"待开始":state)+"  "+items.Count,13,Ink),Background=B(Pastels[i]),Padding=new Thickness(13),CornerRadius=new CornerRadius(8),Margin=new Thickness(0,0,0,12)});foreach(var task in items)col.Children.Add(PlanCard(task,i,true));Grid.SetColumn(col,i*2);grid.Children.Add(col);}taskList.Children.Add(grid);}
 void RenderCleanWeek(List<Todo> list){
  var start=WeekStart().AddDays(weekOffset*7);var grid=new Grid();grid.MinWidth=700;
  for(int i=0;i<7;i++)grid.ColumnDefinitions.Add(new ColumnDefinition());
  for(int i=0;i<7;i++){var day=start.AddDays(i);var col=new StackPanel{Margin=new Thickness(0,0,i==6?0:8,0)};CalendarHeader(col,day,i);
   var dated=PriorityOrder(list.Where(t=>t.plannedFor==day.ToString("yyyy-MM-dd")||(string.IsNullOrEmpty(t.plannedFor)&&!LongTask(t)&&Store.Parse(t.dueAt).HasValue&&Store.Parse(t.dueAt).Value.Date==day)));
   for(int n=0;n<dated.Count;n++)col.Children.Add(CalendarTask(dated[n],n+i));Grid.SetColumn(col,i);grid.Children.Add(col);
  }
  var sc=new ScrollViewer{Content=grid,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
  sc.SizeChanged+=(s,e)=>{grid.Width=Math.Max(700,e.NewSize.Width-2);};grid.Width=Math.Max(700,board.Width-236);taskList.Children.Add(sc);
  var longs=list.Where(LongTask).Where(t=>(!Store.Parse(t.startDate).HasValue||Store.Parse(t.startDate).Value.Date<=start.AddDays(6))&&(!Store.Parse(t.dueAt).HasValue||Store.Parse(t.dueAt).Value.Date>=start)).ToList();
  if(longs.Count>0){Section(taskList,"跨日推进",longs.Count);foreach(var t in longs){var b=QuietButton(t.title+"  ·  "+RangeText(t),()=>InspectTask(t));b.Background=B("#EEE8F6");b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Margin=new Thickness(0,0,0,8);taskList.Children.Add(b);}}
  var undated=list.Where(t=>string.IsNullOrEmpty(t.plannedFor)&&!Store.Parse(t.dueAt).HasValue&&!LongTask(t)).ToList();
  if(undated.Count>0){var contents=new StackPanel();foreach(var t in undated){var row=new DockPanel{Margin=new Thickness(0,4,0,4)};var arrange=QuietButton("安排日期",()=>ChoosePlanDate(t));DockPanel.SetDock(arrange,Dock.Right);row.Children.Add(arrange);row.Children.Add(QuietButton(t.title,()=>InspectTask(t)));contents.Children.Add(row);}taskList.Children.Add(new Expander{Header="待安排  "+undated.Count,Content=contents,IsExpanded=false,Margin=new Thickness(0,14,0,0)});}
 }
}}

namespace TaskSprite {public partial class Companion {
 static UIElement DropdownLabel(string label,Brush brush){var row=new DockPanel{VerticalAlignment=VerticalAlignment.Center};var arrow=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0,0 L4,4 L8,0"),Stroke=brush,StrokeThickness=1.2,Width=8,Height=4,Margin=new Thickness(7,1,0,0),VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(arrow,Dock.Right);row.Children.Add(arrow);var text=Text(label,12,brush);text.TextWrapping=TextWrapping.NoWrap;row.Children.Add(text);return row;}
}}
