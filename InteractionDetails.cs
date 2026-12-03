using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace TaskSprite {
 public partial class Companion {
  ComboBox viewFilterControl;
  WrapPanel activeFiltersBar;
  TextBlock activeFiltersText;
  string lastNavigationView,lastCategoryView;
  IInputElement inspectorReturnFocus;
  string inspectorFingerprint;
  void BuildActiveFilters(Panel parent){activeFiltersBar=new WrapPanel{Margin=new Thickness(0,0,0,14),Visibility=Visibility.Collapsed};activeFiltersText=Text("",12,Muted);activeFiltersText.VerticalAlignment=VerticalAlignment.Center;activeFiltersText.MaxWidth=460;activeFiltersText.MaxHeight=44;activeFiltersBar.Children.Add(activeFiltersText);var clear=QuietButton("清除筛选",()=>ResetTaskFilters());clear.Foreground=Blue;clear.Padding=new Thickness(9,4,0,4);clear.Margin=new Thickness(7,0,0,0);activeFiltersBar.Children.Add(clear);parent.Children.Add(activeFiltersBar);}
  bool HasTaskFilters(){if(search.Text.Trim().Length>0)return true;if(filter=="已完成")return archivePriority!="全部优先级"||archivePeriod!="全部时间";if(filter!="全部任务")return false;return categoryFilter!="全部"||priorityFilter!="全部优先级"||statusFilter!="全部状态";}

  void SyncFilterControls(){if(projectControl==null)return;bool before=rendering;rendering=true;try{projectControl.SelectedItem=projectFilterValue;((FrameworkElement)projectControl.Parent).Visibility=Visibility.Collapsed;groupControl.Visibility=Visibility.Collapsed;priorityControl.SelectedItem=priorityFilter;statusFilterControl.SelectedItem=statusFilter;if(viewFilterControl!=null){((FrameworkElement)viewFilterControl.Parent).Visibility=Visibility.Collapsed;viewFilterControl.SelectedItem=filter=="工作台"?"全部任务":filter;}if(activeFiltersBar!=null){var labels=new List<string>();if(projectFilterValue!="全部项目")labels.Add("项目："+projectFilterValue);if(filter=="全部任务"&&priorityFilter!="全部优先级")labels.Add(priorityFilter);if(filter=="全部任务"&&statusFilter!="全部状态")labels.Add("状态："+statusFilter);if(!new[]{"全部任务","已完成","今天","本周计划","长期项目"}.Contains(filter))labels.Add("视图："+filter);if(groupControl.IsChecked==true)labels.Add("按项目分组");if(search.Text.Trim().Length>0)labels.Add("搜索："+ShortText(search.Text.Trim(),18));activeFiltersText.Text=string.Join("  ·  ",labels);activeFiltersText.ToolTip=activeFiltersText.Text;activeFiltersBar.Visibility=labels.Count>0?Visibility.Visible:Visibility.Collapsed;}}finally{rendering=before;}}
  void ResetTaskFilters(bool preserveGrouping=false){bool before=rendering;rendering=true;try{categoryFilter="全部";priorityFilter="全部优先级";statusFilter="全部状态";projectFilterValue="全部项目";if(filter=="已完成"){archivePriority="全部优先级";archivePeriod="全部时间";archivePriorityControl.SelectedItem=archivePriority;archivePeriodControl.SelectedItem=archivePeriod;}else filter="全部任务";search.Clear();if(!preserveGrouping&&groupControl.IsChecked==true){groupControl.IsChecked=false;Features.UpdatePrefs(p=>p.groupProjects=false);}SyncFilterControls();}finally{rendering=before;}RenderTasks();if(modernScroll!=null)modernScroll.ScrollToTop();}
  void PrepareNewTaskVisibility(string category){bool before=rendering;rendering=true;try{filter="全部任务";categoryFilter=category;priorityFilter="全部优先级";statusFilter="全部状态";projectFilterValue="全部项目";selectedTaskId=null;search.Clear();SyncFilterControls();}finally{rendering=before;}ArrangeTaskInspector();if(modernScroll!=null)modernScroll.ScrollToTop();}
  void RenderTaskEmptyState(bool archive){bool filtered=HasTaskFilters();var title=Text(filtered?"没有找到匹配的事项":archive?"还没有完成记录":"待办清单已清空",18,Ink);title.Margin=new Thickness(0,32,0,12);taskList.Children.Add(title);var hint=Text(filtered?"可以调整条件，或清除筛选后查看全部事项。":archive?"任务标记为已完成后，会按完成日期保存在这里。":"新事项可以从右上角新建，已完成的工作保存在完成记录中。",13,Muted);hint.Margin=new Thickness(0,0,0,15);taskList.Children.Add(hint);if(!filtered&&!archive){var history=QuietButton("查看完成记录 →",()=>SelectView("已完成"));history.Foreground=Blue;history.HorizontalAlignment=HorizontalAlignment.Left;history.Padding=new Thickness(0,7,0,7);taskList.Children.Add(history);}}
  bool HandleWorkspaceEscape(){if(selectedTaskId!=null){CloseTaskInspector();return true;}if(search.IsKeyboardFocusWithin&&search.Text.Length>0){search.Clear();return true;}return false;}
  void CloseTaskInspector(){selectedTaskId=null;ArrangeTaskInspector();RenderTasks();if(!OfflineMode&&inspectorReturnFocus!=null)try{if(Keyboard.Focus(inspectorReturnFocus)==null)search.Focus();}catch{search.Focus();}inspectorReturnFocus=null;}
  void ConfigureTaskTitle(Border title,Todo task){title.Focusable=true;System.Windows.Automation.AutomationProperties.SetName(title,task.title+"，查看详情");title.KeyDown+=(s,e)=>{if(e.Key==Key.Enter||e.Key==Key.Space){e.Handled=true;InspectTask(task);}};}
  void ClearStatusFeedback(){completionFeedback=null;toastUndoId=null;if(completionTimer!=null)completionTimer.Stop();if(toastTimer!=null)toastTimer.Stop();if(stateToast!=null)stateToast.Visibility=Visibility.Collapsed;}
  static string ShortText(string text,int length){return text.Length<=length?text:text.Substring(0,length)+"…";}
  static string OverdueText(TimeSpan elapsed){if(elapsed.TotalHours<1)return "逾期 "+Math.Max(1,(int)Math.Floor(elapsed.TotalMinutes))+" 分钟";if(elapsed.TotalDays<1)return "逾期 "+Math.Max(1,(int)Math.Floor(elapsed.TotalHours))+" 小时";return "逾期 "+Math.Max(1,(int)Math.Floor(elapsed.TotalDays))+" 天";}
 }
}
