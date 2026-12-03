using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
namespace TaskSprite {
 public partial class Companion {
  void CheckInteractionDetails(string root){
   if(!File.Exists(Path.Combine(root,"preview.fixture")))throw new Exception("Detail checks require an isolated QA fixture.");
   var report=new List<string>();Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);report.Add("PASS "+label);};
   SelectView("全部任务");ResetTaskFilters();
   var project=tasks.Where(t=>Store.Active(t)&&!string.IsNullOrWhiteSpace(t.project)).Select(t=>t.project).First();
   projectControl.SelectedItem=project;priorityControl.SelectedItem="高优先级";statusFilterControl.SelectedItem="等待中";search.Text="__detail_no_match__";
   check(activeFiltersBar.Visibility==Visibility.Visible&&ContainsText(taskList,"没有找到匹配的事项"),"active filters are explained beside a filtered empty state");
   ResetTaskFilters();check(projectFilterValue=="全部项目"&&Convert.ToString(projectControl.SelectedItem)=="全部项目"&&statusFilter=="全部状态"&&Convert.ToString(statusFilterControl.SelectedItem)=="全部状态"&&priorityFilter=="全部优先级"&&search.Text=="","clear filters synchronizes query state and all visible controls");
   check(activeFiltersBar.Visibility==Visibility.Collapsed,"filter summary disappears when no filters remain");
   SelectView("今天");check(Convert.ToString(viewFilterControl.SelectedItem)=="今天","special view selection is reflected in its dropdown");ResetTaskFilters();check(filter=="全部任务"&&Convert.ToString(viewFilterControl.SelectedItem)=="全部任务","clearing a special view returns to all pending tasks");
   SelectView("已完成");check(((FrameworkElement)viewFilterControl.Parent).Visibility==Visibility.Collapsed,"pending-only view selector is hidden in completion records");SelectView("全部任务");
   projectControl.SelectedItem=project;priorityControl.SelectedItem="低优先级";statusFilterControl.SelectedItem="等待中";search.Text="old query";PrepareNewTaskVisibility("工作");RenderTasks();check(categoryFilter=="工作"&&statusFilter=="全部状态"&&priorityFilter=="全部优先级"&&projectFilterValue=="全部项目"&&search.Text=="","new task preparation clears conditions that could hide the new record");ResetTaskFilters();
   var first=tasks.First(Store.Active);InspectTask(first);var child=inspectorContent.Children[0];RefreshTaskInspector();check(object.ReferenceEquals(child,inspectorContent.Children[0]),"unchanged inspector content is retained instead of rebuilding controls");
   check(HandleWorkspaceEscape()&&selectedTaskId==null&&inspectorHost.Visibility==Visibility.Collapsed,"Escape closes the in-app task inspector");
   filterPanel.Visibility=Visibility.Visible;check(HandleWorkspaceEscape()&&filterPanel.Visibility==Visibility.Collapsed,"Escape collapses the expanded filter panel");
   SetTaskStatus(first.id,first.status=="进行中"?"等待中":"进行中");check(stateToastLabel.Text.Contains(first.title.Length>20?first.title.Substring(0,20):first.title),"status feedback identifies the affected task");UndoLast();check(completionFeedback==null&&stateToast.Visibility==Visibility.Collapsed,"toolbar undo clears obsolete completion feedback");
   check(OverdueText(TimeSpan.FromMinutes(5))=="逾期 5 分钟"&&OverdueText(TimeSpan.FromHours(3))=="逾期 3 小时"&&OverdueText(TimeSpan.FromDays(2.2))=="逾期 2 天","overdue labels distinguish minutes, hours and days");
   foreach(var task in tasks.Where(Store.Active).ToArray())Store.Edit(data=>Store.SetState(data,task.id,"已完成"));lastRendered=null;Refresh();ResetTaskFilters();check(ContainsText(taskList,"暂无待办任务")&&!ContainsText(taskList,"清除筛选"),"genuinely empty pending list avoids a misleading clear-filter action");
   search.Text="no completed result";SelectView("已完成");ResetTaskFilters();check(filter=="已完成"&&search.Text==""&&ContainsText(taskList,"今天"),"clear filters stays inside completion records");
   File.WriteAllLines(Path.Combine(root,"interaction-detail-checks.txt"),report);
  }
 }
}
