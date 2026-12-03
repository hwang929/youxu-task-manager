using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
namespace TaskSprite {
 public class CompletionRecord {
  public string id,taskId,at,title,category,project,repeat,dueAt,reminderAt,plannedFor;
  public int reminderEvery;public string reminderUnit;
 }
 public static partial class Store {
  public static void AddCompletion(Todo t){if(t.completionHistory==null)t.completionHistory=new List<CompletionRecord>();t.completionHistory.Add(new CompletionRecord{id=Guid.NewGuid().ToString("N"),taskId=t.id,at=Stamp,title=t.title,category=t.category,project=t.project,repeat=t.repeat,dueAt=t.dueAt,reminderAt=t.reminderAt,plannedFor=t.plannedFor,reminderEvery=t.reminderEvery,reminderUnit=t.reminderUnit});}
  static void RecordStatusCompletions(TaskData before,TaskData after){foreach(var t in after.tasks){var old=before.tasks.FirstOrDefault(x=>x.id==t.id);if(old!=null&&Active(old)&&t.status=="已完成"&&(t.completionHistory==null?0:t.completionHistory.Count)==(old.completionHistory==null?0:old.completionHistory.Count))AddCompletion(t);}}
 }
 public partial class Companion {
  static string PreviewSchedule(Todo t){var time=Store.Parse(t.reminderAt);return (time.HasValue?"设置时间 "+time.Value.ToString("MM-dd HH:mm"):"测试即时提醒")+(t.reminderEvery>0?" · 每隔 "+t.reminderEvery+" "+t.reminderUnit:" · 仅一次");}
  void TestReminders(){ShowReminder(new List<Todo>{new Todo{title="测试提醒 · 个人任务",category="个人",reminderAt=Store.Format(Store.Now.AddMinutes(10))},new Todo{title="测试提醒 · 周期任务",category="工作",reminderAt=Store.Format(Store.Now.AddDays(3)),reminderEvery=3,reminderUnit="天"},new Todo{title="测试提醒 · 待跟进事项",category="工作"}},true);}
  void CompletionHistory(string taskId=null){
   StackPanel p;var w=SmallDialog("完成记录",620,650,out p);var filters=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,12)};p.Children.Add(filters);
   var category=new ComboBox{ItemsSource=new[]{"全部","个人","工作"},SelectedIndex=0,IsEditable=true,IsReadOnly=true,Width=110,Height=35,Margin=new Thickness(0,0,10,0)};StyleTime(category);filters.Children.Add(category);
   var period=new ComboBox{ItemsSource=new[]{"全部时间","最近 7 天","最近 30 天"},SelectedIndex=0,IsEditable=true,IsReadOnly=true,Width=135,Height=35};StyleTime(period);filters.Children.Add(period);
   var summary=Text("",12,Muted);summary.Margin=new Thickness(0,0,0,10);p.Children.Add(summary);var list=new StackPanel();p.Children.Add(list);
   Action render=()=>{try{var all=Store.Load().tasks.Where(t=>taskId==null||t.id==taskId).SelectMany(t=>t.completionHistory??new List<CompletionRecord>()).Where(x=>x!=null).ToList();string selected=Convert.ToString(category.SelectedItem);int days=period.SelectedIndex==1?7:period.SelectedIndex==2?30:0;var visible=all.Where(x=>(selected=="全部"||x.category==selected)&&(days==0||(Store.Parse(x.at)??DateTime.MinValue).Date>=Store.Now.Date.AddDays(1-days))).OrderByDescending(x=>x.at).ToList();summary.Text=visible.Count+" 次完成"+(visible.Count>200?" · 展示最近 200 条，其他记录仍保留":"");list.Children.Clear();if(visible.Count==0){list.Children.Add(Text("暂无记录 · 更新后完成的任务会保存在这里",13,Muted));return;}foreach(var item in visible.Take(200)){var card=FormCard(list);var title=Text(item.title,15,Ink);title.FontWeight=FontWeights.SemiBold;title.Margin=new Thickness(0,10,0,8);card.Children.Add(title);card.Children.Add(Text((Store.Parse(item.at)??Store.Now).ToString("yyyy-MM-dd HH:mm")+" · "+item.category,12,Muted));string detail=(item.repeat=="每天"||item.repeat=="每周"?item.repeat+"任务":"任务")+(item.plannedFor==null?"":" · 计划 "+item.plannedFor);var due=Store.Parse(item.dueAt);if(due.HasValue)detail+=" · 本轮截止 "+due.Value.ToString("MM-dd HH:mm");var meta=Text(detail,11,Muted);meta.Margin=new Thickness(0,8,0,0);card.Children.Add(meta);}}catch(Exception ex){summary.Text="读取失败："+ex.Message;}};
   category.SelectionChanged+=(s,e)=>render();period.SelectionChanged+=(s,e)=>render();render();PresentDialog(w);
  }
 }
}
