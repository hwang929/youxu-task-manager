using System;
using System.IO;
using System.Linq;
using System.Windows.Markup;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace TaskSprite {
 public partial class Companion {
  public static int RenderOffline(string root,string output,int width,int height,string view){
   Store.Root=Path.GetFullPath(root);Program.PreviewMode=true;OfflineMode=true;
   var app=new Companion();app.badge=Text("",11,Muted);app.BuildModernBoard();
   app.board.Width=width;app.board.Height=height;
   app.filter=view=="archive"?"已完成":view=="today"?"今天":(view=="week"||view=="weekexpanded")?"本周计划":view=="long"?"长期项目":"全部任务";
   app.viewMode=view=="board"?"看板":(view=="matrix"||view=="matrixdetail")?"四象限":view=="cards"?"卡片":"列表";app.Refresh();
   if(view=="planqa")app.CheckPlanFlows(root);
   if(view=="subtaskqa")app.CheckSubtasks(root);
   if(view=="dashboardqa")app.CheckDashboard(root);
   if(view=="weeklyqa")app.CheckWeekly(root);
   if(view=="schedulerqa")app.CheckScheduler(root);
   if(view=="scrollqa")app.CheckScrolling(root);
   if(view=="archiveqa")app.CheckArchive(root);
   if(view=="scopeqa")app.CheckAllTaskScope(root);
   if(view=="matrixqa")app.CheckMatrix(root);
   if(view=="inlineqa")app.CheckInlineControls(root);
   if(view=="auditqa")app.CheckAudit(root);
   if(view=="reminderqa")app.CheckReminderLogic(root);
   if(view=="matrixdetail"){app.selectedQuadrant=0;app.RenderTasks();}
   if(view=="listfilters")app.filterPanel.Visibility=Visibility.Visible;
   if(view=="weekexpanded"){var e=app.Controls(app.taskList).OfType<Expander>().FirstOrDefault();if(e!=null)e.IsExpanded=true;}
   if(view=="qa")app.CheckStatusFlows(root);
   if(view=="statusqa")app.CheckStatusFlows(root);
   if(view=="detailqa")app.CheckInteractionDetails(root);
   if(view=="details"||view=="edge")app.InspectTask(app.tasks.First(Store.Active));
   if(view=="filtered"){app.priorityControl.SelectedItem="高优先级";app.statusFilterControl.SelectedItem="等待中";app.search.Text="__no_match__";}
   if(view=="feedback")app.SetTaskStatus(app.tasks.First(t=>Store.Active(t)&&t.repeat=="不重复").id,"已完成");
   ((Border)app.board.Content).Background=app.board.Background;
   FrameworkElement content=(FrameworkElement)app.board.Content;
   if(view=="editor"||view=="subtasks"||view=="duecalendar"||view=="quick"||view=="settings"||view=="schedule"||view=="plancalendar"){
    if(view=="editor"||view=="subtasks")app.EditTask(view=="subtasks"?app.tasks.First(t=>t.steps!=null&&t.steps.Count>0):app.tasks.First(Store.Active));else if(view=="duecalendar")app.ChooseTaskDate(app.tasks.First(Store.Active),true);else if(view=="quick")app.QuickAdd();else if(view=="plancalendar")app.ChooseTaskDate(app.tasks.First(Store.Active),false);else if(view=="schedule")app.ChooseDay(Store.Now.Date);else app.Settings();
    content=(FrameworkElement)app.offlineDialog.Content;
   }
   if(view=="exitdialog"||view=="deletedialog"){if(view=="exitdialog")app.RequestExit();else app.DeleteTask(app.tasks.First(Store.Active));content=(FrameworkElement)app.offlineDialog.Content;}
   if(view=="calendar"){
    var calendar=new Calendar{SelectedDate=Store.Now.Date,DisplayDate=Store.Now.Date,FirstDayOfWeek=DayOfWeek.Monday,Language=XmlLanguage.GetLanguage("zh-CN")};
    content=new Border{Background=Brushes.White,Padding=new Thickness(24),Child=calendar};
   }
   if(view=="menu"){
    var menu=new ContextMenu{Visibility=Visibility.Visible,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top};
    foreach(string label in new[]{"高优先级","中优先级","低优先级"})menu.Items.Add(new MenuItem{Header=label,IsCheckable=true,IsChecked=label=="中优先级"});
    menu.Items.Add(new Separator());menu.Items.Add(new MenuItem{Header="查看任务详情"});
    menu.Style=(Style)app.FindResource(typeof(ContextMenu));content=menu;
   }
   if(view=="statusmenu"){
    var menu=app.StateControl(app.tasks.First()).ContextMenu;menu.Visibility=Visibility.Visible;menu.Style=(Style)app.FindResource(typeof(ContextMenu));content=menu;
   }
   content.Measure(new Size(width,height));content.Arrange(new Rect(0,0,width,height));content.UpdateLayout();
   var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);var backdrop=new DrawingVisual();using(var drawing=backdrop.RenderOpen())drawing.DrawRectangle(Brushes.White,null,new Rect(0,0,width,height));bitmap.Render(backdrop);bitmap.Render(content);
   var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
   Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));using(var file=File.Create(output))encoder.Save(file);
   app.exiting=true;app.board.Close();app.Shutdown();return 0;
  }
  void CheckOfflineFlows(string root){
   if(!File.Exists(Path.Combine(root,"preview.fixture")))throw new Exception("UI checks require an isolated QA fixture.");
   var report=new System.Collections.Generic.List<string>();
   Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);report.Add("PASS "+label);};
   check(filter=="工作台"&&workspaceTools.Visibility==Visibility.Collapsed,"home keeps management controls hidden");
   check(nav.Children.Count==4,"navigation retains three primary destinations and more views");
   SelectView("全部任务");check(workspaceTools.Visibility==Visibility.Visible,"all tasks reveals management controls");
   SetViewMode("看板");check(viewMode=="看板"&&Features.Prefs().viewMode=="看板","board selection persists without opening a window");
   SetViewMode("列表");priorityControl.SelectedItem="高优先级";check(priorityFilter=="高优先级","priority filter changes from the actual control event");
   search.Text="__no_matching_task__";check(ContainsText(taskList,"没有找到匹配的事项"),"search renders an empty state");search.Clear();priorityControl.SelectedIndex=0;
   SelectView("工作台");var first=tasks.First(Store.Active);var before=Features.Clone(first);int count=tasks.Count;
   TaskCheck(first).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(Store.Load().tasks.First(t=>t.id==first.id).status=="已完成","completion control writes the isolated task");
   UndoLast();var restored=Store.Load().tasks.First(t=>t.id==first.id);check(restored.status==before.status&&restored.priority==before.priority&&restored.title==before.title&&tasks.Count==count,"undo restores the task without losing records");
   var category=categories.Children.OfType<Button>().First(b=>Convert.ToString(b.Content)=="工作");category.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(categoryFilter=="工作","category segment responds through the real button");
   category=categories.Children.OfType<Button>().First(b=>Convert.ToString(b.Content)=="工作");check(category.Background==Brushes.White&&category.BorderThickness.Left==1,"category segment has an explicit selected surface");
   EditTask(restored);check(offlineDialog!=null&&!offlineDialog.IsVisible,"editor can be built and checked without showing a desktop window");
   foreach(Type kind in new[]{typeof(ContextMenu),typeof(MenuItem),typeof(CheckBox),typeof(Expander),typeof(Calendar),typeof(DatePicker),typeof(ScrollBar)}){var style=(Style)FindResource(kind);check(style.Setters.OfType<Setter>().Any(setter=>setter.Property==Control.TemplateProperty),kind.Name+" uses an application-owned template");}
   File.WriteAllLines(Path.Combine(root,"offline-ui-checks.txt"),report);
  }
  bool ContainsText(DependencyObject parent,string text){var label=parent as TextBlock;if(label!=null&&label.Text.Contains(text))return true;for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)if(ContainsText(VisualTreeHelper.GetChild(parent,i),text))return true;var hc=parent as HeaderedContentControl;if(hc!=null&&Convert.ToString(hc.Header).Contains(text))return true;if(hc!=null&&hc.Header is DependencyObject&&ContainsText((DependencyObject)hc.Header,text))return true;var deco=parent as Decorator;if(deco!=null&&deco.Child!=null&&ContainsText(deco.Child,text))return true;var cc=parent as ContentControl;if(cc!=null&&cc.Content is DependencyObject&&ContainsText((DependencyObject)cc.Content,text))return true;var panel=parent as Panel;if(panel!=null)foreach(UIElement child in panel.Children)if(ContainsText(child,text))return true;return false;}
 }
}
