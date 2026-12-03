using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace TaskSprite {public partial class Companion {
 static string StepState(PlanStep step){return new[]{"待办","进行中","等待中","已完成"}.Contains(step.status)?step.status:step.done?"已完成":"待办";}
 class StepRow {public string id;public TextBox title;public ComboBox state;public Grid view;}
 class SubtaskEditor {
  public StackPanel View=new StackPanel();List<StepRow> rows=new List<StepRow>();StackPanel list=new StackPanel();
  public SubtaskEditor(List<PlanStep> steps){View.Children.Add(list);var add=Btn("＋ 添加子任务",()=>Add(new PlanStep{title="",status="待办"}));add.Foreground=Blue;add.Background=Brushes.White;add.Height=32;add.Padding=new Thickness(10,0,10,0);add.HorizontalAlignment=HorizontalAlignment.Left;add.Margin=new Thickness(0,5,0,0);View.Children.Add(add);foreach(var step in steps??new List<PlanStep>())Add(step);}
  void Add(PlanStep step){var row=new StepRow{id=string.IsNullOrEmpty(step.id)?Guid.NewGuid().ToString("N"):step.id};row.view=new Grid{Margin=new Thickness(0,0,0,8)};row.view.ColumnDefinitions.Add(new ColumnDefinition());row.view.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(108)});row.view.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(34)});
   row.title=new TextBox{Text=step.title??"",Height=32,Padding=new Thickness(9,5,9,5),FontSize=12,MaxLength=300,BorderBrush=B("#E1DBEA"),Background=Brushes.White,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)};System.Windows.Automation.AutomationProperties.SetName(row.title,"子任务名称");row.view.Children.Add(row.title);
   row.state=new ComboBox{ItemsSource=new[]{"待办","进行中","等待中","已完成"},SelectedItem=StepState(step),Height=32,Margin=new Thickness(0,0,8,0)};StyleTime(row.state);System.Windows.Automation.AutomationProperties.SetName(row.state,"子任务状态");Grid.SetColumn(row.state,1);row.view.Children.Add(row.state);
   var remove=Btn("×",()=>{rows.Remove(row);list.Children.Remove(row.view);});remove.Width=32;remove.Height=32;remove.Padding=new Thickness(0);remove.Margin=new Thickness(0);remove.ToolTip="移除此子任务";Grid.SetColumn(remove,2);row.view.Children.Add(remove);rows.Add(row);list.Children.Add(row.view);
  }
  public List<PlanStep> Read(){return rows.Where(r=>!string.IsNullOrWhiteSpace(r.title.Text)).Select(r=>new PlanStep{id=r.id,title=r.title.Text.Trim(),status=Convert.ToString(r.state.SelectedItem),done=Convert.ToString(r.state.SelectedItem)=="已完成"}).ToList();}
  public string Snapshot(){return Features.Json(Read());}
  public void Restore(string saved){List<PlanStep> steps;if(string.IsNullOrWhiteSpace(saved))steps=new List<PlanStep>();else if(saved.TrimStart().StartsWith("[{")||saved.Trim()=="[]")steps=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<List<PlanStep>>(saved);else steps=saved.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Trim()).Where(s=>s.Length>0).Select(s=>new PlanStep{title=s.StartsWith("[x]",StringComparison.OrdinalIgnoreCase)||s.StartsWith("[ ]")?s.Substring(3).Trim():s,done=s.StartsWith("[x]",StringComparison.OrdinalIgnoreCase)}).ToList();rows.Clear();list.Children.Clear();foreach(var step in steps)Add(step);}
 }
 void InspectorSteps(Todo task){if(task.steps==null||task.steps.Count==0)return;InspectorStepHeader(task);for(int i=0;i<task.steps.Count;i++){int index=i;var step=task.steps[i];var row=new Grid{Margin=new Thickness(0,10,0,0)};row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(98)});var title=Text(step.title,12,Ink);title.VerticalAlignment=VerticalAlignment.Center;title.Margin=new Thickness(0,0,10,0);row.Children.Add(title);var state=new ComboBox{ItemsSource=new[]{"待办","进行中","等待中","已完成"},SelectedItem=StepState(step),Height=32};StyleTime(state);state.SelectionChanged+=(s,e)=>{string value=Convert.ToString(state.SelectedItem);Change(d=>{var t=d.tasks.First(x=>x.id==task.id);if(t.steps==null||index>=t.steps.Count||t.steps[index].title!=step.title)throw new Exception("子任务已被修改，请刷新后重试。");t.steps[index].status=value;t.steps[index].done=value=="已完成";t.updatedAt=Store.Stamp;});};Grid.SetColumn(state,1);row.Children.Add(state);inspectorContent.Children.Add(row);}}
}}
