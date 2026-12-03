using System;
using System.Windows;
using System.Windows.Controls;
namespace TaskSprite {public partial class Companion {
 Border allTaskScope;
 ComboBox scopeControl;
 void BuildAllTaskScope(Grid header){allTaskScope=new Border{Background=B("#EEEBF4"),CornerRadius=new CornerRadius(8),Padding=new Thickness(3),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,6,0,0),Visibility=Visibility.Collapsed};Grid.SetRow(allTaskScope,1);header.Children.Add(allTaskScope);}
 void PaintAllTaskScope(){if(allTaskScope.Parent is Grid){((Grid)allTaskScope.Parent).Children.Remove(allTaskScope);var tools=(DockPanel)managementToolbar.Child;DockPanel.SetDock(allTaskScope,Dock.Left);allTaskScope.Margin=new Thickness(0,0,12,0);tools.Children.Insert(1,allTaskScope);}allTaskScope.Visibility=filter=="全部任务"?Visibility.Visible:Visibility.Collapsed;allTaskScope.Background=System.Windows.Media.Brushes.Transparent;allTaskScope.Padding=new Thickness(0);allTaskScope.Margin=new Thickness(0,0,10,0);if(scopeControl==null){var combo=scopeControl=new ComboBox{ItemsSource=new[]{"全部","个人","工作"},SelectedItem=categoryFilter,Width=88,Height=32,FontSize=12,IsEditable=true,IsReadOnly=true};StyleTime(combo);combo.ToolTip="任务范围";combo.SelectionChanged+=(o,e)=>{if(!rendering){categoryFilter=Convert.ToString(combo.SelectedItem);RenderTasks();modernScroll.ScrollToTop();}};allTaskScope.Child=combo;}scopeControl.SelectedItem=categoryFilter;}
}}
