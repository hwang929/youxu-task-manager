using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace TaskSprite {
 public class UserPrefs {
  public bool quietEnabled=false,animations=true,sound=true,petVisible=true,petTopmost=true;
  public string viewMode="卡片"; public bool showCompletedToday=true; public bool showCompletedWeek=true;
  public string quietStart="22:00",quietEnd="08:00",sort="智能排序";
  public bool groupProjects=false,boardMaximized=false;
  public double? boardLeft,boardTop;public double boardWidth=1180,boardHeight=800;
 }
 public class TaskDraft {public string key;public string updatedAt;public Dictionary<string,string> values=new Dictionary<string,string>();public Dictionary<string,string> baseValues;}
 public class ReminderEvent {public string taskId,title,at,kind,scheduled;}
 public class UndoItem {public string id;public Todo before,after;}
 public class UndoStep {public string id,at,label;public List<UndoItem> items=new List<UndoItem>();}
 public static partial class Store {
  public static bool IsReminderDue(Todo t,DateTime at){var next=NextReminder(t);return NeedsReminder(t)&&next.HasValue&&next.Value<=at;}
  public static bool SameReminderSchedule(Todo a,Todo b){return b!=null&&Active(b)&&a.reminderAt==b.reminderAt&&a.reminderEvery==b.reminderEvery&&a.reminderUnit==b.reminderUnit&&a.snoozedUntil==b.snoozedUntil&&a.notifiedAt==b.notifiedAt&&a.lastReminderScheduledAt==b.lastReminderScheduledAt;}
  public static void ValidateNewReminder(string time,bool changed,DateTime at){if(time!=null&&changed&&Parse(time).HasValue&&Parse(time).Value<=at)throw new Exception("这个提醒时间已经过去，请选择未来的时间；尚未保存任务。");}
  public static void RequireCurrentReminder(Todo snapshot,Todo current){if(!SameReminderSchedule(snapshot,current))throw new Exception("这个提醒已经更新，请查看面板中的最新任务。");}
  public static void ValidatePlanDate(string date){DateTime parsed;if(!DateTime.TryParseExact(date,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out parsed))throw new Exception("计划日期请使用 yyyy-MM-dd 格式。");}
  public static DateTime SuggestedReminderTime(DateTime at){var next=at.AddMinutes(1);return next.Date.AddMinutes(Math.Ceiling(next.TimeOfDay.TotalMinutes/30)*30);}
  public static bool RemindsOn(Todo t,DateTime day){var next=NextReminder(t);var last=Parse(t.lastReminderScheduledAt);var shown=Parse(t.notifiedAt);return Active(t)&&((next.HasValue&&(next.Value.Date==day.Date||(next.Value.Date<day.Date&&NeedsReminder(t))))||(last.HasValue&&last.Value.Date==day.Date)||(shown.HasValue&&shown.Value.Date==day.Date));}
  public static bool IsTodayTask(Todo t,DateTime day){var due=Parse(t.dueAt);string date=day.ToString("yyyy-MM-dd");return Active(t)&&(t.focusDate==date||PlannedOn(t,day)||(due.HasValue&&due.Value.Date==day.Date)||RemindsOn(t,day));}
  public static bool IsUpcomingTask(Todo t,DateTime day){var dates=new[]{Parse(t.dueAt),NextReminder(t),Parse(t.plannedFor)};return Active(t)&&dates.Any(d=>d.HasValue&&d.Value.Date>=day.Date&&d.Value.Date<=day.Date.AddDays(7));}
 }
 public static partial class Features {
  public static string Warning;
  static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=32*1024*1024};}
  public static string Json(object obj){return Serializer().Serialize(obj);}
  public static T Clone<T>(T obj){return Serializer().Deserialize<T>(Json(obj));}
  static string Data(string name){return Path.Combine(Store.Root,"data",name);}
  static T Locked<T>(Func<T> action){bool held=false;try{try{held=Store.Gate.WaitOne(5000);}catch(AbandonedMutexException){held=true;}if(!held)throw new IOException("数据正在保存，请稍后重试。");return action();}finally{if(held)Store.Gate.ReleaseMutex();}}
  static T Read<T>(string name,Func<T> empty){string path=Data(name);if(!File.Exists(path))return empty();try{return Serializer().Deserialize<T>(File.ReadAllText(path,Encoding.UTF8));}catch{File.Copy(path,path+".invalid-"+DateTime.UtcNow.Ticks+".bak");Warning="已保留损坏文件，并恢复默认设置。";var replacement=empty();Write(name,replacement);return replacement;}}
  static void Write(string name,object obj){string path=Data(name);Directory.CreateDirectory(Path.GetDirectoryName(path));string tmp=path+".tmp";File.WriteAllText(tmp,Json(obj),new UTF8Encoding(false));if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);}
  public static UserPrefs Prefs(){return Locked(()=>Read("settings.json",()=>new UserPrefs())??new UserPrefs());}
  public static void UpdatePrefs(Action<UserPrefs> action){Locked(()=>{var p=Prefs();action(p);Write("settings.json",p);return 0;});}
  public static bool IsQuiet(DateTime local,UserPrefs prefs){
   if(!prefs.quietEnabled)return false;TimeSpan start,end;if(!TimeSpan.TryParseExact(prefs.quietStart,@"hh\:mm",CultureInfo.InvariantCulture,out start)||!TimeSpan.TryParseExact(prefs.quietEnd,@"hh\:mm",CultureInfo.InvariantCulture,out end)||start==end)return false;
   return start<end?local.TimeOfDay>=start&&local.TimeOfDay<end:local.TimeOfDay>=start||local.TimeOfDay<end;
  }
  public static void Log(Todo t,string kind,string scheduled=null){Locked(()=>{var events=Read("reminder-history.json",()=>new List<ReminderEvent>())??new List<ReminderEvent>();if(kind=="免打扰延后"&&events.Any(x=>x.taskId==t.id&&x.kind==kind&&x.scheduled==scheduled))return 0;events.Add(new ReminderEvent{taskId=t.id,title=t.title,at=Store.Stamp,kind=kind,scheduled=scheduled});Write("reminder-history.json",events.Skip(Math.Max(0,events.Count-300)).ToList());return 0;});}
  public static List<ReminderEvent> History(){return Locked(()=>Read("reminder-history.json",()=>new List<ReminderEvent>())??new List<ReminderEvent>());}
  public static void RecordUndo(TaskData before,TaskData after){Locked(()=>{
   var step=new UndoStep{id=Guid.NewGuid().ToString("N"),at=Store.Stamp,label="修改任务"};var old=before.tasks.ToDictionary(x=>x.id);var next=after.tasks.ToDictionary(x=>x.id);
   foreach(string id in old.Keys.Union(next.Keys)){Todo a,b;old.TryGetValue(id,out a);next.TryGetValue(id,out b);if(Json(a)!=Json(b))step.items.Add(new UndoItem{id=id,before=Clone(a),after=Clone(b)});}
   if(step.items.Count==0)return 0;
   if(step.items.All(x=>x.before==null))step.label="新增任务";else if(step.items.Any(x=>x.before!=null&&x.after!=null&&x.before.status!=x.after.status&&x.after.status=="已完成"))step.label="完成任务";
   var steps=Read("undo.json",()=>new List<UndoStep>())??new List<UndoStep>();steps.Add(step);Write("undo.json",steps.Skip(Math.Max(0,steps.Count-20)).ToList());return 0;
  });}
  public static List<UndoStep> UndoSteps(){return Locked(()=>Read("undo.json",()=>new List<UndoStep>())??new List<UndoStep>());}
  public static string Undo(){return Locked(()=>{
   var steps=UndoSteps();if(steps.Count==0)throw new Exception("没有可以撤销的操作。");var step=steps.Last();
   Store.Edit(d=>{foreach(var item in step.items){var current=d.tasks.FirstOrDefault(x=>x.id==item.id);if(Json(current)!=Json(item.after))throw new Exception("相关任务已有后续变化，请先检查任务，避免覆盖新内容。");}foreach(var item in step.items){d.tasks.RemoveAll(x=>x.id==item.id);if(item.before!=null)d.tasks.Add(Clone(item.before));}},false,false);
   steps.RemoveAt(steps.Count-1);Write("undo.json",steps);return step.label;
  });}
  static string DraftPath(string key){if(string.IsNullOrEmpty(key)||!System.Text.RegularExpressions.Regex.IsMatch(key,@"^[A-Za-z0-9_-]+$"))throw new Exception("草稿编号不正确。");return "drafts/"+key+".json";}
  public static TaskDraft Draft(string key){return Locked(()=>Read<TaskDraft>(DraftPath(key),()=>null));}
  public static Dictionary<string,string> MergeDraft(TaskDraft draft,Dictionary<string,string> current){if(draft.baseValues==null)return draft.values;var merged=new Dictionary<string,string>(current);foreach(var pair in draft.values){string baseline;if(!draft.baseValues.TryGetValue(pair.Key,out baseline)||baseline!=pair.Value)merged[pair.Key]=pair.Value;}return merged;}
  public static void SaveDraft(TaskDraft draft){Locked(()=>{draft.updatedAt=Store.Stamp;Write(DraftPath(draft.key),draft);return 0;});}
  public static void RemoveDraft(string key){Locked(()=>{string path=Data(DraftPath(key));if(File.Exists(path))File.Delete(path);if(File.Exists(path+".bak"))File.Delete(path+".bak");return 0;});}
  public static List<TaskDraft> Drafts(){return Locked(()=>{string dir=Data("drafts");if(!Directory.Exists(dir))return new List<TaskDraft>();var list=new List<TaskDraft>();foreach(string file in Directory.GetFiles(dir,"*.json")){var d=Read<TaskDraft>("drafts/"+Path.GetFileName(file),()=>null);if(d!=null)list.Add(d);}return list.OrderByDescending(d=>d.updatedAt).ToList();});}
  public static void Restore(string path){Locked(()=>{
   string folder=Path.GetFullPath(Data("backups"))+Path.DirectorySeparatorChar;path=Path.GetFullPath(path);if(!path.StartsWith(folder,StringComparison.OrdinalIgnoreCase)||Path.GetExtension(path)!=".json")throw new Exception("只能恢复有绪备份目录中的记录。");var incoming=Store.Decode(File.ReadAllText(path,Encoding.UTF8));
   File.Copy(Store.DataPath,Path.Combine(folder,"before-restore-"+DateTime.UtcNow.Ticks+".json"));Store.Edit(d=>d.tasks=Clone(incoming.tasks),true,false);return 0;
  });}
 }
 public partial class Companion {
  Image petImage;TranslateTransform petFloat;ScaleTransform petScale;RotateTransform petTilt;
  DispatcherTimer featureTimer,windowTimer;string lastRendered;bool restoringBoard;
  ComboBox sortControl,projectControl;Button undoControl,draftControl;CheckBox groupControl;
  string projectFilterValue="全部项目";HashSet<string> expandedNotes=new HashSet<string>();
  List<Action> draftFlushers=new List<Action>();Window activeEditor;
  class DraftGuard {public bool committed,approved;public Action Commit;}
  DraftGuard ProtectDraft(Window w,string key,Func<Dictionary<string,string>> capture,Action<Dictionary<string,string>> restore,Action saveTask){
   var guard=new DraftGuard();string baseline=Features.Json(capture()),lastSaved=null;var baseValues=capture();var draft=Features.Draft(key);if(draft!=null)restore(Features.MergeDraft(draft,baseValues));
   Func<bool> meaningful=()=>{var values=capture();return new[]{"title","notes","next","project","due.date","rem.date","plan.date"}.Any(k=>values.ContainsKey(k)&&!string.IsNullOrWhiteSpace(values[k]));};
   Action flush=()=>{if(guard.committed)return;var values=capture();string fingerprint=Features.Json(values);if(fingerprint==baseline){if(lastSaved!=null||draft!=null){Features.RemoveDraft(key);lastSaved=null;draft=null;}return;}if(meaningful()&&fingerprint!=lastSaved){Features.SaveDraft(new TaskDraft{key=key,values=values,baseValues=baseValues});lastSaved=fingerprint;}};
   guard.Commit=()=>{guard.committed=true;try{Features.RemoveDraft(key);}catch(Exception ex){Features.Warning="任务已保存，但草稿未能清理："+ex.Message;}};
   draftFlushers.Add(flush);activeEditor=w;
   w.Closing+=(s,e)=>{
    if(guard.committed||guard.approved)return;
    if(exiting){flush();return;}
    if(!meaningful()||Features.Json(capture())==baseline){try{Features.RemoveDraft(key);}catch{}return;}
    e.Cancel=true;int answer=DraftCloseChoice(w);
    if(answer==1){w.Dispatcher.BeginInvoke(saveTask);return;}
    if(answer==2){flush();guard.approved=true;w.Dispatcher.BeginInvoke(new Action(()=>w.Close()));}
    else if(answer==3){Features.RemoveDraft(key);guard.approved=true;w.Dispatcher.BeginInvoke(new Action(()=>w.Close()));}
   };
   w.Closed+=(s,e)=>{draftFlushers.Remove(flush);if(activeEditor==w)activeEditor=null;UpdateFeatureControls();};return guard;
  }
  int DraftCloseChoice(Window owner){StackPanel p;var dialog=SmallDialog("任务尚未保存",480,300,out p);dialog.Owner=owner;p.Children.Add(Text("保存为任务，或保留草稿稍后继续。",13,Muted));int answer=0;var buttons=new Grid{Margin=new Thickness(0,20,0,0)};buttons.ColumnDefinitions.Add(new ColumnDefinition());buttons.ColumnDefinitions.Add(new ColumnDefinition());buttons.RowDefinitions.Add(new RowDefinition());buttons.RowDefinitions.Add(new RowDefinition());p.Children.Add(buttons);var options=new[]{"保存任务","保留草稿","放弃更改","继续编辑"};for(int i=0;i<4;i++){int n=i;var b=Btn(options[i],()=>{answer=n==3?0:n+1;dialog.Close();},i==0);b.Margin=new Thickness(0,0,10,10);b.HorizontalAlignment=HorizontalAlignment.Stretch;Grid.SetColumn(b,i%2);Grid.SetRow(b,i/2);buttons.Children.Add(b);}dialog.ShowDialog();return answer;}
  static string DraftValue(Dictionary<string,string> data,string key,string fallback=""){string value;return data.TryGetValue(key,out value)?value??"":fallback;}
  static string DraftDate(DateEntry entry){return entry.Date.SelectedDate.HasValue?entry.Date.SelectedDate.Value.ToString("yyyy-MM-dd"):entry.Date.Text;}
  static void RestoreDraftDate(DateEntry entry,string value){DateTime date;if(DateTime.TryParse(value,CultureInfo.InvariantCulture,DateTimeStyles.None,out date))entry.Date.SelectedDate=date.Date;else{entry.Date.SelectedDate=null;entry.Date.Text=value??"";}}
  void SetupPetMotion(){
   petScale=new ScaleTransform(1,1);petTilt=new RotateTransform(0);petFloat=new TranslateTransform(0,0);var transforms=new TransformGroup();transforms.Children.Add(petScale);transforms.Children.Add(petTilt);transforms.Children.Add(petFloat);petImage.RenderTransform=transforms;ApplyPetMotion();
  }
  void ApplyPetMotion(){if(petFloat==null)return;petFloat.BeginAnimation(TranslateTransform.YProperty,null);petScale.BeginAnimation(ScaleTransform.ScaleYProperty,null);petFloat.Y=0;petScale.ScaleY=1;if(!Features.Prefs().animations)return;
   petFloat.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-3,3,new Duration(TimeSpan.FromSeconds(2.2))){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});
   petScale.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(.98,1.02,new Duration(TimeSpan.FromSeconds(2.2))){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});
  }
  void PetReact(){if(petTilt==null||!Features.Prefs().animations)return;var motion=new DoubleAnimationUsingKeyFrames{Duration=TimeSpan.FromSeconds(.65),FillBehavior=FillBehavior.Stop};motion.KeyFrames.Add(new EasingDoubleKeyFrame(-6,KeyTime.FromPercent(.2)));motion.KeyFrames.Add(new EasingDoubleKeyFrame(5,KeyTime.FromPercent(.5)));motion.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromPercent(1)));petTilt.BeginAnimation(RotateTransform.AngleProperty,motion);}
  void StartFeatureTimers(){featureTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};featureTimer.Tick+=(s,e)=>{try{foreach(var save in draftFlushers.ToArray())save();}catch(Exception ex){if(footer!=null){footer.Text="草稿保存失败："+ex.Message;footer.Visibility=Visibility.Visible;}}};featureTimer.Start();}
  void RestoreBoardState(){
   restoringBoard=true;var p=Features.Prefs();var area=SystemParameters.WorkArea;board.MinWidth=Math.Min(900,area.Width-24);board.MinHeight=Math.Min(640,area.Height-24);board.Width=Math.Max(board.MinWidth,Math.Min(p.boardWidth,area.Width-24));board.Height=Math.Max(board.MinHeight,Math.Min(p.boardHeight,area.Height-24));
   if(p.boardLeft.HasValue&&p.boardTop.HasValue){board.WindowStartupLocation=WindowStartupLocation.Manual;board.Left=Math.Max(area.Left,Math.Min(p.boardLeft.Value,area.Right-board.Width));board.Top=Math.Max(area.Top,Math.Min(p.boardTop.Value,area.Bottom-board.Height));}if(p.boardMaximized)board.WindowState=WindowState.Maximized;restoringBoard=false;
   windowTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};windowTimer.Tick+=(s,e)=>{windowTimer.Stop();SaveBoardState();};board.LocationChanged+=(s,e)=>QueueWindowSave();board.SizeChanged+=(s,e)=>QueueWindowSave();board.StateChanged+=(s,e)=>QueueWindowSave();
  }
  void QueueWindowSave(){if(restoringBoard||windowTimer==null)return;windowTimer.Stop();windowTimer.Start();}
  void SaveBoardState(){if(board==null||restoringBoard)return;var bounds=board.WindowState==WindowState.Normal?new Rect(board.Left,board.Top,board.Width,board.Height):board.RestoreBounds;if(bounds.IsEmpty||double.IsNaN(bounds.Left))return;Features.UpdatePrefs(p=>{p.boardLeft=bounds.Left;p.boardTop=bounds.Top;p.boardWidth=bounds.Width;p.boardHeight=bounds.Height;if(board.WindowState!=WindowState.Minimized)p.boardMaximized=board.WindowState==WindowState.Maximized;});}
  void AddTaskControls(Panel parent){
   var row=new DockPanel{Margin=new Thickness(0,0,0,15)};parent.Children.Add(row);
   undoControl=Btn("撤销",UndoLast);undoControl.ToolTip="撤销上一步（Ctrl+Z）";DockPanel.SetDock(undoControl,Dock.Right);row.Children.Add(undoControl);
   draftControl=Btn("草稿",DraftList);DockPanel.SetDock(draftControl,Dock.Right);row.Children.Add(draftControl);
   var left=new WrapPanel();row.Children.Add(left);
   var projectBox=new StackPanel{Margin=new Thickness(0,0,12,8)};projectBox.Children.Add(Text("项目筛选",11,Muted));left.Children.Add(projectBox);
   projectControl=new ComboBox{Width=145,Height=35,IsEditable=true,IsReadOnly=true,Text="全部项目",Margin=new Thickness(0,5,0,0)};StyleTime(projectControl);projectControl.SelectionChanged+=(s,e)=>{if(!rendering){projectFilterValue=Convert.ToString(projectControl.SelectedItem)??"全部项目";RenderTasks();}};projectBox.Children.Add(projectControl);
   var priorityBox=new StackPanel{Margin=new Thickness(0,0,12,8)};priorityBox.Children.Add(Text("优先级筛选",11,Muted));left.Children.Add(priorityBox);
   priorityControl=new ComboBox{Width=125,Height=35,IsEditable=true,IsReadOnly=true,ItemsSource=new[]{"全部优先级","高优先级","中优先级","低优先级"},SelectedIndex=0,Margin=new Thickness(0,5,0,0)};StyleTime(priorityControl);priorityControl.SelectionChanged+=(s,e)=>{if(!rendering){priorityFilter=Convert.ToString(priorityControl.SelectedItem);RenderTasks();}};priorityBox.Children.Add(priorityControl);
   var sortBox=new StackPanel{Margin=new Thickness(0,0,12,8)};sortBox.Children.Add(Text("排序方式",11,Muted));left.Children.Add(sortBox);
   var prefs=Features.Prefs();sortControl=new ComboBox{Width=145,Height=35,IsEditable=true,IsReadOnly=true,ItemsSource=new[]{"智能排序","截止时间","优先级","最近更新","计划日期"},SelectedItem=prefs.sort,Margin=new Thickness(0,5,0,0)};if(sortControl.SelectedIndex<0)sortControl.SelectedIndex=0;StyleTime(sortControl);sortControl.ToolTip="智能排序：优先级 → 截止日期";sortControl.SelectionChanged+=(s,e)=>{if(!rendering){Features.UpdatePrefs(p=>p.sort=Convert.ToString(sortControl.SelectedItem));RenderTasks();}};sortBox.Children.Add(sortControl);
   groupControl=new CheckBox{Content="按项目分组",IsChecked=prefs.groupProjects,VerticalAlignment=VerticalAlignment.Center,Foreground=Muted,FontSize=12,Margin=new Thickness(0,23,0,8)};groupControl.Click+=(s,e)=>{Features.UpdatePrefs(p=>p.groupProjects=groupControl.IsChecked==true);RenderTasks();};left.Children.Add(groupControl);
  }

  void UpdateFeatureControls(){if(undoControl==null)return;undoControl.IsEnabled=Features.UndoSteps().Count>0;int drafts=Features.Drafts().Count;draftControl.Content="草稿 "+drafts;draftControl.Visibility=drafts>0?Visibility.Visible:Visibility.Collapsed;
   var options=new[]{"全部项目"}.Concat(tasks.Select(t=>string.IsNullOrWhiteSpace(t.project)?"未分组":t.project).Distinct().OrderBy(x=>x)).ToArray();var previous=projectControl.ItemsSource as string[];if(previous==null||!previous.SequenceEqual(options)){bool was=rendering;rendering=true;projectControl.ItemsSource=options;if(!options.Contains(projectFilterValue))projectFilterValue="全部项目";projectControl.SelectedItem=projectFilterValue;rendering=was;}
  }
  void UndoLast(){try{Features.Undo();ClearStatusFeedback();lastRendered=null;Refresh();PetReact();}catch(Exception ex){Error(ex);}}
  IEnumerable<Todo> SortTasks(IEnumerable<Todo> source){string sort=Convert.ToString(sortControl.SelectedItem)??"截止时间";var pinned=source.OrderBy(t=>0);if(sort=="优先级"||sort=="智能排序")return pinned.ThenBy(t=>t.priority=="高"?0:t.priority=="中"?1:2).ThenBy(t=>Store.Parse(t.dueAt)??DateTime.MaxValue);if(sort=="最近更新")return pinned.ThenByDescending(t=>Store.Parse(t.updatedAt)??DateTime.MinValue);if(sort=="计划日期")return pinned.ThenBy(t=>string.IsNullOrEmpty(t.plannedFor)?"9999-12-31":t.plannedFor).ThenBy(t=>Store.Parse(t.dueAt)??DateTime.MaxValue);return pinned.ThenBy(t=>Store.Parse(t.dueAt)??DateTime.MaxValue).ThenBy(t=>t.priority=="高"?0:t.priority=="中"?1:2);}
  string GroupFor(Todo t){string today=Store.Now.ToString("yyyy-MM-dd");if(filter=="今天"){if(t.focusDate==today)return "今日重点";var due=Store.Parse(t.dueAt);if(due.HasValue&&due.Value.Date==Store.Now.Date)return "今天必须完成";return Store.RemindsOn(t,Store.Now)?"今天提醒":"今天想做";}return categoryFilter=="全部"?t.category+" / "+(string.IsNullOrWhiteSpace(t.project)?"未分组":t.project):(string.IsNullOrWhiteSpace(t.project)?"未分组":t.project);}
  class VisibleReminder {public Window window;public Panel card;public Todo snapshot;}
  List<VisibleReminder> visibleReminders=new List<VisibleReminder>();
  void TrackReminderCard(Window w,Todo t,Panel card){visibleReminders.Add(new VisibleReminder{window=w,card=card,snapshot=Features.Clone(t)});w.Closed+=(s,e)=>{foreach(var entry in visibleReminders.Where(x=>x.window==w).ToList()){if(entry.card.Visibility==Visibility.Visible)try{Features.Log(entry.snapshot,"已关闭提醒");}catch{}visibleReminders.Remove(entry);}};}
  void DismissReminderCard(Window w,Panel card){card.Visibility=Visibility.Collapsed;visibleReminders.RemoveAll(x=>x.window==w&&x.card==card);var update=w.Tag as Action;if(update!=null)update();if(!visibleReminders.Any(x=>x.window==w))w.Close();}
  void SyncReminderWindows(TaskData data){foreach(var entry in visibleReminders.ToArray()){var current=data.tasks.FirstOrDefault(t=>t.id==entry.snapshot.id);var old=entry.snapshot;if(!Store.SameReminderSchedule(old,current)){try{Features.Log(old,"提醒已撤回（任务已调整）");}catch{}DismissReminderCard(entry.window,entry.card);}else if(current.title!=old.title){var title=entry.card.Children.OfType<TextBlock>().FirstOrDefault();if(title!=null)title.Text=current.title;entry.snapshot.title=current.title;}}}
  void CustomSnooze(Todo task,Action<string> apply){StackPanel p;var w=SmallDialog("稍后提醒",490,340,out p);w.Topmost=true;var date=DateField(p,"提醒时间 · 北京时间",Store.Format(Store.Now.AddMinutes(15)));var error=Text("",12,Brushes.IndianRed);error.Margin=new Thickness(0,10,0,10);p.Children.Add(error);var save=Btn("确定",()=>{try{string time=date.Read();if(time==null||Store.Parse(time)<=Store.Now)throw new Exception("请选择未来的时间。");apply(time);w.Close();}catch(Exception ex){error.Text=ex.Message;}},true);save.HorizontalAlignment=HorizontalAlignment.Right;p.Children.Add(save);PresentDialog(w);}
  void DraftList(){StackPanel p;var w=SmallDialog("未完成的草稿",520,480,out p);foreach(var d in Features.Drafts()){var draft=d;string title=d.values.ContainsKey("title")?d.values["title"]:"未命名任务";var button=Btn(title.Length==0?"未命名任务":title,()=>{w.Close();if(draft.key=="quick")QuickAdd();else if(draft.key=="new")EditTask(null);else{var task=Store.Load().tasks.FirstOrDefault(t=>t.id==draft.key);if(task!=null)EditTask(task);else Error(new Exception("原任务已被移除，草稿文件仍保存在数据目录。"));}});button.Margin=new Thickness(0,0,0,10);button.HorizontalContentAlignment=HorizontalAlignment.Left;p.Children.Add(button);}PresentDialog(w);}
  void ReminderHistory(){StackPanel p;var w=SmallDialog("提醒记录",570,600,out p);var history=Features.History().OrderByDescending(x=>x.at).ToList();if(history.Count==0)p.Children.Add(Text("暂无记录",14,Muted));foreach(var item in history){var card=FormCard(p);var name=Text(item.title,14,Ink);name.Margin=new Thickness(0,9,0,8);card.Children.Add(name);card.Children.Add(Text((Store.Parse(item.at)??Store.Now).ToString("MM-dd HH:mm")+" · "+item.kind,12,Muted));}PresentDialog(w);}
  void AddReminderSettings(Panel parent){
   var prefs=Features.Prefs();var motion=FormCard(parent);var heading=Text("小精灵",16,Ink);heading.Margin=new Thickness(0,12,0,14);motion.Children.Add(heading);
   var animated=new CheckBox{Content="动态效果",IsChecked=prefs.animations,FontSize=14,Foreground=Ink,Margin=new Thickness(0,0,0,12)};motion.Children.Add(animated);animated.Click+=(s,e)=>{Features.UpdatePrefs(p=>p.animations=animated.IsChecked==true);ApplyPetMotion();};
   var sound=new CheckBox{Content="提醒声音",IsChecked=prefs.sound,FontSize=14,Foreground=Ink};motion.Children.Add(sound);sound.Click+=(s,e)=>Features.UpdatePrefs(p=>p.sound=sound.IsChecked==true);
   var quiet=FormCard(parent);var h=Text("免打扰",16,Ink);h.Margin=new Thickness(0,12,0,14);quiet.Children.Add(h);var enabled=new CheckBox{Content="启用免打扰时段",IsChecked=prefs.quietEnabled,FontSize=14,Foreground=Ink,Margin=new Thickness(0,0,0,14)};quiet.Children.Add(enabled);
   var row=new StackPanel{Orientation=Orientation.Horizontal};quiet.Children.Add(row);var times=Enumerable.Range(0,48).Select(i=>TimeSpan.FromMinutes(i*30).ToString(@"hh\:mm")).ToArray();var start=new ComboBox{ItemsSource=times,Text=prefs.quietStart,IsEditable=true,Width=110,Height=38};StyleTime(start);row.Children.Add(start);var to=Text("至",13,Muted);to.VerticalAlignment=VerticalAlignment.Center;to.Margin=new Thickness(12,0,12,0);row.Children.Add(to);var end=new ComboBox{ItemsSource=times,Text=prefs.quietEnd,IsEditable=true,Width=110,Height=38};StyleTime(end);row.Children.Add(end);
   var error=Text("",11,Brushes.IndianRed);error.Margin=new Thickness(0,9,0,8);quiet.Children.Add(error);Action save=()=>{TimeSpan a,b;if(!TimeSpan.TryParseExact(start.Text.Trim(),@"hh\:mm",CultureInfo.InvariantCulture,out a)||!TimeSpan.TryParseExact(end.Text.Trim(),@"hh\:mm",CultureInfo.InvariantCulture,out b)||a==b)throw new Exception("请输入不同的开始与结束时间，例如 22:00 至 08:00。");Features.UpdatePrefs(p=>{p.quietEnabled=enabled.IsChecked==true;p.quietStart=start.Text.Trim();p.quietEnd=end.Text.Trim();});error.Text="已保存";error.Foreground=Blue;};
   enabled.Click+=(s,e)=>{try{if(enabled.IsChecked==false){Features.UpdatePrefs(p=>p.quietEnabled=false);error.Text="";}else save();}catch(Exception ex){enabled.IsChecked=false;error.Foreground=Brushes.IndianRed;error.Text=ex.Message;}};
   var actions=new StackPanel{Orientation=Orientation.Horizontal};actions.Children.Add(Btn("保存时段",()=>{try{save();}catch(Exception ex){error.Foreground=Brushes.IndianRed;error.Text=ex.Message;}}));actions.Children.Add(Btn("提醒记录",ReminderHistory));actions.Children.Add(Btn("测试提醒",TestReminders));quiet.Children.Add(actions);var note=Text("北京时间。期间暂缓弹窗和声音，结束后补发未处理的提醒。",11,Muted);note.Margin=new Thickness(0,12,0,0);quiet.Children.Add(note);
  }
  bool ConfirmAction(Window owner,string title,string message,string action){StackPanel p;var w=SmallDialog(title,490,300,out p);w.Owner=owner;p.Children.Add(Text(message,14,Ink));bool yes=false;var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,24,0,0)};row.Children.Add(Btn("取消",()=>w.Close()));row.Children.Add(Btn(action,()=>{yes=true;w.Close();},true));p.Children.Add(row);PresentDialog(w);return yes;}
  void RestoreBackups(){
   StackPanel p;var w=SmallDialog("恢复备份",560,560,out p);string folder=Path.Combine(Store.Root,"data","backups");var files=Directory.Exists(folder)?Directory.GetFiles(folder,"*.json").OrderByDescending(File.GetCreationTimeUtc).ToArray():new string[0];
   if(files.Length==0)p.Children.Add(Text("暂无备份",14,Muted));foreach(var file in files){string path=file;var card=FormCard(p);string name=Path.GetFileNameWithoutExtension(path);string label=name.StartsWith("tasks-")?name.Substring(6):name.StartsWith("before-upgrade")?"更新前 · "+File.GetCreationTimeUtc(path).AddHours(8).ToString("yyyy-MM-dd HH:mm"):"恢复前 · "+File.GetCreationTimeUtc(path).AddHours(8).ToString("yyyy-MM-dd HH:mm");var row=new DockPanel{Margin=new Thickness(0,10,0,0)};var button=Btn("恢复",()=>{try{var data=Store.Decode(File.ReadAllText(path,Encoding.UTF8));if(!ConfirmAction(w,"恢复这个备份？","将以备份中的 "+data.tasks.Count+" 项任务替换当前列表。当前列表会先备份，恢复后也可以撤销。","恢复"))return;Features.Restore(path);lastRendered=null;Refresh();w.Close();}catch(Exception ex){Error(ex);}});DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);var title=Text(label,14,Ink);title.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(title);card.Children.Add(row);}PresentDialog(w);
  }
 }
}
