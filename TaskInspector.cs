using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
namespace TaskSprite {
 public partial class Companion {
  Grid inspectorLayout;
  ColumnDefinition inspectorColumn;
  Border inspectorHost;
  Border inspectorShade;
  StackPanel inspectorContent;
  string selectedTaskId;
  void BuildTaskInspector(Grid layout){inspectorLayout=layout;inspectorColumn=new ColumnDefinition{Width=new GridLength(0)};layout.ColumnDefinitions.Add(inspectorColumn);inspectorShade=new Border{Background=B("#18000000"),Visibility=Visibility.Collapsed};Grid.SetColumn(inspectorShade,1);Panel.SetZIndex(inspectorShade,4);inspectorShade.MouseLeftButtonUp+=(s,e)=>CloseTaskInspector();layout.Children.Add(inspectorShade);inspectorContent=new StackPanel{Margin=new Thickness(20,20,20,20)};var scroll=new ScrollViewer{Content=inspectorContent,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};inspectorHost=new Border{Child=scroll,Background=Brushes.White,BorderBrush=B("#E2E7F0"),BorderThickness=new Thickness(1,0,0,0),Visibility=Visibility.Collapsed};Grid.SetColumn(inspectorHost,2);layout.Children.Add(inspectorHost);board.SizeChanged+=(s,e)=>ArrangeTaskInspector();}
  void InspectTask(Todo task){if(selectedTaskId==null)inspectorReturnFocus=Keyboard.FocusedElement;selectedTaskId=task.id;RefreshTaskInspector();RenderTasks();if(!OfflineMode)inspectorHost.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));}
  void ArrangeTaskInspector(){if(inspectorHost==null)return;bool visible=selectedTaskId!=null;inspectorHost.Visibility=visible?Visibility.Visible:Visibility.Collapsed;double width=board.ActualWidth>0?board.ActualWidth:board.Width;bool dock=width>=1220;inspectorShade.Visibility=visible&&!dock?Visibility.Visible:Visibility.Collapsed;inspectorColumn.Width=new GridLength(visible&&dock?315:0);Grid.SetColumn(inspectorHost,dock?2:1);inspectorHost.Width=dock?double.NaN:325;inspectorHost.HorizontalAlignment=dock?HorizontalAlignment.Stretch:HorizontalAlignment.Right;Panel.SetZIndex(inspectorHost,dock?0:5);KeyboardNavigation.SetTabNavigation(inspectorHost,dock?KeyboardNavigationMode.Continue:KeyboardNavigationMode.Cycle);}
  void InspectorRule(){inspectorContent.Children.Add(new Border{Height=1,Background=B("#E7EBF2"),Margin=new Thickness(0,22,0,20)});}
  void InspectorText(string label,string value){var heading=Text(label,14,Ink);heading.FontWeight=FontWeights.SemiBold;heading.Margin=new Thickness(0,0,0,10);inspectorContent.Children.Add(heading);inspectorContent.Children.Add(Text(string.IsNullOrWhiteSpace(value)?"暂无内容":value,13,string.IsNullOrWhiteSpace(value)?Muted:Ink));}
  void RefreshTaskInspector(){if(inspectorContent==null)return;var task=tasks.FirstOrDefault(t=>t.id==selectedTaskId);if(task==null){selectedTaskId=null;inspectorFingerprint=null;inspectorContent.Children.Clear();ArrangeTaskInspector();return;}string fingerprint=Features.Json(task);if(inspectorFingerprint==fingerprint){ArrangeTaskInspector();return;}inspectorFingerprint=fingerprint;inspectorContent.Children.Clear();
   RenderRefinedInspector(task);
  }
 }
}
