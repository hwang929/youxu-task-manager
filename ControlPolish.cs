using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace TaskSprite {public partial class Companion {
 void PaintCompletedSwitch(){var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};var label=Text("显示已完成",12,Muted);label.VerticalAlignment=VerticalAlignment.Center;label.Margin=new Thickness(0,0,8,0);row.Children.Add(label);var track=new Grid{Width=32,Height=18};track.Children.Add(new Border{Background=B(ShowingCompleted()?"#A18BBF":"#D7D5DE"),CornerRadius=new CornerRadius(9)});track.Children.Add(new Ellipse{Fill=Brushes.White,Width=14,Height=14,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=ShowingCompleted()?HorizontalAlignment.Right:HorizontalAlignment.Left,Margin=new Thickness(2)});row.Children.Add(track);completedToggle.Content=row;System.Windows.Automation.AutomationProperties.SetName(completedToggle,"显示已完成");System.Windows.Automation.AutomationProperties.SetItemStatus(completedToggle,ShowingCompleted()?"开启":"关闭");}
}}
