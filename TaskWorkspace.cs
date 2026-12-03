using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace TaskSprite {
 public partial class Companion {
  Panel workspaceTools;
  bool remainingExpanded;
  void WorkspaceNavigation(){
   nav.Children.Clear();
   foreach(string name in new[]{"工作台","全部任务","已完成"}){
    string key=name;var b=QuietButton(name,()=>SelectView(key));b.FontSize=14;b.MinHeight=43;b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Margin=new Thickness(0,0,0,7);b.Padding=new Thickness(16,11,12,11);b.Foreground=filter==key?Blue:Ink;b.FontWeight=filter==key?FontWeights.SemiBold:FontWeights.Normal;b.Background=filter==key?B("#EAF0FC"):Brushes.Transparent;var navRow=new StackPanel{Orientation=Orientation.Horizontal};var icon=new System.Windows.Shapes.Path{Data=Geometry.Parse(key=="工作台"?"M2,8 L9,2 16,8 M4,7 L4,16 14,16 14,7 M8,16 L8,11 11,11 11,16":key=="全部任务"?"M3,4 L15,4 M3,9 L15,9 M3,14 L15,14":"M3,9 L7,13 15,4"),Stroke=b.Foreground,StrokeThickness=1.4,Width=18,Height=18,Margin=new Thickness(0,0,10,0),VerticalAlignment=VerticalAlignment.Center,Stretch=Stretch.Uniform};navRow.Children.Add(icon);navRow.Children.Add(Text(name,13,b.Foreground));b.Content=navRow;nav.Children.Add(b);
   }
   var more=QuietButton("更多视图  ···",()=>{});more.HorizontalContentAlignment=HorizontalAlignment.Left;more.Margin=new Thickness(8,12,0,0);var menu=new ContextMenu();foreach(string item in new[]{"今天","今日重点","未来七天","已逾期","等待中","已取消"}){string selected=item;var entry=new MenuItem{Header=item,IsCheckable=true,IsChecked=filter==item};entry.Click+=(s,e)=>SelectView(selected);menu.Items.Add(entry);}var records=new MenuItem{Header="完成记录"};records.Click+=(s,e)=>CompletionHistory();menu.Items.Add(new Separator());menu.Items.Add(records);more.Click+=(s,e)=>{menu.PlacementTarget=more;menu.IsOpen=true;};nav.Children.Add(more);
  }
  void RenderWorkspace(){if(taskList==null||rendering)return;rendering=true;try{
   bool home=filter=="工作台";WorkspaceNavigation();ModernCategories();workspaceTools.Visibility=home?Visibility.Collapsed:Visibility.Visible;listSummary.Visibility=Visibility.Collapsed;
   heading.Text=home?"待办事项":filter;summary.Text=home?Store.Now.ToString("M月d日 · dddd",CultureInfo.GetCultureInfo("zh-CN")):filter=="全部任务"?"查看和管理所有未完成事项":filter=="已完成"?"已完成的事项保存在这里":Store.Now.ToString("M月d日 · dddd",CultureInfo.GetCultureInfo("zh-CN"));badge.Text=tasks.Any(Store.Active)?tasks.Count(Store.Active)+" 待办":"有绪";
   filterToggle.Foreground=priorityFilter!="全部优先级"||projectFilterValue!="全部项目"||groupControl.IsChecked==true?Blue:Muted;filterToggle.Content=priorityFilter!="全部优先级"||projectFilterValue!="全部项目"||groupControl.IsChecked==true?"筛选 · 已启用":"筛选 / 排序";
   PaintSegment(listModeButton,viewMode=="列表");PaintSegment(boardModeButton,viewMode=="看板");
   listModeButton.Foreground=viewMode=="列表"?Blue:Muted;boardModeButton.Foreground=viewMode=="看板"?Blue:Muted;listModeButton.FontWeight=viewMode=="列表"?FontWeights.SemiBold:FontWeights.Normal;boardModeButton.FontWeight=viewMode=="看板"?FontWeights.SemiBold:FontWeights.Normal;
   string q=search.Text.Trim();var visible=SortTasks(tasks.Where(Matches).Where(t=>home||priorityFilter=="全部优先级"||t.priority+"优先级"==priorityFilter).Where(t=>q.Length==0||((t.title??"")+" "+(t.project??"")+" "+(t.notes??"")+" "+(t.nextAction??"")).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)).ToList();taskList.Children.Clear();
   if(home){
    visible=visible.OrderBy(t=>t.focusDate==Store.Now.ToString("yyyy-MM-dd")?0:1).ThenBy(t=>Store.Parse(t.dueAt).HasValue&&Store.Parse(t.dueAt).Value<=Store.Now.Date.AddDays(1)?0:1).ThenBy(t=>t.priority=="高"?0:t.priority=="中"?1:2).ThenBy(t=>Store.Parse(t.dueAt)??DateTime.MaxValue).ToList();
    summary.Text=visible.Count+" 件待处理  ·  "+Store.Now.ToString("M月d日 dddd",CultureInfo.GetCultureInfo("zh-CN"));
    if(visible.Count==0){var empty=Text(q.Length>0?"没有找到匹配的事项":"待办已经清空",17,Ink);empty.Margin=new Thickness(0,34,0,10);taskList.Children.Add(empty);taskList.Children.Add(Text("可以记下一件新事项，或回看已完成。",12,Muted));}
    else if(visible.Count>3){var caption=Text("优先处理",12,Muted);caption.Margin=new Thickness(0,8,0,12);taskList.Children.Add(caption);}
    foreach(var t in visible.Take(3))taskList.Children.Add(WorkspaceCard(t));
    if(visible.Count>3){var remaining=new StackPanel{Margin=new Thickness(0,12,0,0)};foreach(var t in visible.Skip(3))remaining.Children.Add(WorkspaceCard(t));var expander=new Expander{Header="其他待处理（"+(visible.Count-3)+"）",Content=remaining,IsExpanded=remainingExpanded,FontSize=13,Foreground=Muted,Margin=new Thickness(0,12,0,0)};expander.Expanded+=(s,e)=>remainingExpanded=true;expander.Collapsed+=(s,e)=>remainingExpanded=false;taskList.Children.Add(expander);}
    var capture=QuietButton("＋ 快速记一件事",QuickAdd);capture.HorizontalAlignment=HorizontalAlignment.Left;capture.Foreground=Blue;capture.FontSize=13;capture.Padding=new Thickness(0,10,0,10);capture.Margin=new Thickness(0,12,0,0);taskList.Children.Add(capture);

   }else if(visible.Count==0){var no=Text(q.Length>0?"没有找到匹配的事项":"这个视图下暂无事项",18,Ink);no.Margin=new Thickness(0,30,0,12);taskList.Children.Add(no);var reset=QuietButton("清除筛选",()=>{search.Clear();categoryFilter="全部";projectFilterValue="全部项目";priorityFilter="全部优先级";priorityControl.SelectedIndex=0;RenderTasks();});reset.Foreground=Blue;taskList.Children.Add(reset);}
   else if(viewMode=="看板")RenderKanban(visible);
   else if(groupControl.IsChecked==true){foreach(var group in visible.GroupBy(GroupFor)){Section(taskList,group.Key,group.Count());taskList.Children.Add(TableHeader());foreach(var t in group)taskList.Children.Add(ModernRow(t));}}
   else{Section(taskList,filter=="已完成"?"已完成事项":"事项",visible.Count);taskList.Children.Add(TableHeader());foreach(var t in visible)taskList.Children.Add(ModernRow(t));}
   footer.Text=Features.Warning??Store.BackupWarning??"";footer.Visibility=footer.Text.Length==0?Visibility.Collapsed:Visibility.Visible;UpdateFeatureControls();
  }finally{rendering=false;}}
  UIElement WorkspaceCard(Todo t){
   var grid=new Grid{Margin=new Thickness(2,0,0,0),MinHeight=83};grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(36)});grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(96)});grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(44)});
   var check=TaskCheck(t);check.Width=23;check.FontSize=23;check.Foreground=B("#A5ADBA");check.VerticalAlignment=VerticalAlignment.Top;check.Margin=new Thickness(0,19,10,0);Cell(grid,check,0);
   var body=new StackPanel{Margin=new Thickness(0,20,15,17)};var title=Text(t.title,16,Ink);title.FontWeight=FontWeights.Medium;title.Cursor=System.Windows.Input.Cursors.Hand;title.MouseLeftButtonUp+=(sender,e)=>EditTask(t);body.Children.Add(title);
   if(!string.IsNullOrWhiteSpace(t.nextAction)){var next=Text(t.nextAction,12,B("#7D8693"));next.Margin=new Thickness(0,6,0,0);body.Children.Add(next);}
   var meta=new WrapPanel{Margin=new Thickness(0,7,0,0)};
   if(t.status!="待办"){var status=StatusText(t);status.Margin=new Thickness(0,0,12,0);meta.Children.Add(status);}
   var date=Store.Parse(t.dueAt);if(date.HasValue){var due=Text(DateLabel(t),11,DateInk(t));due.VerticalAlignment=VerticalAlignment.Center;due.Margin=new Thickness(0,0,12,0);due.ToolTip="截止时间："+date.Value.ToString("yyyy年M月d日 HH:mm");meta.Children.Add(due);}
   if(!string.IsNullOrWhiteSpace(t.project)){var project=Text(t.project,11,Muted);project.Margin=new Thickness(0,0,12,0);project.VerticalAlignment=VerticalAlignment.Center;meta.Children.Add(project);}
   if(t.focusDate==Store.Now.ToString("yyyy-MM-dd")){var focus=Text("今日重点",11,B("#B08A43"));focus.VerticalAlignment=VerticalAlignment.Center;meta.Children.Add(focus);}
   if(meta.Children.Count>0)body.Children.Add(meta);Cell(grid,body,1);
   var priority=PriorityText(t,true);priority.FontSize=11;priority.Foreground=PriorityInk(t.priority);priority.VerticalAlignment=VerticalAlignment.Top;priority.Margin=new Thickness(0,17,0,0);Cell(grid,priority,2);
   var edit=QuietButton("详情",()=>EditTask(t));edit.Foreground=Blue;edit.FontSize=11;edit.Padding=new Thickness(6,5,0,5);edit.Margin=new Thickness(0,17,0,0);Cell(grid,edit,3);
   var border=new Border{Child=grid,Background=Brushes.White,BorderBrush=B("#EBEDF2"),BorderThickness=new Thickness(0,0,0,1)};border.MouseEnter+=(sender,e)=>border.Background=B("#F8F9FC");border.MouseLeave+=(sender,e)=>border.Background=Brushes.White;return border;
  }
 }
}
