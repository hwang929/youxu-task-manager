using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
namespace TaskSprite {public partial class Companion {
 IEnumerable<DependencyObject> Controls(DependencyObject root){yield return root;var panel=root as Panel;if(panel!=null)foreach(UIElement child in panel.Children)foreach(var item in Controls(child))yield return item;var decorator=root as Decorator;if(decorator!=null&&decorator.Child!=null)foreach(var item in Controls(decorator.Child))yield return item;var content=root as ContentControl;if(content!=null&&content.Content is DependencyObject)foreach(var item in Controls((DependencyObject)content.Content))yield return item;}
 void CheckSubtasks(string root){if(!File.Exists(Path.Combine(root,"preview.fixture")))throw new Exception("Requires isolated data");var report=new List<string>();Action<bool,string> check=(ok,msg)=>{if(!ok)throw new Exception(msg);report.Add("PASS "+msg);};
  var editor=new SubtaskEditor(new List<PlanStep>{new PlanStep{title="旧完成步骤",done=true},new PlanStep{title="旧未完成步骤",done=false}});
  check(editor.Read()[0].status=="已完成"&&editor.Read()[1].status=="待办","legacy checkbox values map to subtask states");
  var combos=Controls(editor.View).OfType<ComboBox>().ToList();combos[1].SelectedItem="等待中";check(editor.Read()[1].status=="等待中"&&!editor.Read()[1].done,"each subtask has independent waiting state");
  combos[1].SelectedItem="进行中";check(editor.Read()[1].status=="进行中","subtask can be in progress");
  string snapshot=editor.Snapshot();var restored=new SubtaskEditor(null);restored.Restore(snapshot);check(restored.Read()[1].status=="进行中"&&restored.Read()[0].done,"draft snapshot preserves titles and independent states");
  restored.Restore("[x] 完成步骤\n[ ] 后续步骤");check(restored.Read().Count==2&&restored.Read()[0].done&&!restored.Read()[1].done,"legacy multiline drafts restore without loss");
  var plus=Controls(restored.View).OfType<Button>().First(b=>Convert.ToString(b.Content)=="＋ 添加子任务");plus.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(restored.Read().Count==2,"empty newly added row does not create blank tasks");var fields=Controls(restored.View).OfType<TextBox>().ToList();fields.Last().Text="新步骤";check(restored.Read().Count==3,"adding a named row creates a separate subtask");
  var remove=Controls(restored.View).OfType<Button>().First(b=>Convert.ToString(b.Content)=="×");remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));check(restored.Read().Count==2&&restored.Read()[0].title=="后续步骤","row removal preserves the remaining order and data");
  var task=tasks.First(t=>t.steps!=null&&t.steps.Count>0);InspectTask(task);var state=Controls(inspectorContent).OfType<ComboBox>().First();state.SelectedItem="等待中";var saved=Store.Load().tasks.First(t=>t.id==task.id);check(saved.steps[0].status=="等待中"&&!saved.steps[0].done,"inspector state dropdown saves and updates completion progress");
  EditTask(tasks.First(t=>t.id==task.id));var all=Controls((DependencyObject)offlineDialog.Content).ToList();var name=all.OfType<TextBox>().First(t=>AutomationProperties.GetName(t)=="子任务名称");name.Text="编辑后的步骤";var states=all.OfType<ComboBox>().Where(c=>AutomationProperties.GetName(c)=="子任务状态").ToList();states[0].SelectedItem="进行中";var save=all.OfType<Button>().First(b=>Convert.ToString(b.Content)=="保存修改");save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));saved=Store.Load().tasks.First(t=>t.id==task.id);check(saved.steps[0].title=="编辑后的步骤"&&saved.steps[0].status=="进行中","parent editor saves row names and states through normal save action");check(saved.steps.Count==task.steps.Count&&saved.steps[1].title==task.steps[1].title,"saving subtask edits preserves unrelated steps");
  SelectView("今天");check(planPickButton.Visibility==Visibility.Collapsed,"today header has no redundant add-to-today action");
  File.WriteAllLines(Path.Combine(root,"subtask-checks.txt"),report);
 }
}}
