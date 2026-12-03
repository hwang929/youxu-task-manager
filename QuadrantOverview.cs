using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
namespace TaskSprite {public partial class Companion {
 int selectedQuadrant=-1;
 static string[] QuadrantNames={"重要且紧急","重要不紧急","紧急不重要","其他事项"};
 static bool InQuadrant(Todo t,int index){return (t.priority=="高")== (index<2)&&Urgent(t)==(index%2==0);}
 void RenderQuadrantOverview(List<Todo> list){matrixModeButton.ToolTip="重要：高优先级；紧急：两天内截止或已逾期。";if(selectedQuadrant>=0){var items=PriorityOrder(list.Where(t=>InQuadrant(t,selectedQuadrant)));renderedTaskIds=items.Select(t=>t.id).ToList();var header=new DockPanel{Margin=new Thickness(0,0,0,16)};var back=Btn("‹ 返回四象限",()=>{selectedQuadrant=-1;RenderTasks();modernScroll.ScrollToTop();});back.Height=32;back.Margin=new Thickness(0,0,14,0);DockPanel.SetDock(back,Dock.Left);header.Children.Add(back);var title=Text(QuadrantNames[selectedQuadrant]+"  ·  "+items.Count,16,Ink);title.FontWeight=FontWeights.SemiBold;title.VerticalAlignment=VerticalAlignment.Center;header.Children.Add(title);taskList.Children.Add(header);if(items.Count==0){var empty=Text("这个象限暂时没有任务",14,Muted);empty.Margin=new Thickness(0,30,0,0);taskList.Children.Add(empty);}else RenderCardGrid(taskList,items);return;}
  var grid=new Grid();for(int i=0;i<2;i++){grid.ColumnDefinitions.Add(new ColumnDefinition());grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});}for(int i=0;i<4;i++){int quadrant=i;var body=new StackPanel();var title=Text(QuadrantNames[i],16,Ink);title.FontWeight=FontWeights.SemiBold;body.Children.Add(title);var count=Text(list.Count(t=>InQuadrant(t,i)).ToString(),38,Ink);count.FontWeight=FontWeights.SemiBold;count.Margin=new Thickness(0,16,0,10);body.Children.Add(count);body.Children.Add(Text("查看任务  ›",12,Muted));var tile=Btn("",()=>{selectedQuadrant=quadrant;RenderTasks();modernScroll.ScrollToTop();});tile.Content=body;tile.HorizontalContentAlignment=HorizontalAlignment.Stretch;tile.Background=B(Pastels[i]);tile.BorderBrush=B("#E8E2EE");tile.Padding=new Thickness(22);tile.MinHeight=174;tile.Margin=new Thickness(i%2==0?0:8,0,i%2==0?8:0,16);tile.ToolTip="查看"+QuadrantNames[i]+"的任务";System.Windows.Automation.AutomationProperties.SetName(tile,QuadrantNames[i]);Grid.SetRow(tile,i/2);Grid.SetColumn(tile,i%2);grid.Children.Add(tile);}taskList.Children.Add(grid);
 }
}}
