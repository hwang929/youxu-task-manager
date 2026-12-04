using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
namespace TaskSprite {
 public partial class Companion {
  void CheckStatusFlows(string root){
   if(!File.Exists(Path.Combine(root,"preview.fixture")))throw new Exception("Status flow checks require an isolated QA fixture.");
   var report=new List<string>();Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);report.Add("PASS "+label);};
   check(nav.Children.Count==4&&filter=="全部任务","today, week, all tasks and completion records are the primary destinations");
   check(!HasCompletionButton(taskList),"task list contains no completion checkbox or circle button");
   var task=Features.Clone(tasks.First(t=>Store.Active(t)&&t.repeat=="不重复"));string id=task.id;int taskCount=tasks.Count;
   Action<string> select=state=>{var current=Store.Load().tasks.First(t=>t.id==id);var control=StateControl(current);((MenuItem)control.ContextMenu.Items.Cast<MenuItem>().First(item=>Convert.ToString(item.Header)==state)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));};
   select("进行中");check(Store.Load().tasks.First(t=>t.id==id).status=="进行中","status menu changes a task to in progress");
   int steps=Features.UndoSteps().Count;select("进行中");check(Features.UndoSteps().Count==steps,"selecting the current state does not add a false undo step");
   select("等待中");check(Store.Load().tasks.First(t=>t.id==id).status=="等待中","same status menu supports waiting");
   var before=Features.Clone(Store.Load().tasks.First(t=>t.id==id));int history=before.completionHistory==null?0:before.completionHistory.Count;
   select("已完成");var completed=Store.Load().tasks.First(t=>t.id==id);check(completed.status=="已完成"&&Store.Parse(completed.completedAt).HasValue,"completion stores a completion timestamp");
   check(completed.completionHistory.Count==history+1,"completion writes exactly one history record");
   check(completionFeedback!=null&&stateToast.Visibility==Visibility.Visible&&toastUndoId!=null,"completion retains temporary row feedback and exposes undo");
   UndoStateChange();var undone=Store.Load().tasks.First(t=>t.id==id);check(undone.status==before.status&&(undone.completionHistory==null?0:undone.completionHistory.Count)==history,"toast undo restores state and completion history");
   select("已完成");FinishCompletionFeedback();check(!renderedTaskIds.Contains(id),"completed task leaves the pending list after feedback");
   SelectView("已完成");check(renderedTaskIds.Contains(id),"completion records are grouped under the completion date");
   select("进行中");var reopened=Store.Load().tasks.First(t=>t.id==id);check(reopened.status=="进行中"&&reopened.completedAt==null&&filter=="全部任务"&&renderedTaskIds.Contains(id),"same menu restores completed task to in progress");
   check(reopened.title==task.title&&reopened.priority==task.priority&&reopened.dueAt==task.dueAt&&tasks.Count==taskCount,"restoring preserves task identity, priority, dates and count");
   SelectView("全部任务");InspectTask(reopened);check(inspectorHost.Visibility==Visibility.Visible&&ContainsText(inspectorContent,task.title),"task details open inside the main window");selectedTaskId=null;RenderTasks();
   SetViewMode("看板");check(!HasCompletionButton(taskList),"board cards also use state menus instead of completion checkboxes");SetViewMode("列表");
   search.Text="__no_match__";check(ContainsText(taskList,"没有找到匹配的事项"),"search renders a clear empty state");search.Clear();
   priorityControl.SelectedItem="高优先级";check(priorityFilter=="高优先级","priority filtering remains available");priorityControl.SelectedIndex=0;
   var another=tasks.Last(t=>Store.Active(t)&&t.id!=id&&t.repeat=="不重复");SetTaskStatus(another.id,"已完成");check(!renderedTaskIds.Contains(another.id)&&toastUndoId!=null,"completed task leaves the pending list and remains undoable");UndoStateChange();
   string original=File.ReadAllText(Store.DataPath);bool invalid=false;try{Store.Edit(data=>Store.SetState(data,id,"不存在"));}catch{invalid=true;}check(invalid&&original==File.ReadAllText(Store.DataPath),"invalid state changes cannot alter the task file");
   SetTaskStatus(id,"待办");string token=toastUndoId;Store.Edit(data=>data.tasks.First(t=>t.id==id).notes="later isolated edit");bool stale=false;try{Features.UndoExpected(token);}catch{stale=true;}check(stale&&Store.Load().tasks.First(t=>t.id==id).notes=="later isolated edit","toast undo cannot accidentally revert a later operation");Features.Undo();
   string cycleId="status-flow-cycle";Store.Edit(data=>data.tasks.Add(new Todo{id=cycleId,title="周期测试",category="工作",status="进行中",priority="中",repeat="每天",dueAt=Store.Format(Store.Now.AddDays(-2)),createdAt=Store.Stamp,updatedAt=Store.Stamp}));
   SetTaskStatus(cycleId,"已完成");var cycle=Store.Load().tasks.First(t=>t.id==cycleId);check(cycle.status=="待办"&&Store.Parse(cycle.dueAt)>Store.Now&&cycle.completionHistory.Count==1,"recurring completion records this cycle and schedules the next pending cycle");UndoStateChange();check(Store.Load().tasks.First(t=>t.id==cycleId).status=="进行中","recurring completion can also be undone");
   var removed=Features.Clone(Store.Load().tasks.First(t=>t.id==id));
   RemoveTask(removed);
   check(!Store.Load().tasks.Any(t=>t.id==id)&&toastUndoId!=null,"deleting removes the task and exposes undo");
   UndoStateChange();
   check(Features.Json(Store.Load().tasks.First(t=>t.id==id))==Features.Json(removed),"undo restores all fields of the deleted task");
   File.WriteAllLines(Path.Combine(root,"status-flow-checks.txt"),report);
  }
  bool HasCompletionButton(DependencyObject parent){var button=parent as Button;if(button!=null&&new[]{"○","✓"}.Contains(Convert.ToString(button.Content)))return true;var check=parent as CheckBox;if(check!=null)return true;for(int i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent);i++)if(HasCompletionButton(System.Windows.Media.VisualTreeHelper.GetChild(parent,i)))return true;var panel=parent as Panel;if(panel!=null)foreach(UIElement child in panel.Children)if(HasCompletionButton(child))return true;return false;}
 }
}
