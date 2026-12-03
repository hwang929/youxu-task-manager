using System;
using System.Windows;
using System.Windows.Controls;
namespace TaskSprite {public partial class Companion {
 WrapPanel archiveFilters;
 ComboBox archivePriorityControl,archivePeriodControl;
 string archivePriority="全部优先级",archivePeriod="全部时间";
 void BuildArchiveFilters(Panel parent){archiveFilters=new WrapPanel{Margin=new Thickness(0,0,0,14),Visibility=Visibility.Collapsed};parent.Children.Add(archiveFilters);var priority=archivePriorityControl=ModernSelect(archiveFilters,"优先级",new[]{"全部优先级","高优先级","中优先级","低优先级"},archivePriority,128);priority.SelectionChanged+=(o,e)=>{if(rendering)return;archivePriority=Convert.ToString(priority.SelectedItem);RenderTasks();};var period=archivePeriodControl=ModernSelect(archiveFilters,"完成时间",new[]{"全部时间","今天","本周","本月"},archivePeriod,128);period.SelectionChanged+=(o,e)=>{if(rendering)return;archivePeriod=Convert.ToString(period.SelectedItem);RenderTasks();};}
 bool ArchiveMatch(Todo t){if(archivePriority!="全部优先级"&&t.priority+"优先级"!=archivePriority)return false;if(archivePeriod=="全部时间")return true;var completed=CompletionTime(t);if(!completed.HasValue)return false;var date=completed.Value.Date;return archivePeriod=="今天"?date==Store.Now.Date:archivePeriod=="本周"?date>=WeekStart()&&date<WeekStart().AddDays(7):date.Year==Store.Now.Year&&date.Month==Store.Now.Month;}
 void PolishArchive(){bool archive=filter=="已完成";archiveFilters.Visibility=archive?Visibility.Visible:Visibility.Collapsed;if(archive){managementToolbar.Visibility=Visibility.Collapsed;filterPanel.Visibility=Visibility.Collapsed;activeFiltersBar.Visibility=Visibility.Collapsed;}}
}}
