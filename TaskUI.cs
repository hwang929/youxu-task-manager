using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace TaskSprite {
 public partial class Companion {
  string priorityFilter="全部优先级";
  ComboBox priorityControl;
  static Brush PriorityInk(string p){return B(p=="高"?"#CC625A":p=="低"?"#697586":"#B9892B");}
  static Brush PriorityFill(string p){return B(p=="高"?"#FFF0ED":p=="低"?"#F0F3F6":"#FFF6E5");}
  static Border Tag(string label,Brush ink,Brush fill){var t=Text(label,11,ink);t.FontWeight=FontWeights.Medium;return new Border{Child=t,Padding=new Thickness(8,3,8,3),Background=fill,CornerRadius=new CornerRadius(5),Margin=new Thickness(0,0,7,0),VerticalAlignment=VerticalAlignment.Center};}
  void SelectView(string view){filter=view;completionFeedback=null;selectedTaskId=null;ArrangeTaskInspector();RenderTasks();if(modernScroll!=null)modernScroll.ScrollToTop();}
  int ViewCount(string view){return tasks.Count(t=>{
   if(categoryFilter!="全部"&&t.category!=categoryFilter)return false;
   if(view=="已完成"||view=="已取消")return t.status==view;
   if(!Store.Active(t))return false;
   if(view=="今天")return Store.IsTodayTask(t,Store.Now);
   if(view=="今日重点")return t.focusDate==Store.Now.ToString("yyyy-MM-dd");
   if(view=="已逾期")return Store.Parse(t.dueAt).HasValue&&Store.Parse(t.dueAt).Value<Store.Now;
   if(view=="等待中")return t.status=="等待中";
   if(view=="未来七天")return Store.IsUpcomingTask(t,Store.Now);
   return true;
  });}
  void RenderNavigation(){
   nav.Children.Clear();int i=0;
   foreach(string label in new[]{"今天","今日重点","全部任务","未来七天","已逾期","等待中","已完成","已取消"}){
    if(i==0||i==2||i==6){var caption=Text(i==0?"我的一天":i==2?"任务管理":"归档",10,Muted);caption.Margin=new Thickness(14,i==0?0:19,0,10);nav.Children.Add(caption);}i++;
    string f=label;var b=Btn(label,()=>SelectView(f));b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Margin=new Thickness(0,0,0,4);b.Padding=new Thickness(13,10,12,10);b.Background=filter==f?B("#E9F2F2"):Brushes.Transparent;b.BorderThickness=new Thickness(0);b.Foreground=filter==f?Blue:Ink;b.FontWeight=filter==f?FontWeights.SemiBold:FontWeights.Normal;
    var row=new DockPanel();var count=Text(ViewCount(f).ToString(),11,filter==f?Blue:Muted);count.VerticalAlignment=VerticalAlignment.Center;count.TextAlignment=TextAlignment.Right;DockPanel.SetDock(count,Dock.Right);row.Children.Add(count);row.Children.Add(Text(label,13,b.Foreground));b.Content=row;nav.Children.Add(b);
   }
  }
  void PatchTask(Todo task,string key,string value){Change(d=>{var current=d.tasks.First(x=>x.id==task.id);if(key=="priority")current.priority=value;else current.status=value;current.updatedAt=Store.Stamp;});}
  Button ChoiceTag(Todo t,bool priority){
   string value=priority?t.priority:t.status;var b=Btn(value+(priority?"优先级":"")+" ▾",()=>{});b.Padding=new Thickness(10,0,10,0);b.Height=32;b.MinHeight=32;b.Margin=new Thickness(0,0,7,0);b.FontSize=11;b.BorderThickness=new Thickness(0);b.Foreground=priority?PriorityInk(value):value=="进行中"?Blue:Muted;b.Background=priority?PriorityFill(value):B("#F0F5F5");
   var menu=new ContextMenu();foreach(string choice in priority?new[]{"高","中","低"}:new[]{"待办","进行中","等待中"}){string c=choice;var item=new MenuItem{Header=priority?c+"优先级":c,IsCheckable=true,IsChecked=c==value};item.Click+=(s,e)=>PatchTask(t,priority?"priority":"status",c);menu.Items.Add(item);}b.ContextMenu=menu;b.Click+=(s,e)=>{menu.PlacementTarget=b;menu.IsOpen=true;};b.ToolTip=priority?"点击修改优先级":"点击修改任务状态";return b;
  }
  UIElement TaskCard(Todo t){
   bool active=Store.Active(t),focus=active&&t.focusDate==Store.Now.ToString("yyyy-MM-dd");var due=Store.Parse(t.dueAt);bool overdue=active&&due.HasValue&&due.Value<Store.Now;
   var body=new StackPanel{Margin=new Thickness(16,14,16,14)};var titleRow=new DockPanel();
   var actions=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(actions,Dock.Right);titleRow.Children.Add(actions);
   if(active){var star=Btn(focus?"★":"☆",()=>Change(d=>Store.SetFocus(d,d.tasks.First(x=>x.id==t.id))));star.ToolTip=focus?"取消今日重点":"设为今日重点（最多三项）";star.Foreground=focus?B("#B9892B"):Muted;star.Background=Brushes.Transparent;star.BorderThickness=new Thickness(0);star.FontSize=18;star.Padding=new Thickness(7,2,7,2);star.Margin=new Thickness(3,0,0,0);actions.Children.Add(star);}
   var edit=Btn("详情",()=>EditTask(t));edit.ToolTip="查看和编辑任务";edit.Background=Brushes.Transparent;edit.BorderThickness=new Thickness(0);edit.Foreground=Muted;edit.Padding=new Thickness(8,5,0,5);edit.Margin=new Thickness(0);actions.Children.Add(edit);
   if(active){var done=Btn("○",()=>Change(d=>Store.Complete(d.tasks.First(x=>x.id==t.id))));done.ToolTip="标记完成 · 可用 Ctrl+Z 撤销";done.FontSize=23;done.Foreground=Blue;done.BorderThickness=new Thickness(0);done.Background=Brushes.Transparent;done.Padding=new Thickness(0);done.Margin=new Thickness(0,0,12,0);done.Width=26;DockPanel.SetDock(done,Dock.Left);titleRow.Children.Add(done);}
   var title=Text(t.title,15,active?Ink:Muted);title.FontWeight=FontWeights.SemiBold;title.Margin=new Thickness(0,3,8,0);if(t.status=="已完成")title.TextDecorations=TextDecorations.Strikethrough;titleRow.Children.Add(title);body.Children.Add(titleRow);
   var meta=new WrapPanel{Margin=new Thickness(active?38:0,9,0,0)};
   if(active){meta.Children.Add(ChoiceTag(t,true));meta.Children.Add(ChoiceTag(t,false));}else meta.Children.Add(Tag(t.status,Muted,B("#F0F3F6")));
   if(focus)meta.Children.Add(Tag("今日重点",B("#B9892B"),B("#FFF6E5")));
   var project=Text(t.category+(string.IsNullOrWhiteSpace(t.project)?"":" / "+t.project),11,Muted);project.VerticalAlignment=VerticalAlignment.Center;project.Margin=new Thickness(1,4,7,4);meta.Children.Add(project);body.Children.Add(meta);
   if(due.HasValue){string label=(overdue?"已逾期 · ":due.Value.Date==Store.Now.Date?"今天截止 · ":due.Value.Date==Store.Now.Date.AddDays(1)?"明天截止 · ":"截止 · ")+due.Value.ToString(due.Value.Year==Store.Now.Year?"M月d日 HH:mm":"yyyy年M月d日 HH:mm");var timing=Text(label,12,overdue?B("#CC625A"):Blue);timing.Margin=new Thickness(active?38:0,9,0,0);body.Children.Add(timing);}
   var rem=Store.NextReminder(t);string details=(!string.IsNullOrEmpty(t.plannedFor)?"计划 "+t.plannedFor:"")+(t.repeat=="每天"||t.repeat=="每周"?"  ·  "+t.repeat:"");if(rem.HasValue)details+=(details.Length>0?"  ·  ":"")+"提醒 "+rem.Value.ToString("M月d日 HH:mm")+(t.reminderEvery>0?"（每隔 "+t.reminderEvery+t.reminderUnit+"）":"");
   if(details.Length>0){var schedule=Text(details.Trim(' ','·'),11,Muted);schedule.Margin=new Thickness(active?38:0,7,0,0);body.Children.Add(schedule);}
   if(!string.IsNullOrWhiteSpace(t.nextAction)){var next=Text("下一步  "+t.nextAction,12,Ink);next.Margin=new Thickness(active?38:0,10,0,0);body.Children.Add(next);}
   if(!string.IsNullOrWhiteSpace(t.notes)){var note=Text(t.notes,12,Muted);note.Margin=new Thickness(0,8,0,0);var expander=new Expander{Header="备注",Content=note,IsExpanded=expandedNotes.Contains(t.id),Foreground=Muted,FontSize=11,Margin=new Thickness(active?38:0,8,0,0)};expander.Expanded+=(s,e)=>expandedNotes.Add(t.id);expander.Collapsed+=(s,e)=>expandedNotes.Remove(t.id);body.Children.Add(expander);}
   if(t.completionHistory!=null&&t.completionHistory.Count>0){var history=Btn("查看完成记录",()=>CompletionHistory(t.id));history.Foreground=Blue;history.BorderThickness=new Thickness(0);history.Padding=new Thickness(0,8,0,0);history.Background=Brushes.Transparent;history.Margin=new Thickness(active?38:0,0,0,0);body.Children.Add(history);}
   var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3)});grid.ColumnDefinitions.Add(new ColumnDefinition());var strip=new Border{Background=active?PriorityInk(t.priority):B("#DCE3E8"),CornerRadius=new CornerRadius(8,0,0,8)};grid.Children.Add(strip);Grid.SetColumn(body,1);grid.Children.Add(body);
   return new Border{Child=grid,Background=Brushes.White,CornerRadius=new CornerRadius(8),BorderBrush=B("#E1E7EB"),BorderThickness=new Thickness(1),Margin=new Thickness(0,0,8,9)};
  }
 }
}
