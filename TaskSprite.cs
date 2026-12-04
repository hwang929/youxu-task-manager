using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Data;
using System.Windows.Media.Animation;
using Forms = System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.6.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.6.0.0")]

namespace TaskSprite {
 public class Todo {
  public string id {get;set;} public string title {get;set;} public string category {get;set;}
  public string status {get;set;} public string priority {get;set;} public string dueAt {get;set;}
  public string reminderAt {get;set;} public string notifiedAt {get;set;} public string notes {get;set;}
  public string nextAction {get;set;} public string repeat {get;set;} public string createdAt {get;set;}
  public string updatedAt {get;set;} public string completedAt {get;set;}
  public int reminderEvery {get;set;} public string reminderUnit {get;set;}
  public string focusDate {get;set;} public string snoozedUntil {get;set;}
  public string project {get;set;} public string plannedFor {get;set;} public string plannedUntil {get;set;}
  public string lastReminderScheduledAt {get;set;}
  public string startDate {get;set;} public bool longTerm {get;set;} public bool dueDateOnly {get;set;} public bool isDemo {get;set;} public List<PlanStep> steps {get;set;}
  public List<CompletionRecord> completionHistory {get;set;}
 }
 public class TaskData { public int schemaVersion=1; public List<Todo> tasks=new List<Todo>(); }
 public static partial class Store {
  public static string Root=AppDomain.CurrentDomain.BaseDirectory;
  public static string DataPath { get {return Path.Combine(Root,"data","tasks.json");} }
  static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32*1024*1024};
  static DateTime lastBackupInput=DateTime.MinValue;public static string BackupWarning;
  static Mutex gate=new Mutex(false,"Local\\TaskSpriteData_20261021_hwang");
  internal static Mutex Gate {get{return gate;}}
  public static DateTime Now {get{return DateTime.UtcNow.AddHours(8);}}
  public static string Stamp {get{return Now.ToString("yyyy-MM-ddTHH:mm:ss",CultureInfo.InvariantCulture)+"+08:00";}}
  public static DateTime? Parse(string s) {DateTimeOffset d;return DateTimeOffset.TryParse(s,CultureInfo.InvariantCulture,DateTimeStyles.None,out d)?(DateTime?)d.ToOffset(TimeSpan.FromHours(8)).DateTime:null;}
  public static TaskData Load(){ return Edit(null); }
  public static TaskData Edit(Action<TaskData> action,bool trackUndo=true,bool recordCompletion=true) {
   bool held=false;try {
    try {held=gate.WaitOne(5000);}catch(AbandonedMutexException){held=true;}
    if(!held)throw new IOException("任务数据正在使用，请稍后重试。");
    Directory.CreateDirectory(Path.GetDirectoryName(DataPath));
    TaskData d;
    if(File.Exists(DataPath)) { d=Decode(File.ReadAllText(DataPath,Encoding.UTF8)); }
    else d=new TaskData();
    if(action!=null||!File.Exists(DataPath)) {
     string before=json.Serialize(d);if(action!=null)action(d);if(recordCompletion)RecordStatusCompletions(json.Deserialize<TaskData>(before),d);string after=json.Serialize(d);Decode(after);
     if(before!=after||!File.Exists(DataPath)){
     string temp=DataPath+".tmp"; File.WriteAllText(temp,after,new UTF8Encoding(false));
     if(File.Exists(DataPath))File.Replace(temp,DataPath,DataPath+".bak");else File.Move(temp,DataPath);
     if(trackUndo&&action!=null)try{Features.RecordUndo(json.Deserialize<TaskData>(before),d);}catch(Exception ex){Features.Warning="撤销记录未保存："+ex.Message;}
     }
    }
    try{BackupDaily();BackupWarning=null;}catch(Exception ex){BackupWarning=ex.Message;}return d;
   } finally{if(held)gate.ReleaseMutex();}
  }
  public static bool Active(Todo t){return t.status!="已完成"&&t.status!="已取消";}
  static void BackupDaily(){
   if(!File.Exists(DataPath))return;DateTime stamp=File.GetLastWriteTimeUtc(DataPath);string dir=Path.Combine(Root,"data","backups");Directory.CreateDirectory(dir);
   string backup=Path.Combine(dir,"tasks-"+Now.ToString("yyyy-MM-dd")+".json");if(lastBackupInput==stamp&&File.Exists(backup))return;File.Copy(DataPath,backup+".tmp",true);if(File.Exists(backup))File.Replace(backup+".tmp",backup,null);else File.Move(backup+".tmp",backup);
   lastBackupInput=stamp;
  }
  public static void SetFocus(TaskData d,Todo t){if(!Active(t))throw new Exception("请先重新打开任务。");string today=Now.ToString("yyyy-MM-dd");if(t.focusDate==today){t.focusDate=null;t.updatedAt=Stamp;return;}if(d.tasks.Count(x=>Active(x)&&x.focusDate==today)>=3)throw new Exception("今天已选好三件重点，先取消一项再添加。");t.focusDate=today;t.updatedAt=Stamp;}
  public static void Snooze(Todo t,int minutes){t.snoozedUntil=Format(Now.AddMinutes(minutes));t.updatedAt=Stamp;}
  public static DateTime? NextReminder(Todo t){return Parse(t.snoozedUntil)??Parse(t.reminderAt);}
  public static TaskData Decode(string text){var d=json.Deserialize<TaskData>(text);if(d==null||d.schemaVersion!=1||d.tasks==null)throw new Exception("不是有效的有绪备份。");foreach(var t in d.tasks){if(t==null||string.IsNullOrWhiteSpace(t.id)||string.IsNullOrWhiteSpace(t.title)||!new[]{"个人","工作"}.Contains(t.category)||!new[]{"待办","进行中","等待中","已完成","已取消"}.Contains(t.status)||!new[]{"高","中","低"}.Contains(t.priority)||!new[]{"不重复","每天","每周"}.Contains(t.repeat)||t.reminderEvery<0||t.reminderEvery>3650)throw new Exception("备份中的任务格式不正确。");if(t.reminderEvery>0&&(!new[]{"分钟","小时","天","周"}.Contains(t.reminderUnit)||!Parse(t.reminderAt).HasValue))throw new Exception("备份中的提醒格式不正确。");if(t.completionHistory!=null&&t.completionHistory.Any(x=>x==null||string.IsNullOrEmpty(x.id)||string.IsNullOrEmpty(x.title)||!Parse(x.at).HasValue))throw new Exception("完成记录格式不正确。");if(!string.IsNullOrEmpty(t.plannedFor))ValidatePlanDate(t.plannedFor);if(!string.IsNullOrEmpty(t.plannedUntil)){ValidatePlanDate(t.plannedUntil);if(string.IsNullOrEmpty(t.plannedFor)||String.CompareOrdinal(t.plannedUntil,t.plannedFor)<0)throw new Exception("计划日期范围不正确。");}if(!string.IsNullOrEmpty(t.startDate))ValidatePlanDate(t.startDate);if(t.steps!=null&&t.steps.Any(s=>s==null||string.IsNullOrWhiteSpace(s.title)))throw new Exception("子任务标题不能为空。");foreach(var s in new[]{t.dueAt,t.reminderAt,t.snoozedUntil})if(!string.IsNullOrEmpty(s)&&!Parse(s).HasValue)throw new Exception("备份中的时间格式不正确。");}if(d.tasks.Select(t=>t.id).Distinct().Count()!=d.tasks.Count)throw new Exception("备份存在重复编号。");return d;}
  public static void Import(TaskData incoming){Edit(d=>{foreach(var t in incoming.tasks){var old=d.tasks.FirstOrDefault(x=>x.id==t.id);if(old==null)d.tasks.Add(t);else if((Parse(t.updatedAt)??DateTime.MinValue)>(Parse(old.updatedAt)??DateTime.MinValue)){d.tasks.Remove(old);d.tasks.Add(t);}}},true,false);}
  public static void Complete(Todo t) {
   if(!Active(t))return;
   AddCompletion(t);
   t.snoozedUntil=null;t.focusDate=null;
   if(t.repeat=="每天"||t.repeat=="每周") {
    int days=t.repeat=="每天"?1:7;
    var due=Parse(t.dueAt);var rem=Parse(t.reminderAt);
    if(due.HasValue) {var n=due.Value.AddDays(days);while(n<=Now)n=n.AddDays(days);t.dueAt=Format(n);}
    if(rem.HasValue) {var n=rem.Value.AddDays(days);while(n<=Now)n=n.AddDays(days);t.reminderAt=Format(n);}
    if(!string.IsNullOrEmpty(t.plannedFor)){var n=DateTime.ParseExact(t.plannedFor,"yyyy-MM-dd",CultureInfo.InvariantCulture).AddDays(days);while(n.Date<=Now.Date)n=n.AddDays(days);var oldPlan=Parse(t.plannedFor);var oldEnd=Parse(t.plannedUntil);if(oldPlan.HasValue&&oldEnd.HasValue)t.plannedUntil=oldEnd.Value.AddDays((n.Date-oldPlan.Value.Date).TotalDays).ToString("yyyy-MM-dd");t.plannedFor=n.ToString("yyyy-MM-dd");}
    t.status="待办";t.notifiedAt=null;t.lastReminderScheduledAt=null;t.completedAt=null;
   } else {t.status="已完成";t.completedAt=Stamp;}
   t.updatedAt=Stamp;
  }
  public static string Format(DateTime d){return d.ToString("yyyy-MM-ddTHH:mm:ss",CultureInfo.InvariantCulture)+"+08:00";}
  public static bool NeedsReminder(Todo t){return Active(t)&&(Parse(t.snoozedUntil).HasValue||(Parse(t.reminderAt).HasValue&&(t.reminderEvery>0||string.IsNullOrEmpty(t.notifiedAt))));}
  public static int ReminderMinutes(Todo t){return checked(t.reminderEvery*(t.reminderUnit=="周"?10080:t.reminderUnit=="天"?1440:t.reminderUnit=="小时"?60:1));}
  public static void ReminderSent(Todo t){
   var scheduled=NextReminder(t);t.lastReminderScheduledAt=scheduled.HasValue?Format(scheduled.Value):null;t.notifiedAt=Stamp;t.snoozedUntil=null;
   if(t.reminderEvery>0){var anchor=Parse(t.reminderAt);if(anchor.HasValue&&anchor.Value<=Now){int minutes=ReminderMinutes(t);double steps=Math.Max(1,Math.Floor((Now-anchor.Value).TotalMinutes/minutes)+1);t.reminderAt=Format(anchor.Value.AddMinutes(steps*minutes));}}
  }
 }
 public partial class Companion : Application {
  Window pet,board; StackPanel taskList,nav;TextBlock heading,summary,footer,badge;
  TextBox search; Forms.NotifyIcon tray;DispatcherTimer timer;string filter="今天",categoryFilter="全部";StackPanel categories;
  bool exiting=false;int ticks=0;bool rendering=false;List<Todo> tasks=new List<Todo>();
  static Brush Ink=B("#252D3A"),Muted=B("#6D7A8D"),Blue=B("#9683B8"),Paper=B("#FAFBFD");
  static Brush B(string x){return (Brush)new BrushConverter().ConvertFromString(x);}
  static TextBlock Text(string s,double size,Brush color){return new TextBlock{Text=s,FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=size,Foreground=color,TextWrapping=TextWrapping.Wrap};}
  static Border Box(UIElement child,Brush fill,int radius){return new Border{Child=child,Background=fill,CornerRadius=new CornerRadius(radius)};}
  static Button Btn(string s,Action click,bool primary=false) {
   var b=new Button{Content=s,FontFamily=new FontFamily("Microsoft YaHei UI"),FocusVisualStyle=null,MinHeight=32,Padding=new Thickness(12,6,12,6),Margin=new Thickness(0,0,8,0),Background=primary?Blue:Brushes.White,Foreground=primary?Brushes.White:Ink,BorderBrush=B("#DDE6E7"),BorderThickness=new Thickness(primary?0:1),Cursor=Cursors.Hand,VerticalAlignment=VerticalAlignment.Top,FontSize=13};
   var border=new FrameworkElementFactory(typeof(Border));border.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
   foreach(var prop in new[]{Border.BackgroundProperty,Border.BorderBrushProperty,Border.BorderThicknessProperty})border.SetBinding(prop,new Binding(prop.Name){RelativeSource=RelativeSource.TemplatedParent});
   var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetBinding(ContentPresenter.ContentProperty,new Binding("Content"){RelativeSource=RelativeSource.TemplatedParent});content.SetBinding(FrameworkElement.MarginProperty,new Binding("Padding"){RelativeSource=RelativeSource.TemplatedParent});content.SetBinding(FrameworkElement.HorizontalAlignmentProperty,new Binding("HorizontalContentAlignment"){RelativeSource=RelativeSource.TemplatedParent});content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);border.AppendChild(content);b.Template=new ControlTemplate(typeof(Button)){VisualTree=border};b.IsKeyboardFocusedChanged+=(o,e)=>b.BorderBrush=b.IsKeyboardFocused?Blue:B("#DDE6E7");b.MouseEnter+=(o,e)=>b.Opacity=0.8;b.MouseLeave+=(o,e)=>b.Opacity=1;b.Click+=(o,e)=>click();return b;
  }
  public Companion(){InstallDesignSystem();ShutdownMode=ShutdownMode.OnExplicitShutdown;DispatcherUnhandledException+=(s,e)=>{e.Handled=true;Error(e.Exception);};}
  protected override void OnStartup(StartupEventArgs e) {
   base.OnStartup(e);
   BuildPet();BuildBoard();BuildTray();Refresh();
   StartFeatureTimers();
   timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};timer.Tick+=(s,a)=>Tick();timer.Start();
   if(Features.Prefs().petVisible)pet.Show();if(e.Args.Contains("--preview-reminders"))TestReminders();if(!e.Args.Contains("--quiet"))OpenBoard();
  }
  void Error(Exception ex){if(board==null){MessageBox.Show(ex.Message,"有绪");return;}StackPanel p;var w=SmallDialog("未能完成",460,260,out p);var message=Text(ex.Message,14,B("#A65C46"));message.Margin=new Thickness(0,8,0,22);p.Children.Add(message);var done=Btn("知道了",()=>w.Close(),true);done.HorizontalAlignment=HorizontalAlignment.Right;done.IsDefault=true;p.Children.Add(done);PresentDialog(w);}
  BitmapImage Mascot(){string p=Path.Combine(Store.Root,"assets","mascot.png");if(!File.Exists(p))return null;var b=new BitmapImage();b.BeginInit();b.UriSource=new Uri(p);b.CacheOption=BitmapCacheOption.OnLoad;b.EndInit();b.Freeze();return b;}
  void BuildPet(){
   pet=new Window{Title="有绪 · 任务精灵",Width=130,Height=157,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,Topmost=true,ShowInTaskbar=false};
   var work=SystemParameters.WorkArea;pet.Left=work.Right-160;pet.Top=work.Bottom-195;
   string pos=Path.Combine(Store.Root,"data","position.txt");if(File.Exists(pos)){double x,y;var a=File.ReadAllText(pos).Split(',');if(a.Length==2&&double.TryParse(a[0],NumberStyles.Float,CultureInfo.InvariantCulture,out x)&&double.TryParse(a[1],NumberStyles.Float,CultureInfo.InvariantCulture,out y)){pet.Left=Math.Max(work.Left,Math.Min(x,work.Right-130));pet.Top=Math.Max(work.Top,Math.Min(y,work.Bottom-157));}}
   var sp=new StackPanel{Cursor=Cursors.Hand};badge=Text("点我打开任务",11,Ink);badge.TextAlignment=TextAlignment.Center;badge.Margin=new Thickness(7,5,7,5);sp.Children.Add(Box(badge,Brushes.White,13));
   var img=Mascot();if(img!=null){petImage=new Image{Source=img,Width=126,Height=120,Stretch=Stretch.Uniform,RenderTransformOrigin=new Point(.5,.65)};sp.Children.Add(petImage);SetupPetMotion();}else{var t=Text("☁",86,Blue);t.TextAlignment=TextAlignment.Center;sp.Children.Add(t);}
   pet.Content=sp;pet.ToolTip="有绪任务精灵\n单击打开任务 · 拖动移动 · 右键菜单";
   Point down=new Point();bool dragged=false;
   sp.MouseLeftButtonDown+=(s,e)=>{down=e.GetPosition(pet);dragged=false;};
   sp.MouseMove+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed&&!dragged&&(e.GetPosition(pet)-down).Length>5){dragged=true;try{pet.DragMove();SavePosition();}catch{}}};
   sp.MouseLeftButtonUp+=(s,e)=>{if(!dragged){PetReact();OpenBoard();}};
   sp.MouseEnter+=(s,e)=>PetReact();
   var menu=new ContextMenu();var quick=new MenuItem{Header="快速记录"};quick.Click+=(s,e)=>QuickAdd();menu.Items.Add(quick);var open=new MenuItem{Header="打开任务面板"};open.Click+=(s,e)=>OpenBoard();menu.Items.Add(open);
   var top=new MenuItem{Header="小精灵置顶",IsCheckable=true,IsChecked=Features.Prefs().petTopmost};pet.Topmost=top.IsChecked;top.Click+=(s,e)=>{pet.Topmost=top.IsChecked;Features.UpdatePrefs(p=>p.petTopmost=top.IsChecked);};menu.Items.Add(top);
   var hide=new MenuItem{Header="收起到系统托盘"};hide.Click+=(s,e)=>{pet.Hide();Features.UpdatePrefs(p=>p.petVisible=false);};menu.Items.Add(hide);
   var quit=new MenuItem{Header="退出有绪（停止提醒）"};quit.Click+=(s,e)=>RequestExit();menu.Items.Add(new Separator());menu.Items.Add(quit);sp.ContextMenu=menu;
  }
  void SavePosition(){try{Directory.CreateDirectory(Path.Combine(Store.Root,"data"));File.WriteAllText(Path.Combine(Store.Root,"data","position.txt"),pet.Left.ToString(CultureInfo.InvariantCulture)+","+pet.Top.ToString(CultureInfo.InvariantCulture));}catch{}}
  System.Drawing.Icon TrayBrandIcon(){var path=Path.Combine(Store.Root,"assets","youxu.ico");return File.Exists(path)?new System.Drawing.Icon(path):System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);}
  void BuildTray(){
   tray=new Forms.NotifyIcon{Icon=TrayBrandIcon(),Text="有绪任务精灵 · 正在运行",Visible=true};tray.DoubleClick+=(s,e)=>Dispatcher.Invoke(new Action(OpenBoard));
   // NotifyIcon handles foreground activation and dismissal of its own menu.
   var menu=new Forms.ContextMenuStrip{
    Renderer=new Forms.ToolStripProfessionalRenderer(new TrayMenuColors()){RoundedEdges=false},
    Font=new System.Drawing.Font("Microsoft YaHei UI",10),
    ForeColor=System.Drawing.ColorTranslator.FromHtml("#263247"),
    BackColor=System.Drawing.Color.White,
    ShowImageMargin=false,
    Padding=new Forms.Padding(5)
   };
   Action<string,Action> add=(label,action)=>{
    var item=new Forms.ToolStripMenuItem(label){Padding=new Forms.Padding(10,5,12,5)};
    item.Click+=(s,e)=>Dispatcher.BeginInvoke(action);
    menu.Items.Add(item);
   };
   add("打开任务面板",OpenBoard);
   add("快速记录",QuickAdd);
   add("显示小精灵",()=>{pet.Show();Features.UpdatePrefs(p=>p.petVisible=true);PetReact();});
   add("提醒记录",ReminderHistory);
   menu.Items.Add(new Forms.ToolStripSeparator());
   add("退出有绪",RequestExit);
   // A WPF message loop does not always dismiss a WinForms tray menu on outside input.
   var dismiss=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(25)};
   bool previousLeft=false,previousRight=false;
   menu.Opened+=(s,e)=>{
    previousLeft=TrayKeyDown(1);previousRight=TrayKeyDown(2);
    dismiss.Start();
   };
   dismiss.Tick+=(s,e)=>{
    bool left=TrayKeyDown(1),right=TrayKeyDown(2);
    bool outside=!menu.Bounds.Contains(Forms.Cursor.Position);
    if(TrayKeyDown(27)||outside&&((left&&!previousLeft)||(right&&!previousRight)))menu.Close();
    previousLeft=left;previousRight=right;
   };
   menu.Closed+=(s,e)=>dismiss.Stop();
   menu.Disposed+=(s,e)=>dismiss.Stop();
   tray.ContextMenuStrip=menu;
  }

  [System.Runtime.InteropServices.DllImport("user32.dll")]
  static extern short GetAsyncKeyState(int key);
  static bool TrayKeyDown(int key){return (GetAsyncKeyState(key)&0x8000)!=0;}

  sealed class TrayMenuColors : Forms.ProfessionalColorTable {
   static System.Drawing.Color Tint(string hex){return System.Drawing.ColorTranslator.FromHtml(hex);}
   public override System.Drawing.Color ToolStripDropDownBackground {get{return System.Drawing.Color.White;}}
   public override System.Drawing.Color MenuBorder {get{return Tint("#E4DFEC");}}
   public override System.Drawing.Color MenuItemBorder {get{return Tint("#EEE9F5");}}
   public override System.Drawing.Color MenuItemSelected {get{return Tint("#EEE9F5");}}
   public override System.Drawing.Color SeparatorDark {get{return Tint("#E4DFEC");}}
   public override System.Drawing.Color SeparatorLight {get{return System.Drawing.Color.White;}}
  }

  void BuildBoard(){BuildModernBoard();}

  void OpenBoard(){Refresh();board.Show();if(board.WindowState==WindowState.Minimized)board.WindowState=WindowState.Normal;board.Activate();}
  void Refresh(){if(rendering||board==null)return;try{var current=Store.Load();SyncReminderWindows(current);string fingerprint=Features.Json(current)+Store.Now.ToString("yyyy-MM-dd");tasks=current.tasks;UpdateFeatureControls();if(lastRendered!=fingerprint){lastRendered=fingerprint;RenderTasks();}}catch(Exception e){if(footer!=null){footer.Text="读取失败："+e.Message;footer.Visibility=Visibility.Visible;}}}
  bool Matches(Todo t){
   if(categoryFilter!="全部"&&t.category!=categoryFilter)return false;
   if(filter!="工作台"&&projectFilterValue!="全部项目"&&(string.IsNullOrWhiteSpace(t.project)?"未分组":t.project)!=projectFilterValue)return false;
   bool active=Store.Active(t);var due=Store.Parse(t.dueAt);
   if(filter=="已完成")return t.status=="已完成";
   if(filter=="已取消")return t.status=="已取消";
   if(!active)return false;
   if(filter=="今日重点")return t.focusDate==Store.Now.ToString("yyyy-MM-dd");
   if(filter=="今天")return Store.IsTodayTask(t,Store.Now);
   if(filter=="已逾期")return due.HasValue&&due.Value<Store.Now;
   if(filter=="等待中")return t.status=="等待中";
   if(filter=="个人任务")return t.category=="个人";
   if(filter=="工作任务")return t.category=="工作";
   if(filter=="今日与逾期")return due.HasValue&&due.Value.Date<=Store.Now.Date;
   if(filter=="未来七天")return Store.IsUpcomingTask(t,Store.Now);
   return true;
  }
  void RenderTasks(){RenderPlanWorkspace();}
  UIElement Card(Todo t){return TaskCard(t);}

  void Change(Action<TaskData> action){try{Store.Edit(action);Refresh();PetReact();}catch(Exception e){Error(e);}}
  static TextBox Field(Panel p,string label,string value,int height=42,string placeholder=""){
   if(label.Length>0){var l=Text(label,12,Muted);l.Margin=new Thickness(0,12,0,7);p.Children.Add(l);}
   var grid=new Grid();var f=new TextBox{Text=value??"",Height=height,FontSize=14,FontFamily=new FontFamily("Microsoft YaHei UI"),Foreground=Ink,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(12,8,12,8),VerticalContentAlignment=VerticalAlignment.Center,TextWrapping=height>55?TextWrapping.Wrap:TextWrapping.NoWrap,AcceptsReturn=height>55};grid.Children.Add(f);
   if(placeholder.Length>0){var hint=Text(placeholder,13,B("#9AA9AE"));hint.Margin=new Thickness(14,0,10,0);hint.VerticalAlignment=VerticalAlignment.Center;hint.IsHitTestVisible=false;grid.Children.Add(hint);Action sync=()=>hint.Visibility=f.Text.Length==0?Visibility.Visible:Visibility.Collapsed;f.TextChanged+=(s,e)=>sync();sync();}
   var wrap=new Border{Child=grid,Background=B("#F6F7F9"),CornerRadius=new CornerRadius(9),BorderBrush=B("#E1E9E7"),BorderThickness=new Thickness(1)};f.GotKeyboardFocus+=(s,e)=>{wrap.BorderBrush=Blue;wrap.Background=Brushes.White;};f.LostKeyboardFocus+=(s,e)=>{wrap.BorderBrush=B("#E1E9E7");wrap.Background=B("#F6F7F9");};p.Children.Add(wrap);return f;
  }
  class Segments {public string Value;public StackPanel View;public Action Changed;public Action<string> Select;}
  static Segments Segment(Panel parent,string label,string value,string[] options,double width=0){
   if(label.Length>0){var l=Text(label,12,Muted);l.Margin=new Thickness(0,12,0,8);parent.Children.Add(l);}
   var result=new Segments{Value=value,View=new StackPanel{Orientation=Orientation.Horizontal}};var buttons=new Dictionary<string,Button>();
   result.Select=selected=>{result.Value=selected;foreach(var pair in buttons){bool active=pair.Key==selected;pair.Value.Background=active?Brushes.White:Brushes.Transparent;pair.Value.Foreground=active?(label=="优先级"?PriorityInk(pair.Key):B("#735B91")):B("#847C90");pair.Value.BorderBrush=active?B("#DED5E9"):Brushes.Transparent;pair.Value.BorderThickness=new Thickness(active?1:0);pair.Value.FontWeight=active?FontWeights.SemiBold:FontWeights.Normal;}if(result.Changed!=null)result.Changed();};
   foreach(string option in options){string key=option;var button=Btn(key,()=>result.Select(key));button.Padding=new Thickness(12,0,12,0);button.Height=32;button.MinHeight=32;button.FontSize=12;button.Margin=new Thickness(1);if(width>0)button.Width=width;buttons.Add(key,button);result.View.Children.Add(button);}parent.Children.Add(new Border{Child=result.View,Background=B("#F4F1F8"),CornerRadius=new CornerRadius(9),Padding=new Thickness(3),HorizontalAlignment=HorizontalAlignment.Left});result.Select(value);return result;
  }

  static StackPanel FormCard(Panel parent){var p=new StackPanel{Margin=new Thickness(20,6,20,18)};parent.Children.Add(new Border{Child=p,Background=Brushes.White,CornerRadius=new CornerRadius(14),BorderBrush=B("#E4EBE8"),BorderThickness=new Thickness(1),Margin=new Thickness(0,0,0,14)});return p;}
  class DateEntry {
   public DatePicker Date;public ComboBox Time;
   public string ReadDate(){if(!Date.SelectedDate.HasValue){if(!string.IsNullOrWhiteSpace(Date.Text))throw new Exception("请从日历选择有效日期。");return null;}return Date.SelectedDate.Value.ToString("yyyy-MM-dd");}
   public string Read(){if(!Date.SelectedDate.HasValue){if(!string.IsNullOrWhiteSpace(Date.Text))throw new Exception("请从日历选择有效日期。");return null;}DateTime clock;if(!DateTime.TryParseExact(Time.Text.Trim(),"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out clock))throw new Exception("时间请使用 09:00 这样的格式。");return Store.Format(Date.SelectedDate.Value.Date.Add(clock.TimeOfDay));}
  }
  static DateEntry DateField(Panel parent,string label,string value){
   var caption=Text(label,12,Muted);caption.Margin=new Thickness(0,12,0,8);parent.Children.Add(caption);var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(115)});parent.Children.Add(row);
   var parsed=Store.Parse(value);var date=new DatePicker{SelectedDate=parsed.HasValue?(DateTime?)parsed.Value.Date:null,SelectedDateFormat=DatePickerFormat.Short,Language=System.Windows.Markup.XmlLanguage.GetLanguage("zh-CN"),FirstDayOfWeek=DayOfWeek.Monday,Height=38,FontSize=14,Padding=new Thickness(7,3,7,3),BorderThickness=new Thickness(0),Background=B("#F6F7F9"),ToolTip="选择日期"};
   date.Loaded+=(s,e)=>{date.ApplyTemplate();var button=date.Template.FindName("PART_Button",date) as Button;if(button!=null){button.Template=Btn("日历",()=>{}).Template;button.Content="日历";button.Width=44;button.Height=28;button.Padding=new Thickness(3);button.BorderThickness=new Thickness(0);button.Background=Brushes.Transparent;button.Foreground=Blue;button.FontSize=11;}var textbox=date.Template.FindName("PART_TextBox",date) as TextBox;if(textbox!=null){textbox.BorderThickness=new Thickness(0);textbox.Background=Brushes.Transparent;textbox.Padding=new Thickness(4);}};
   var dateBorder=Box(date,B("#F6F7F9"),8);dateBorder.Margin=new Thickness(0,0,10,0);row.Children.Add(dateBorder);
   var times=Enumerable.Range(0,48).Select(i=>TimeSpan.FromMinutes(i*30).ToString(@"hh\:mm")).ToArray();var time=new ComboBox{ItemsSource=times,IsEditable=true,Text=parsed.HasValue?parsed.Value.ToString("HH:mm"):"09:00",Height=38,FontSize=14,Padding=new Thickness(7,5,7,5),Background=Brushes.White,BorderBrush=B("#DFE8E4"),ToolTip="选择或输入时间（北京时间）"};StyleTime(time);Grid.SetColumn(time,1);row.Children.Add(time);
   bool timeEdited=parsed.HasValue,automatic=false;time.PreviewTextInput+=(s,e)=>timeEdited=true;time.SelectionChanged+=(s,e)=>{if(!automatic&&(time.IsDropDownOpen||time.IsKeyboardFocusWithin))timeEdited=true;};date.SelectedDateChanged+=(s,e)=>{if(automatic||timeEdited||!date.SelectedDate.HasValue)return;automatic=true;try{if(date.SelectedDate.Value.Date==Store.Now.Date){var next=Store.SuggestedReminderTime(Store.Now);date.SelectedDate=next.Date;time.Text=next.ToString("HH:mm");}else time.Text="09:00";}finally{automatic=false;}};
   var shortcuts=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,7,0,0)};parent.Children.Add(shortcuts);
   foreach(string key in new[]{"今天","明天","三天后","下周一","清除"}){string choice=key;var b=Btn(choice,()=>{if(choice=="清除"){date.SelectedDate=null;date.Text="";return;}int days=choice=="今天"?0:choice=="明天"?1:choice=="三天后"?3:((int)DayOfWeek.Monday-(int)Store.Now.DayOfWeek+7)%7;if(choice=="下周一"&&days==0)days=7;date.SelectedDate=Store.Now.Date.AddDays(days);});b.FontSize=11;b.Padding=new Thickness(9,5,9,5);b.BorderThickness=new Thickness(0);b.Background=Brushes.Transparent;b.Foreground=Blue;shortcuts.Children.Add(b);}return new DateEntry{Date=date,Time=time};
  }
  static void LegacyStyleTime(ComboBox time){
   time.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ComboBox}'>
    <Grid><Border Background='#F5F8F7' BorderBrush='#E1E9E7' BorderThickness='1' CornerRadius='8'/>
     <TextBox x:Name='PART_EditableTextBox' Margin='10,4,32,4' VerticalContentAlignment='Center' Background='Transparent' BorderThickness='0' Foreground='#243440' FontSize='14'/>
     <ToggleButton Width='29' HorizontalAlignment='Right' Focusable='False' IsChecked='{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}'>
      <ToggleButton.Template><ControlTemplate TargetType='{x:Type ToggleButton}'><Border Background='Transparent'><TextBlock Text='⌄' Foreground='#70808C' FontSize='16' HorizontalAlignment='Center' VerticalAlignment='Center'/></Border></ControlTemplate></ToggleButton.Template>
     </ToggleButton>
     <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
      <Border Background='White' BorderBrush='#DCE7E3' BorderThickness='1' CornerRadius='9' Padding='4' MinWidth='105' Margin='0,4,0,0'><ScrollViewer MaxHeight='220' CanContentScroll='True'><ItemsPresenter/></ScrollViewer></Border>
     </Popup>
    </Grid></ControlTemplate>");
   var itemStyle=new Style(typeof(ComboBoxItem));itemStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(10,6,10,6)));itemStyle.Setters.Add(new Setter(Control.ForegroundProperty,Ink));var selected=new Trigger{Property=ComboBoxItem.IsHighlightedProperty,Value=true};selected.Setters.Add(new Setter(Control.BackgroundProperty,B("#EEF3FE")));itemStyle.Triggers.Add(selected);time.ItemContainerStyle=itemStyle;
  }
  Window SmallDialog(string title,double width,double height,out StackPanel body){
   var w=new Window{Title=title,Width=width,Height=Math.Min(height,SystemParameters.WorkArea.Height-50),WindowStartupLocation=Program.PreviewMode?WindowStartupLocation.CenterScreen:WindowStartupLocation.CenterOwner,Owner=Program.PreviewMode?null:board,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,FontFamily=new FontFamily("Microsoft YaHei UI")};
   var outer=new Border{Background=Paper,CornerRadius=new CornerRadius(12),BorderBrush=B("#DEE4EF"),BorderThickness=new Thickness(1),Margin=new Thickness(10),Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=16,ShadowDepth=2,Opacity=0.14}};w.Content=outer;var root=new DockPanel{Margin=new Thickness(24)};outer.Child=root;
   var header=new DockPanel{Margin=new Thickness(0,0,0,14)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);var close=Btn("×",()=>w.Close());close.Width=32;close.Height=32;close.Padding=new Thickness(0);close.FontSize=21;close.Margin=new Thickness(0);close.BorderThickness=new Thickness(0);close.Background=Brushes.Transparent;close.IsCancel=true;DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);var h=Text(title,22,Ink);h.FontWeight=FontWeights.SemiBold;header.Children.Add(h);header.MouseLeftButtonDown+=(s,e)=>{if(e.OriginalSource is TextBlock)try{w.DragMove();}catch{}};
   var sc=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto};body=new StackPanel{Margin=new Thickness(0,0,6,0)};sc.Content=body;root.Children.Add(sc);return w;
  }
  void QuickAdd(){
   if(activeEditor!=null){activeEditor.Activate();return;}
   StackPanel p;var w=SmallDialog("快速记录",480,410,out p);var title=Field(p,"","",48,"记一件事…");var cat=Segment(p,"",categoryFilter=="工作"?"工作":"个人",new[]{"个人","工作"},95);cat.View.Margin=new Thickness(0,14,0,4);var quickPriority=Segment(p,"优先级","中",new[]{"高","中","低"},85);quickPriority.View.Margin=new Thickness(0,0,0,18);var error=Text("",11,B("#B35A44"));p.Children.Add(error);
   DraftGuard guard=null;var save=Btn("保存",()=>{if(string.IsNullOrWhiteSpace(title.Text)){error.Text="请填写任务名称。";return;}try{Store.Edit(d=>d.tasks.Add(new Todo{id=Guid.NewGuid().ToString("N"),title=title.Text.Trim(),category=cat.Value,status="待办",priority=quickPriority.Value,repeat="不重复",createdAt=Store.Stamp,updatedAt=Store.Stamp}));guard.Commit();PrepareNewTaskVisibility(cat.Value);Refresh();w.Close();}catch(Exception e){error.Text=e.Message;}},true);save.IsDefault=true;save.HorizontalAlignment=HorizontalAlignment.Right;p.Children.Add(save);
   guard=ProtectDraft(w,"quick",()=>new Dictionary<string,string>{{"title",title.Text},{"category",cat.Value},{"priority",quickPriority.Value}},data=>{title.Text=DraftValue(data,"title");cat.Select(DraftValue(data,"category","个人"));quickPriority.Select(DraftValue(data,"priority","中"));},()=>save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));w.Loaded+=(s,e)=>title.Focus();PresentDialog(w);
  }
  const string StartupKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
  void Settings(){
   StackPanel p;var w=SmallDialog("设置",570,740,out p);var general=FormCard(p);var title=Text("启动",16,Ink);title.Margin=new Thickness(0,12,0,14);general.Children.Add(title);
   string command="\""+Path.Combine(Store.Root,"TaskSprite.exe")+"\" --quiet";string configured=null,startupReadError=null;if(!Program.PreviewMode)try{using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(StartupKey)){if(key!=null)configured=Convert.ToString(key.GetValue("XiaoXingTaskSprite"));}}catch(System.Security.SecurityException){startupReadError="无法读取开机启动设置。";}catch(UnauthorizedAccessException){startupReadError="无法读取开机启动设置。";}
   var startup=new CheckBox{Content="开机启动",IsChecked=configured==command,IsEnabled=!Program.PreviewMode&&startupReadError==null,FontSize=14,Foreground=Ink,Margin=new Thickness(0,0,0,12)};general.Children.Add(startup);var error=Text(startupReadError??"",11,B("#B35A44"));
   bool changing=false;startup.Click+=(s,e)=>{if(changing)return;try{using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(StartupKey)){if(startup.IsChecked==true)key.SetValue("XiaoXingTaskSprite",command);else if(Convert.ToString(key.GetValue("XiaoXingTaskSprite"))==command)key.DeleteValue("XiaoXingTaskSprite",false);}error.Text="";}catch(Exception ex){changing=true;startup.IsChecked=!startup.IsChecked;changing=false;error.Text=ex.Message;}};
   general.Children.Add(Text("关闭面板后继续提醒；退出有绪后停止。",12,Muted));general.Children.Add(error);
   AddReminderSettings(p);
   var backups=FormCard(p);var bh=Text("备份",16,Ink);bh.Margin=new Thickness(0,12,0,10);backups.Children.Add(bh);backups.Children.Add(Text("每天自动保存一份，历史备份保留在本机。",12,Muted));
   var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,16,0,8)};backups.Children.Add(row);
   row.Children.Add(Btn("导出",()=>{var dlg=new Microsoft.Win32.SaveFileDialog{Filter="有绪备份 (*.json)|*.json",FileName="有绪任务-"+Store.Now.ToString("yyyyMMdd-HHmm")+".json"};if(dlg.ShowDialog(w)==true)try{var current=Store.Load();File.WriteAllText(dlg.FileName,new JavaScriptSerializer().Serialize(current),new UTF8Encoding(false));}catch(Exception ex){Error(ex);}}));
   row.Children.Add(Btn("导入",()=>{var dlg=new Microsoft.Win32.OpenFileDialog{Filter="有绪备份 (*.json)|*.json"};if(dlg.ShowDialog(w)==true)try{var incoming=Store.Decode(File.ReadAllText(dlg.FileName,Encoding.UTF8));if(MessageBox.Show(w,"合并 "+incoming.tasks.Count+" 项任务？\n同一任务保留更新时间较新的版本，不移除现有任务。","导入备份",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)return;Directory.CreateDirectory(Path.Combine(Store.Root,"data","backups"));File.Copy(Store.DataPath,Path.Combine(Store.Root,"data","backups","before-import-"+Store.Now.ToString("yyyyMMdd-HHmmssfff")+".json"));Store.Import(incoming);Refresh();}catch(Exception ex){Error(ex);}}));
   row.Children.Add(Btn("查看备份",()=>System.Diagnostics.Process.Start("explorer.exe",Path.Combine(Store.Root,"data","backups"))));
   backups.Children.Add(Btn("按日期恢复",RestoreBackups));
   if(!string.IsNullOrEmpty(Store.BackupWarning)){var warning=Text("自动备份失败："+Store.BackupWarning,11,B("#B35A44"));warning.Margin=new Thickness(0,8,0,0);backups.Children.Add(warning);}
   var data=FormCard(p);var dh=Text("任务数据",16,Ink);dh.Margin=new Thickness(0,12,0,10);data.Children.Add(dh);data.Children.Add(Btn("打开数据目录",()=>System.Diagnostics.Process.Start("explorer.exe",Path.Combine(Store.Root,"data"))));PresentDialog(w);
  }
  static ComboBox Choice(Panel p,string label,string value,string[] options){var l=Text(label,12,Muted);l.Margin=new Thickness(0,12,0,5);p.Children.Add(l);var c=new ComboBox{IsEditable=true,IsReadOnly=true,ItemsSource=options,SelectedItem=value,Height=34,Padding=new Thickness(8,4,8,4)};if(c.SelectedItem==null)c.SelectedIndex=0;StyleTime(c);p.Children.Add(c);return c;}
  static string ReadTime(string input){if(string.IsNullOrWhiteSpace(input))return null;DateTime d;if(!DateTime.TryParseExact(input.Trim(),new[]{"yyyy-MM-dd HH:mm","yyyy-MM-dd"},CultureInfo.InvariantCulture,DateTimeStyles.None,out d))throw new Exception("日期格式请用 2026-10-25 15:00（北京时间）。");return Store.Format(d);}
  static string DisplayTime(string value){var d=Store.Parse(value);return d.HasValue?d.Value.ToString("yyyy-MM-dd HH:mm"):"";}
  void EditTask(Todo original){
   if(activeEditor!=null){activeEditor.Activate();return;}
   var w=new Window{Title=original==null?"新建任务":"编辑任务",Width=Math.Min(650,SystemParameters.WorkArea.Width-40),Height=Math.Min(645,SystemParameters.WorkArea.Height-40),Owner=Program.PreviewMode?null:board,WindowStartupLocation=Program.PreviewMode?WindowStartupLocation.CenterScreen:WindowStartupLocation.CenterOwner,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=13};
   var shell=new Border{CornerRadius=new CornerRadius(12),Background=Brushes.White,BorderBrush=B("#DCE7E3"),BorderThickness=new Thickness(1),Margin=new Thickness(10),Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=18,ShadowDepth=3,Opacity=0.16}};w.Content=shell;
   var root=new DockPanel();shell.Child=root;
   var header=new DockPanel{Margin=new Thickness(26,23,19,19),LastChildFill=true};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
   var close=Btn("×",()=>w.Close());close.FontSize=23;close.Width=36;close.Height=36;close.Padding=new Thickness(0);close.BorderThickness=new Thickness(0);close.Background=Brushes.Transparent;close.ToolTip="关闭";DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
   
   var headingPanel=new StackPanel{Margin=new Thickness(0,10,0,0)};var title=Text(original==null?"新建任务":"编辑任务",24,Ink);title.FontWeight=FontWeights.SemiBold;headingPanel.Children.Add(title);header.Children.Add(headingPanel);header.MouseLeftButtonDown+=(s,e)=>{if(e.OriginalSource is TextBlock||e.OriginalSource is Image)try{w.DragMove();}catch{}};
   var bottom=new StackPanel{Margin=new Thickness(26,0,26,22)};DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);var error=Text("",12,B("#B34E40"));error.Margin=new Thickness(0,0,0,8);bottom.Children.Add(error);
   var bar=new DockPanel();bottom.Children.Add(bar);var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(buttons,Dock.Right);bar.Children.Add(buttons);
   var sc=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(25,0,17,10)};var p=new StackPanel{Margin=new Thickness(0,0,8,0)};sc.Content=p;root.Children.Add(sc);
   var basics=FormCard(p);var name=Field(basics,"任务名称 *",original==null?"":original.title,48,"想完成什么事情？");name.MaxLength=300;name.FontSize=17;
   var columns=new Grid{Margin=new Thickness(0,5,0,0)};columns.ColumnDefinitions.Add(new ColumnDefinition());columns.ColumnDefinitions.Add(new ColumnDefinition());basics.Children.Add(columns);var left=new StackPanel();var right=new StackPanel{Margin=new Thickness(12,0,0,0)};Grid.SetColumn(right,1);columns.Children.Add(left);columns.Children.Add(right);
   var cat=Segment(left,"分类",original==null?categoryFilter=="工作"?"工作":"个人":original.category,new[]{"个人","工作"},87);
   var pri=Segment(right,"优先级",original==null?"中":original.priority,new[]{"低","中","高"},60);
   var subtaskCard=FormCard(p);var subtaskHeading=Text("子任务（选填）",14,Ink);subtaskHeading.FontWeight=FontWeights.SemiBold;subtaskHeading.Margin=new Thickness(0,10,0,12);subtaskCard.Children.Add(subtaskHeading);var stepsInput=new SubtaskEditor(original==null?null:original.steps);subtaskCard.Children.Add(stepsInput.View);
   var reminders=FormCard(p);var reminderTitle=Text("提醒我",16,Ink);reminderTitle.FontWeight=FontWeights.SemiBold;reminderTitle.Margin=new Thickness(0,11,0,12);reminders.Children.Add(reminderTitle);
   var reminderMode=Segment(reminders,"",original==null||string.IsNullOrEmpty(original.reminderAt)?"不提醒":original.reminderEvery>0?"重复提醒":"仅一次",new[]{"不提醒","仅一次","重复提醒"},130);
   var reminderFields=new StackPanel();reminders.Children.Add(reminderFields);
   var rem=DateField(reminderFields,"首次 / 下次提醒 · 北京时间",original==null?null:original.reminderAt);
   var intervalPanel=new StackPanel{Margin=new Thickness(0,13,0,0)};reminderFields.Children.Add(intervalPanel);var intervalLabel=Text("重复间隔",12,Muted);intervalLabel.Margin=new Thickness(0,0,0,8);intervalPanel.Children.Add(intervalLabel);
   var intervalRow=new StackPanel{Orientation=Orientation.Horizontal};intervalPanel.Children.Add(intervalRow);var everyLabel=Text("每隔",13,Muted);everyLabel.VerticalAlignment=VerticalAlignment.Center;everyLabel.Margin=new Thickness(0,0,10,0);intervalRow.Children.Add(everyLabel);
   var numberPanel=new StackPanel{Width=65,Margin=new Thickness(0,0,10,0)};intervalRow.Children.Add(numberPanel);var interval=Field(numberPanel,"",original!=null&&original.reminderEvery>0?original.reminderEvery.ToString():"3",38);interval.TextAlignment=TextAlignment.Center;interval.ToolTip="1 到 3650 的整数";
   var unit=Segment(intervalRow,"",original==null||original.reminderEvery==0?"天":original.reminderUnit,new[]{"分钟","小时","天","周"},65);
   var intervalHelp=Text("",11,Blue);intervalHelp.Margin=new Thickness(0,11,0,0);intervalPanel.Children.Add(intervalHelp);
   Action syncInterval=()=>intervalHelp.Text="每隔 "+interval.Text+" "+unit.Value+"提醒一次，直到任务完成或取消。";interval.TextChanged+=(s,e)=>syncInterval();unit.Changed=syncInterval;syncInterval();
   var noReminder=Text("",12,Muted);reminders.Children.Add(noReminder);
   bool advancedExpanded=false;Action resizeForm=()=>{double desired=advancedExpanded?810:reminderMode.Value=="不提醒"?645:reminderMode.Value=="仅一次"?710:795;w.Height=Math.Min(desired,SystemParameters.WorkArea.Height-40);if(w.IsVisible)w.Top=Math.Max(SystemParameters.WorkArea.Top+20,Math.Min(board.Top+(board.ActualHeight-w.Height)/2,SystemParameters.WorkArea.Bottom-w.Height-20));};
   Action modeChanged=()=>{reminderFields.Visibility=reminderMode.Value=="不提醒"?Visibility.Collapsed:Visibility.Visible;intervalPanel.Visibility=reminderMode.Value=="重复提醒"?Visibility.Visible:Visibility.Collapsed;noReminder.Visibility=reminderMode.Value=="不提醒"?Visibility.Visible:Visibility.Collapsed;resizeForm();};reminderMode.Changed=modeChanged;modeChanged();
   var advancedBody=new StackPanel{Margin=new Thickness(16,0,16,16)};var advanced=new Expander{Header="更多设置",Content=advancedBody,FontSize=13,Foreground=Muted,Padding=new Thickness(0,10,0,10),IsExpanded=original!=null&&(!string.IsNullOrWhiteSpace(original.notes)||!string.IsNullOrWhiteSpace(original.nextAction)||!string.IsNullOrWhiteSpace(original.dueAt)||original.status!="待办"||original.repeat!="不重复"||!string.IsNullOrEmpty(original.startDate))};p.Children.Add(Box(advanced,Brushes.White,12));
   advancedExpanded=advanced.IsExpanded;resizeForm();advanced.Expanded+=(s,e)=>{advancedExpanded=true;resizeForm();};advanced.Collapsed+=(s,e)=>{advancedExpanded=false;resizeForm();};
   var due=DateField(basics,"截止日期（选填）",original==null?null:original.dueAt);
   var exactDue=new CheckBox{Content="指定具体时刻",IsChecked=original!=null&&!original.dueDateOnly&&Store.Parse(original.dueAt).HasValue,Margin=new Thickness(0,6,0,10)};basics.Children.Add(exactDue);Action syncDue=()=>{bool exact=exactDue.IsChecked==true;((Grid)((Border)due.Date.Parent).Parent).ColumnDefinitions[1].Width=new GridLength(exact?105:0);due.Time.Visibility=exact?Visibility.Visible:Visibility.Collapsed;};exactDue.Click+=(s,e)=>syncDue();syncDue();
   var plan=DateField(basics,"计划日期（选填）· 准备哪天做",original==null?null:original.plannedFor);((Grid)((Border)plan.Date.Parent).Parent).ColumnDefinitions[1].Width=new GridLength(0);plan.Time.Visibility=Visibility.Collapsed;
   var rangePlan=new CheckBox{Content="连续安排多天",IsChecked=original!=null&&!string.IsNullOrEmpty(original.plannedUntil),Margin=new Thickness(0,7,0,6)};basics.Children.Add(rangePlan);var planEndHost=new StackPanel{Visibility=rangePlan.IsChecked==true?Visibility.Visible:Visibility.Collapsed};basics.Children.Add(planEndHost);var planEnd=DateField(planEndHost,"计划结束日期",original==null?null:original.plannedUntil);((Grid)((Border)planEnd.Date.Parent).Parent).ColumnDefinitions[1].Width=new GridLength(0);planEnd.Time.Visibility=Visibility.Collapsed;rangePlan.Click+=(o,e)=>planEndHost.Visibility=rangePlan.IsChecked==true?Visibility.Visible:Visibility.Collapsed;

   




   
   var notes=Field(advancedBody,"备注 / 链接",original==null?"":CleanNotes(original),84,"补充信息，可留空");
   var status=Segment(advancedBody,"当前状态",original==null?"待办":original.status,new[]{"待办","进行中","等待中","已完成","已取消"},88);
   var repeat=Segment(advancedBody,"任务完成后",original==null?"不重复":original.repeat,new[]{"不重复","每天","每周"},110);
   var repeatHelp=Text("选择每天 / 每周，完成后自动顺延任务日期。",11,Muted);repeatHelp.Margin=new Thickness(0,8,0,0);advancedBody.Children.Add(repeatHelp);
   var preview=Btn("预览提醒",()=>{try{int n=0;if(reminderMode.Value=="重复提醒"&&(!int.TryParse(interval.Text,out n)||n<1||n>3650))throw new Exception("请填写有效的提醒间隔。");string when=rem.Read();if(when==null)throw new Exception("请选择提醒时间。");ShowReminder(new List<Todo>{new Todo{title=string.IsNullOrWhiteSpace(name.Text)?"新任务":name.Text.Trim(),category=cat.Value,dueAt=due.Read(),reminderAt=when,reminderEvery=n,reminderUnit=unit.Value}},true);}catch(Exception ex){error.Text=ex.Message;}});preview.Margin=new Thickness(0,12,0,0);reminderFields.Children.Add(preview);
   DraftGuard guard=null;var cancel=Btn("取消",()=>w.Close());cancel.IsCancel=true;cancel.Height=36;cancel.Padding=new Thickness(20,0,20,0);buttons.Children.Add(cancel);var save=Btn(original==null?"创建任务":"保存修改",()=>{
    try{
     if(string.IsNullOrWhiteSpace(name.Text))throw new Exception("请填写任务名称。");string planned=plan.ReadDate();string plannedEnd=rangePlan.IsChecked==true?planEnd.ReadDate():null;if(rangePlan.IsChecked==true&&(planned==null||plannedEnd==null||String.CompareOrdinal(plannedEnd,planned)<0))throw new Exception("请选择有效的计划日期范围。");string dt=exactDue.IsChecked==true?due.Read():due.Date.SelectedDate.HasValue?Store.Format(due.Date.SelectedDate.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59)):null,rt=reminderMode.Value=="不提醒"?null:rem.Read();int every=0;
     if(reminderMode.Value!="不提醒"&&rt==null)throw new Exception("请选择首次提醒日期和时间。");
     if(reminderMode.Value=="重复提醒"){if(!int.TryParse(interval.Text.Trim(),out every)||every<1||every>3650)throw new Exception("提醒间隔请输入 1 到 3650 的整数。");}
     bool scheduleChanged=original==null||DisplayTime(original.reminderAt)!=DisplayTime(rt)||original.reminderEvery!=every||(every>0&&original.reminderUnit!=unit.Value);
     Store.ValidateNewReminder(rt,scheduleChanged,Store.Now);

     if(repeat.Value!="不重复"&&dt==null&&rt==null)throw new Exception("重复任务请至少设置截止时间或提醒时间。");
     Store.Edit(d=>{
      Todo t=original==null?new Todo():d.tasks.FirstOrDefault(x=>x.id==original.id);if(t==null)throw new Exception("这个任务已被其他操作移除，请关闭后刷新。");
      if(original==null){t.id=Guid.NewGuid().ToString("N");t.createdAt=Store.Stamp;d.tasks.Add(t);}
      if(original!=null&&Features.Json(t.steps)!=Features.Json(original.steps))throw new Exception("子任务已被其他操作更新，请关闭编辑器后重新打开。");t.dueDateOnly=exactDue.IsChecked!=true;t.steps=stepsInput.Read();
      bool wasActive=Store.Active(t);var inputs=new Dictionary<string,string>{{"title",name.Text.Trim()},{"category",cat.Value},{"priority",pri.Value},{"status",status.Value},{"repeat",repeat.Value},{"dueAt",dt},{"notes",notes.Text.Trim()},{"plannedFor",planned},{"plannedUntil",plannedEnd}};
      foreach(var entry in inputs){var prop=typeof(Todo).GetProperty(entry.Key);string old=original==null?null:Convert.ToString(prop.GetValue(original,null));bool changed=original==null||(entry.Key=="dueAt"?DisplayTime(old)!=DisplayTime(entry.Value):(old??"")!=(entry.Value??""));if(changed)prop.SetValue(t,entry.Value,null);}
      if(scheduleChanged){t.reminderEvery=every;t.reminderUnit=unit.Value;t.reminderAt=rt;t.notifiedAt=null;t.snoozedUntil=null;t.lastReminderScheduledAt=null;}
      if(!wasActive&&Store.Active(t)){t.notifiedAt=null;t.snoozedUntil=null;}t.updatedAt=Store.Stamp;
      if(t.status=="已完成"){if(string.IsNullOrEmpty(t.completedAt))t.completedAt=Store.Stamp;}else t.completedAt=null;
     });guard.Commit();if(original==null)PrepareNewTaskVisibility(cat.Value);Refresh();w.Close();PetReact();
    }catch(Exception e){error.Text=e.Message;}
   },true);save.IsDefault=true;save.Height=36;save.Padding=new Thickness(20,0,20,0);save.Margin=new Thickness(0);buttons.Children.Add(save);
   guard=ProtectDraft(w,original==null?"new":original.id,()=>new Dictionary<string,string>{{"title",name.Text},{"category",cat.Value},{"priority",pri.Value},{"mode",reminderMode.Value},{"every",interval.Text},{"unit",unit.Value},{"due.date",DraftDate(due)},{"due.time",due.Time.Text},{"rem.date",DraftDate(rem)},{"rem.time",rem.Time.Text},{"plan.date",DraftDate(plan)},{"plan.end",DraftDate(planEnd)},{"plan.range",rangePlan.IsChecked==true?"1":"0"},{"notes",notes.Text},{"status",status.Value},{"repeat",repeat.Value},{"steps",stepsInput.Snapshot()},{"exact",exactDue.IsChecked==true?"1":"0"}},data=>{name.Text=DraftValue(data,"title");cat.Select(DraftValue(data,"category","个人"));pri.Select(DraftValue(data,"priority","中"));reminderMode.Select(DraftValue(data,"mode","不提醒"));interval.Text=DraftValue(data,"every","3");unit.Select(DraftValue(data,"unit","天"));RestoreDraftDate(due,DraftValue(data,"due.date"));due.Time.Text=DraftValue(data,"due.time","09:00");RestoreDraftDate(rem,DraftValue(data,"rem.date"));rem.Time.Text=DraftValue(data,"rem.time","09:00");RestoreDraftDate(plan,DraftValue(data,"plan.date"));RestoreDraftDate(planEnd,DraftValue(data,"plan.end"));rangePlan.IsChecked=DraftValue(data,"plan.range")=="1";planEndHost.Visibility=rangePlan.IsChecked==true?Visibility.Visible:Visibility.Collapsed;notes.Text=DraftValue(data,"notes");status.Select(DraftValue(data,"status","待办"));repeat.Select(DraftValue(data,"repeat","不重复"));stepsInput.Restore(DraftValue(data,"steps"));exactDue.IsChecked=DraftValue(data,"exact")=="1";syncDue();},()=>save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
   w.Loaded+=(s,e)=>name.Focus();PresentDialog(w);
  }
  void Tick(){
   try{
    if(Program.UpdateSignal!=null&&Program.UpdateSignal.WaitOne(0)){Exit();return;}
    if(Program.OpenSignal!=null&&Program.OpenSignal.WaitOne(0))OpenBoard();
    var d=Store.Load();SyncReminderWindows(d);var ready=d.tasks.Where(t=>Store.IsReminderDue(t,Store.Now)).ToList();
    if(Features.IsQuiet(Store.Now,Features.Prefs())){foreach(var t in ready)Features.Log(t,"免打扰延后",Store.NextReminder(t).Value.ToString("o"));ready.Clear();}
    if(ready.Count>0){
     var accepted=new List<Todo>();Store.Edit(latest=>{foreach(var t in latest.tasks)if(Store.IsReminderDue(t,Store.Now)&&ready.Any(old=>old.id==t.id&&Store.SameReminderSchedule(old,t))){Store.ReminderSent(t);accepted.Add(Features.Clone(t));}},false);
     if(accepted.Count>0){SyncReminderWindows(Store.Load());ShowReminder(accepted);PetReact();foreach(var t in accepted)Features.Log(t,"已提醒",t.lastReminderScheduledAt);}
    }
    if(++ticks%2==0)Refresh();
   }catch(Exception e){footer.Text="提醒检查失败："+e.Message;footer.Visibility=Visibility.Visible;}
  }
  void ShowReminder(List<Todo> ready,bool test=false){
   var area=SystemParameters.WorkArea;var w=new Window{Title="有绪提醒",Width=390,SizeToContent=SizeToContent.Height,MaxHeight=area.Height-40,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Topmost=true,ShowInTaskbar=Program.PreviewMode,ShowActivated=false,Background=Brushes.Transparent,FontFamily=new FontFamily("Microsoft YaHei UI")};
   var shell=new Border{Background=Brushes.White,CornerRadius=new CornerRadius(18),BorderBrush=B("#DDE8E4"),BorderThickness=new Thickness(1),Margin=new Thickness(10),Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=18,ShadowDepth=3,Opacity=0.13}};w.Content=shell;var layout=new DockPanel{Margin=new Thickness(20,17,20,19)};shell.Child=layout;
   var header=new DockPanel{Margin=new Thickness(0,0,0,15)};DockPanel.SetDock(header,Dock.Top);layout.Children.Add(header);var close=Btn("×",()=>w.Close());close.FontSize=20;close.Width=28;close.Height=28;close.Padding=new Thickness(0);close.Margin=new Thickness(0);close.BorderThickness=new Thickness(0);close.Background=Brushes.Transparent;close.Foreground=Muted;DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
   var icon=Mascot();if(icon!=null){var image=new Image{Source=icon,Width=34,Height=34,Margin=new Thickness(0,0,9,0)};DockPanel.SetDock(image,Dock.Left);header.Children.Add(image);}var label=Text(test?"测试提醒 · 不会修改任务":ready.Count==1?"提醒":"提醒 · "+ready.Count+" 项",13,Muted);label.VerticalAlignment=VerticalAlignment.Center;header.Children.Add(label);header.MouseLeftButtonDown+=(s,e)=>{if(e.OriginalSource is TextBlock||e.OriginalSource is Image)try{w.DragMove();}catch{}};
   var view=Btn("打开面板  ›",()=>{w.Close();OpenBoard();});view.Margin=new Thickness(0,12,0,0);view.BorderThickness=new Thickness(0);view.Background=Brushes.Transparent;view.Foreground=Muted;view.Padding=new Thickness(0,5,0,0);view.HorizontalAlignment=HorizontalAlignment.Right;DockPanel.SetDock(view,Dock.Bottom);layout.Children.Add(view);
   var p=new StackPanel();var sc=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=Math.Max(140,Math.Min(ready.Count>1?340:300,area.Height-210))};layout.Children.Add(sc);w.Tag=new Action(()=>{int count=p.Children.OfType<Panel>().Count(x=>x.Visibility==Visibility.Visible);label.Text=test?"测试提醒 · 不会修改任务":count==1?"提醒":"提醒 · "+count+" 项";});
   foreach(var item in ready){Todo t=item;var card=new StackPanel{Margin=new Thickness(0,0,0,ready.Count>1?16:0)};p.Children.Add(card);var name=Text(t.title,ready.Count>1?14:19,Ink);name.FontWeight=FontWeights.SemiBold;name.Margin=new Thickness(0,0,0,8);card.Children.Add(name);
    if(!test)TrackReminderCard(w,t,card);
    var info=Text(t.category+(Store.Parse(t.dueAt).HasValue?" · 截止 "+Store.Parse(t.dueAt).Value.ToString("M月d日 HH:mm"):""),11,Muted);info.Margin=new Thickness(0,0,0,ready.Count>1?4:16);card.Children.Add(info);if(test){var timing=Text(PreviewSchedule(t),11,Blue);timing.Margin=new Thickness(0,0,0,8);card.Children.Add(timing);}var details=new StackPanel();if(ready.Count>1){var expander=new Expander{Header="处理任务",Content=details,FontSize=11,Foreground=Blue};card.Children.Add(expander);}else card.Children.Add(details);
    Action<Action<Todo>,string> act=(operation,kind)=>{if(test){card.Visibility=Visibility.Collapsed;if(!p.Children.OfType<Panel>().Any(x=>x.Visibility==Visibility.Visible))w.Close();return;}try{Store.Edit(d=>{var task=d.tasks.FirstOrDefault(x=>x.id==t.id);Store.RequireCurrentReminder(t,task);operation(task);});Features.Log(t,kind);DismissReminderCard(w,card);Refresh();}catch(Exception ex){Refresh();Error(ex);}};
    var done=Btn("完成任务",()=>{act(Store.Complete,"已完成");PetReact();},true);done.Margin=new Thickness(0,0,0,9);done.HorizontalAlignment=HorizontalAlignment.Stretch;done.HorizontalContentAlignment=HorizontalAlignment.Center;done.Padding=new Thickness(15,11,15,11);details.Children.Add(done);
    var later=new Grid();for(int i=0;i<4;i++)later.ColumnDefinitions.Add(new ColumnDefinition());details.Children.Add(later);int col=0;
    foreach(int minutes in new[]{10,60,1440}){int m=minutes;var b=Btn(m==10?"10分钟":m==60?"1小时":"明天",()=>act(task=>Store.Snooze(task,m),"稍后 "+m+" 分钟"));b.Margin=new Thickness(0,0,7,0);b.Padding=new Thickness(4,9,4,9);b.HorizontalAlignment=HorizontalAlignment.Stretch;b.HorizontalContentAlignment=HorizontalAlignment.Center;b.Background=B("#F6F7F9");b.BorderThickness=new Thickness(0);Grid.SetColumn(b,col++);later.Children.Add(b);}
    var custom=Btn("自选",()=>CustomSnooze(t,when=>act(task=>{task.snoozedUntil=when;task.updatedAt=Store.Stamp;},"自选稍后时间")));custom.Padding=new Thickness(3,9,3,9);custom.Margin=new Thickness(0);Grid.SetColumn(custom,3);later.Children.Add(custom);
   }
   w.Left=area.Right-w.Width-14;w.Top=area.Top+20;w.Show();w.UpdateLayout();w.Top=Math.Max(area.Top+20,area.Bottom-w.ActualHeight-14);
   if(pet.IsVisible&&new Rect(w.Left,w.Top,w.ActualWidth,w.ActualHeight).IntersectsWith(new Rect(pet.Left,pet.Top,pet.ActualWidth,pet.ActualHeight))){
    if(pet.Top-w.ActualHeight-12>=area.Top+14)w.Top=pet.Top-w.ActualHeight-12;
    else if(pet.Left-w.ActualWidth-12>=area.Left+14)w.Left=pet.Left-w.ActualWidth-12;
    else if(pet.Left+pet.ActualWidth+w.ActualWidth+12<=area.Right-14)w.Left=pet.Left+pet.ActualWidth+12;
   }
   if(Features.Prefs().sound)System.Media.SystemSounds.Asterisk.Play();
  }
  Window exitDialog;
  void RequestExit(){
   if(exitDialog!=null){exitDialog.Activate();return;}
   StackPanel content;
   var dialog=SmallDialog("退出有绪",400,220,out content);
   dialog.Owner=board.IsVisible&&board.WindowState!=WindowState.Minimized?board:pet!=null&&pet.IsVisible?pet:null;
   if(dialog.Owner==null)dialog.WindowStartupLocation=WindowStartupLocation.CenterScreen;
   dialog.SizeToContent=SizeToContent.Height;
   content.Children.Add(Text("退出后，任务提醒将暂停，直到再次打开有绪。",14,Muted));
   var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,22,0,0)};
   var cancel=Btn("取消",()=>dialog.Close());
   cancel.IsCancel=true;
   row.Children.Add(cancel);
   bool confirmed=false;
   row.Children.Add(Btn("退出有绪",()=>{confirmed=true;dialog.Close();},true));
   content.Children.Add(row);
   dialog.Loaded+=(s,e)=>cancel.Focus();
   exitDialog=dialog;
   try{PresentDialog(dialog);}finally{exitDialog=null;}
   if(confirmed)Exit();
  }
  new void Exit(){try{foreach(var flush in draftFlushers.ToArray())flush();SaveBoardState();SavePosition();}catch(Exception ex){Error(ex);return;}exiting=true;if(featureTimer!=null)featureTimer.Stop();if(windowTimer!=null)windowTimer.Stop();if(timer!=null)timer.Stop();if(tray!=null){tray.Visible=false;var menu=tray.ContextMenuStrip;tray.Dispose();if(menu!=null)menu.Dispose();}Shutdown();}
 }
 public static class Program {
  public static EventWaitHandle OpenSignal,UpdateSignal;
  public static bool PreviewMode;
  [STAThread] public static int Main(string[] args){
   try{
    PreviewMode=args.Contains("--preview");
    if(args.Length==6&&args[0]=="--render-preview")return Companion.RenderOffline(args[1],args[2],int.Parse(args[3]),int.Parse(args[4]),args[5]);
    if(args.Length>0&&args[0]=="--self-test")return SelfTest(args.Length>1?args[1]:Path.Combine(Store.Root,"test-data"));
    if(args.Length==3&&args[0]=="--request")return Request(args[1],args[2]);
    string suffix=BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(Store.Root.ToLowerInvariant()))).Replace("-","").Substring(0,20);
    OpenSignal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\TaskSpriteOpen_"+suffix);
    UpdateSignal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\TaskSpriteStop_"+suffix);
    if(args.Contains("--prepare-update")){UpdateSignal.Set();return 0;}
    bool fresh;using(var mutex=new Mutex(true,"Local\\TaskSpriteUI_"+suffix,out fresh)){
     if(!fresh){OpenSignal.Set();return 0;}
     new Companion().Run();
    }return 0;
   }catch(Exception ex){File.WriteAllText(Path.Combine(Store.Root,"startup-error.log"),ex.ToString());if(args.Contains("--render-preview"))return 1;MessageBox.Show(ex.Message,"有绪启动失败");return 1;}
  }
  static int Request(string input,string output){
   var json=new JavaScriptSerializer();try{
    var request=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(input,Encoding.UTF8));
    string op=Convert.ToString(request["operation"]);string id=request.ContainsKey("id")?Convert.ToString(request["id"]):null;
    if(op=="remove-unused-fields"){Store.Edit(d=>{foreach(var t in d.tasks){t.project=null;t.nextAction=null;if(t.completionHistory!=null)foreach(var record in t.completionHistory)record.project=null;}},false,false);Features.RemoveUnusedContent();File.WriteAllText(output,json.Serialize(new{ok=true,taskCount=Store.Load().tasks.Count}),new UTF8Encoding(false));return 0;}
    if(op=="undo"){Features.Undo();File.WriteAllText(output,json.Serialize(new{ok=true,data=Store.Load()}),new UTF8Encoding(false));return 0;}
    if(op=="completions"){var records=Store.Load().tasks.Where(t=>id==null||t.id==id).SelectMany(t=>t.completionHistory??new List<CompletionRecord>()).OrderByDescending(x=>x.at).ToList();File.WriteAllText(output,json.Serialize(new{ok=true,records=records}),new UTF8Encoding(false));return 0;}
    if(op=="history"){File.WriteAllText(output,json.Serialize(new{ok=true,events=Features.History()}),new UTF8Encoding(false));return 0;}
    if(op=="import"){var incoming=Store.Decode(json.Serialize(request["data"]));Store.Import(incoming);File.WriteAllText(output,json.Serialize(new{ok=true,data=Store.Load()}),new UTF8Encoding(false));return 0;}
    if(!new[]{"list","add","update","complete","focus","snooze"}.Contains(op))throw new Exception("Unknown operation");
    var result=Store.Edit(op=="list"?(Action<TaskData>)null:d=>{
     if(op=="complete"){var task=d.tasks.First(x=>x.id==id);Store.Complete(task);return;}
     if(op=="focus"){var task=d.tasks.First(x=>x.id==id);Store.SetFocus(d,task);return;}
     if(op=="snooze"){int mins=Convert.ToInt32(request["minutes"]);if(mins<1||mins>525600)throw new Exception("minutes must be 1 to 525600");Store.Snooze(d.tasks.First(x=>x.id==id),mins);return;}
     Todo t=op=="add"?new Todo{id=Guid.NewGuid().ToString("N"),category="个人",status="待办",priority="中",repeat="不重复",createdAt=Store.Stamp}:d.tasks.First(x=>x.id==id);
     var previousReminder=Features.Clone(t);var props=new[]{"title","category","status","priority","dueAt","reminderAt","notes","nextAction","repeat","reminderUnit","project","plannedFor","plannedUntil","startDate"};
     foreach(string key in props)if(request.ContainsKey(key)){
      string val=request[key]==null?null:Convert.ToString(request[key]);
      if((key=="dueAt"||key=="reminderAt")&&!string.IsNullOrEmpty(val)&&!Store.Parse(val).HasValue)throw new Exception("Invalid ISO date");
      if(key=="reminderAt"&&t.reminderAt!=val){t.notifiedAt=null;t.snoozedUntil=null;t.lastReminderScheduledAt=null;}
      typeof(Todo).GetProperty(key).SetValue(t,val,null);
     }
     foreach(string key in new[]{"longTerm","dueDateOnly","isDemo"})if(request.ContainsKey(key))typeof(Todo).GetProperty(key).SetValue(t,Convert.ToBoolean(request[key]),null);
     if(request.ContainsKey("reminderEvery")){t.reminderEvery=Convert.ToInt32(request["reminderEvery"]);}
     bool changedSchedule=previousReminder.reminderAt!=t.reminderAt||previousReminder.reminderEvery!=t.reminderEvery||previousReminder.reminderUnit!=t.reminderUnit;if(!Store.Active(previousReminder)&&Store.Active(t)){t.notifiedAt=null;t.snoozedUntil=null;}if(changedSchedule){t.notifiedAt=null;t.snoozedUntil=null;t.lastReminderScheduledAt=null;}if((op=="add"||changedSchedule)&&!(request.ContainsKey("allowPastReminder")&&Convert.ToBoolean(request["allowPastReminder"])))Store.ValidateNewReminder(t.reminderAt,true,Store.Now);
     if(t.reminderEvery<0||t.reminderEvery>3650)throw new Exception("reminderEvery must be 0 to 3650");
     if(t.reminderEvery>0&&(string.IsNullOrEmpty(t.reminderAt)||!new[]{"分钟","小时","天","周"}.Contains(t.reminderUnit)))throw new Exception("Recurring reminder needs time and unit");
     if(string.IsNullOrWhiteSpace(t.title))throw new Exception("Task title required");
     if(!new[]{"个人","工作"}.Contains(t.category)||!new[]{"待办","进行中","等待中","已完成","已取消"}.Contains(t.status)||!new[]{"高","中","低"}.Contains(t.priority)||!new[]{"不重复","每天","每周"}.Contains(t.repeat))throw new Exception("Invalid task field");
     if(t.repeat!="不重复"&&string.IsNullOrEmpty(t.dueAt)&&string.IsNullOrEmpty(t.reminderAt))throw new Exception("Recurring task needs a date");
     if(t.status=="已完成"){if(t.completedAt==null)t.completedAt=Store.Stamp;}else t.completedAt=null;
     t.updatedAt=Store.Stamp;if(op=="add")d.tasks.Add(t);
    });File.WriteAllText(output,json.Serialize(new{ok=true,data=result}),new UTF8Encoding(false));return 0;
   }catch(Exception e){File.WriteAllText(output,json.Serialize(new{ok=false,error=e.Message}),new UTF8Encoding(false));return 2;}
  }
  static int SelfTest(string path){
   Store.Root=Path.GetFullPath(path);Directory.CreateDirectory(Store.Root);var report=new List<string>();
   try{
    Store.Edit(d=>d.tasks.Clear());Store.Edit(d=>d.tasks.Add(new Todo{id="test",title="中文任务与 emoji 🌟",category="工作",status="进行中",priority="高",dueAt=Store.Format(Store.Now.AddHours(1)),reminderAt=Store.Format(Store.Now.AddMinutes(-1)),repeat="不重复"}));
    var t=Store.Load().tasks.Single();if(t.title!="中文任务与 emoji 🌟")throw new Exception("Unicode roundtrip failed");report.Add("PASS Unicode JSON atomic persistence");
    if(!Store.Parse(t.reminderAt).HasValue||Store.Parse(t.reminderAt)>Store.Now)throw new Exception("Reminder not due");report.Add("PASS due reminder / UTC+8");
    Store.Edit(d=>Store.Complete(d.tasks[0]));if(Store.Active(Store.Load().tasks[0]))throw new Exception("Completion failed");report.Add("PASS completion and archive");
    Store.Edit(d=>{var x=d.tasks[0];x.repeat="每天";x.status="待办";x.dueAt=Store.Format(Store.Now.AddDays(-10));x.reminderAt=x.dueAt;Store.Complete(x);});t=Store.Load().tasks[0];if(!Store.Active(t)||Store.Parse(t.dueAt)<=Store.Now||Store.Parse(t.reminderAt)<=Store.Now)throw new Exception("Repeat failed");report.Add("PASS recurrence skips missed periods");
    Store.Edit(d=>{var x=d.tasks[0];x.repeat="不重复";x.status="待办";x.reminderEvery=3;x.reminderUnit="天";x.reminderAt=Store.Format(Store.Now.AddDays(-10));x.notifiedAt=null;Store.ReminderSent(x);});t=Store.Load().tasks[0];if(!Store.NeedsReminder(t)||Store.Parse(t.reminderAt)<=Store.Now||Store.Parse(t.reminderAt)>Store.Now.AddDays(3))throw new Exception("3-day reminder failed");report.Add("PASS every 3 days: one catch-up and next future reminder");
    Store.Edit(d=>{var x=d.tasks[0];x.reminderEvery=15;x.reminderUnit="分钟";x.reminderAt=Store.Format(Store.Now.AddMinutes(-1));Store.ReminderSent(x);});t=Store.Load().tasks[0];if(Store.Parse(t.reminderAt)<=Store.Now||Store.Parse(t.reminderAt)>Store.Now.AddMinutes(15))throw new Exception("Minute reminder failed");report.Add("PASS custom minute interval");
    Store.Edit(d=>Store.Complete(d.tasks[0]));if(Store.NeedsReminder(Store.Load().tasks[0]))throw new Exception("Completed task still reminds");report.Add("PASS completing task stops repeating reminders");
    Store.Edit(d=>{var x=d.tasks[0];x.status="待办";x.reminderAt=Store.Format(Store.Now.AddDays(3));Store.Snooze(x,10);});t=Store.Load().tasks[0];if(Store.NextReminder(t)>Store.Now.AddMinutes(11)||Store.NextReminder(t)<Store.Now)throw new Exception("Snooze failed");report.Add("PASS snooze overrides next reminder");
    Store.Edit(d=>Store.Complete(d.tasks[0]));if(Store.Load().tasks[0].snoozedUntil!=null||Store.NeedsReminder(Store.Load().tasks[0]))throw new Exception("Snooze complete failed");report.Add("PASS completion cancels snooze");
    Store.Edit(d=>{d.tasks[0].status="待办";for(int i=1;i<=3;i++)d.tasks.Add(new Todo{id="focus"+i,title="focus"+i,category="个人",status="待办",priority="中",repeat="不重复"});for(int i=0;i<3;i++)Store.SetFocus(d,d.tasks[i]);});bool limit=false;try{Store.Edit(d=>Store.SetFocus(d,d.tasks[3]));}catch{limit=true;}if(!limit||Store.Load().tasks.Count(x=>x.focusDate==Store.Now.ToString("yyyy-MM-dd"))!=3)throw new Exception("Focus limit failed");report.Add("PASS focus limited to three active tasks per day");
    if(!File.Exists(Path.Combine(Store.Root,"data","backups","tasks-"+Store.Now.ToString("yyyy-MM-dd")+".json")))throw new Exception("Daily backup missing");report.Add("PASS automatic daily backup");
    var serializer=new JavaScriptSerializer();var imported=serializer.Deserialize<Todo>(serializer.Serialize(Store.Load().tasks[0]));imported.title="newer import";imported.updatedAt=Store.Format(Store.Now.AddHours(1));Store.Import(new TaskData{tasks=new List<Todo>{imported}});if(Store.Load().tasks.Count!=4||Store.Load().tasks.First(x=>x.id==imported.id).title!="newer import")throw new Exception("Import merge failed");var older=serializer.Deserialize<Todo>(serializer.Serialize(imported));older.title="older import";older.updatedAt=Store.Format(Store.Now.AddHours(-1));Store.Import(new TaskData{tasks=new List<Todo>{older}});if(Store.Load().tasks.First(x=>x.id==imported.id).title!="newer import")throw new Exception("Older import overwrote newer task");report.Add("PASS merge keeps existing tasks and newer records");
    report.AddRange(FeatureTests.Run(Store.Root));
    bool rejected=false;File.WriteAllText(Store.DataPath,"{not-valid-json");try{Store.Load();}catch{rejected=true;}if(!rejected||File.ReadAllText(Store.DataPath)!="{not-valid-json")throw new Exception("Corruption guard failed");report.Add("PASS corrupt file preserved, backup available");
    File.WriteAllLines(Path.Combine(Store.Root,"self-test.txt"),report,Encoding.UTF8);return 0;
   }catch(Exception e){report.Add("FAIL "+e);File.WriteAllLines(Path.Combine(Store.Root,"self-test.txt"),report,Encoding.UTF8);return 2;}
  }
 }
}
