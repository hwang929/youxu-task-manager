using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace TaskSprite {
 public static partial class Store {
  public static bool SetState(TaskData data,string id,string state){
   if(!new[]{"待办","进行中","等待中","已完成"}.Contains(state))throw new Exception("请选择有效的任务状态。");
   var task=data.tasks.First(t=>t.id==id);if(task.status==state)return false;
   if(state=="已完成"){if(!Active(task))task.status="待办";Complete(task);return true;}
   bool reopening=!Active(task);task.status=state;task.completedAt=null;
   if(reopening){task.notifiedAt=null;task.snoozedUntil=null;task.lastReminderScheduledAt=null;}
   task.updatedAt=Stamp;return true;
  }
 }
 public static partial class Features {
  public static string UndoExpected(string id){return Locked(()=>{var steps=UndoSteps();if(steps.Count==0||steps.Last().id!=id)throw new Exception("这次修改之后已有其他操作，请使用工具栏的撤销逐步恢复。");return Undo();});}
 }
 public partial class Companion {
  Todo completionFeedback;
  int completionFeedbackIndex;
  System.Collections.Generic.List<string> renderedTaskIds=new System.Collections.Generic.List<string>();
  DispatcherTimer completionTimer,toastTimer;
  string toastUndoId;
  string toastOriginView;
  Border stateToast;
  TextBlock stateToastLabel;
  Button stateToastUndo;
  static Brush StateInk(string value){return B(value=="进行中"?"#416ECC":value=="等待中"?"#AA7927":value=="已完成"?"#25824F":"#536178");}
  static Brush StateFill(string value){return B(value=="进行中"?"#EDF3FF":value=="等待中"?"#FFF7E8":value=="已完成"?"#ECF8F0":"#F4F6FA");}
  Button StateControl(Todo task){
   var button=Btn(task.status+"  ⌄",()=>{});button.Background=Brushes.White;button.Foreground=StateInk(task.status);button.BorderBrush=B(task.status=="进行中"?"#D1DCEF":task.status=="等待中"?"#E8DCC4":task.status=="已完成"?"#CFE4D6":"#DDD6E8");button.BorderThickness=new Thickness(1);button.Padding=new Thickness(10,0,10,0);button.Height=32;button.MinHeight=32;button.FontSize=12;button.Width=98;button.Margin=new Thickness(0,0,8,0);button.ToolTip="修改任务状态，自动保存";System.Windows.Automation.AutomationProperties.SetName(button,task.title+"，状态："+task.status);
   var menu=new ContextMenu();foreach(string value in new[]{"待办","进行中","等待中","已完成"}){string state=value;var item=new MenuItem{Header=value,IsCheckable=true,IsChecked=task.status==value,Foreground=StateInk(value)};item.Click+=(s,e)=>SetTaskStatus(task.id,state);menu.Items.Add(item);}button.Content=DropdownLabel(task.status,StateInk(task.status));button.ContextMenu=menu;button.Click+=(s,e)=>{menu.PlacementTarget=button;menu.IsOpen=true;};return button;
  }
  void SetTaskStatus(string id,string state){
   try{
    var previousSteps=Features.UndoSteps();string previousId=previousSteps.Count>0?previousSteps.Last().id:null;int previousIndex=renderedTaskIds.IndexOf(id);
    bool changed=false,wasCompleted=false;string origin=filter;Store.Edit(data=>{wasCompleted=data.tasks.First(t=>t.id==id).status=="已完成";changed=Store.SetState(data,id,state);});if(!changed)return;toastOriginView=origin;
    var task=Store.Load().tasks.First(t=>t.id==id);var steps=Features.UndoSteps();toastUndoId=steps.Count>0&&steps.Last().id!=previousId?steps.Last().id:null;if(stateToastUndo!=null)stateToastUndo.IsEnabled=toastUndoId!=null;
    if(wasCompleted&&state!="已完成"){filter=origin=="今天"?"今天":"全部任务";statusFilter="全部状态";priorityFilter="全部优先级";projectFilterValue="全部项目";bool currentRendering=rendering;rendering=true;statusFilterControl.SelectedIndex=0;priorityControl.SelectedIndex=0;rendering=currentRendering;}
    if(completionTimer!=null)completionTimer.Stop();completionFeedback=state=="已完成"&&task.status=="已完成"?Features.Clone(task):null;completionFeedbackIndex=Math.Max(0,previousIndex);
    if(completionFeedback!=null&&!OfflineMode){completionTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1400)};completionTimer.Tick+=(s,e)=>{completionTimer.Stop();FinishCompletionFeedback();};completionTimer.Start();}
    ShowStateToast("「"+ShortText(task.title,20)+"」"+(state=="已完成"?(task.status=="已完成"?"已标记为已完成":"本次已完成，已安排下次任务"):wasCompleted?"已恢复为"+state:"状态已改为"+state));stateToast.ToolTip=task.title;
    lastRendered=null;Refresh();
   }catch(Exception error){Error(error);}
  }
  void DeleteTask(Todo task){
   StackPanel content;
   var dialog=SmallDialog("删除任务",420,250,out content);
   dialog.SizeToContent=SizeToContent.Height;
   var title=Text(task.title,15,Ink);
   title.FontWeight=FontWeights.SemiBold;
   title.MaxHeight=48;
   title.TextTrimming=TextTrimming.CharacterEllipsis;
   content.Children.Add(title);
   var hint=Text("子任务、提醒和完成记录也会移除。删除后可以撤销。",13,Muted);
   hint.Margin=new Thickness(0,8,0,0);
   content.Children.Add(hint);
   var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,22,0,0)};
   var cancel=Btn("取消",()=>dialog.Close());
   cancel.IsCancel=true;
   actions.Children.Add(cancel);
   bool confirmed=false;
   var remove=Btn("删除任务",()=>{confirmed=true;dialog.Close();},true);
   remove.Background=B("#A34555");
   remove.BorderBrush=remove.Background;
   actions.Children.Add(remove);
   content.Children.Add(actions);
   cancel.Focus();
   PresentDialog(dialog);
   if(confirmed)RemoveTask(task);
  }
  void RemoveTask(Todo task){
   try{
    var previous=Features.UndoSteps().LastOrDefault();
    bool removed=false;
    Store.Edit(data=>{removed=data.tasks.RemoveAll(item=>item.id==task.id)>0;});
    if(!removed){lastRendered=null;Refresh();return;}
    var latest=Features.UndoSteps().LastOrDefault();
    toastUndoId=latest!=null&&(previous==null||latest.id!=previous.id)?latest.id:null;
    toastOriginView=filter;
    if(stateToastUndo!=null)stateToastUndo.IsEnabled=toastUndoId!=null;
    if(selectedTaskId==task.id)CloseTaskInspector();
    if(completionFeedback!=null&&completionFeedback.id==task.id){completionFeedback=null;if(completionTimer!=null)completionTimer.Stop();}
    ShowStateToast("已删除「"+ShortText(task.title,20)+"」");
    if(stateToast!=null)stateToast.ToolTip=task.title;
    lastRendered=null;Refresh();
   }catch(Exception error){Error(error);}
  }
  void FinishCompletionFeedback(){completionFeedback=null;RenderTasks();}
  void ShowStateToast(string message){if(stateToast==null)return;stateToastLabel.Text=message;stateToast.Visibility=Visibility.Visible;if(toastTimer!=null)toastTimer.Stop();if(!OfflineMode){toastTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(7)};toastTimer.Tick+=(s,e)=>{toastTimer.Stop();stateToast.Visibility=Visibility.Collapsed;};toastTimer.Start();}}
  void UndoStateChange(){try{if(toastUndoId==null)return;Features.UndoExpected(toastUndoId);filter=toastOriginView??filter;completionFeedback=null;if(completionTimer!=null)completionTimer.Stop();stateToast.Visibility=Visibility.Collapsed;lastRendered=null;Refresh();}catch(Exception error){Error(error);}}
  void AddStateToast(Panel parent){var row=new DockPanel();var undo=QuietButton("撤销",UndoStateChange);stateToastUndo=undo;undo.Foreground=Blue;undo.Margin=new Thickness(15,0,0,0);DockPanel.SetDock(undo,Dock.Right);row.Children.Add(undo);stateToastLabel=Text("",13,Ink);stateToastLabel.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(stateToastLabel);stateToast=new Border{Child=row,Padding=new Thickness(14,8,14,8),Background=Brushes.White,BorderBrush=B("#DED5EA"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Margin=new Thickness(0,72,0,0),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,MaxWidth=360,Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=16,ShadowDepth=3,Opacity=0.10},Visibility=Visibility.Collapsed};parent.Children.Add(stateToast);}
 }
}
