using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
namespace TaskSprite {public partial class Companion {
 void CheckAllTaskScope(string root){if(!File.Exists(Path.Combine(root,"preview.fixture")))throw new Exception("Requires isolated fixture");var report=new List<string>();Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);report.Add("PASS "+label);};SelectView("全部任务");check(nav.Children.Count==4&&!ContainsText(nav,"空间"),"sidebar keeps only the four navigation destinations");((ComboBox)allTaskScope.Child).SelectedItem="工作";check(renderedTaskIds.Count>0&&renderedTaskIds.All(id=>tasks.First(t=>t.id==id).category=="工作"),"work switch filters the actual all-tasks results");((ComboBox)allTaskScope.Child).SelectedItem="个人";check(renderedTaskIds.Count>0&&renderedTaskIds.All(id=>tasks.First(t=>t.id==id).category=="个人"),"personal switch filters the actual all-tasks results");SelectView("今天");check(allTaskScope.Visibility==Visibility.Collapsed&&PlanMatch(tasks.First(t=>t.category=="工作")),"scope is local to all tasks and does not hide work from today");SelectView("已完成");check(summary.Visibility==Visibility.Collapsed,"archive header has no current-date subtitle");SelectView("全部任务");check(categoryFilter=="个人"&&allTaskScope.Visibility==Visibility.Visible,"all-tasks scope remains selected when returning");File.WriteAllLines(Path.Combine(root,"scope-checks.txt"),report);}
}}
