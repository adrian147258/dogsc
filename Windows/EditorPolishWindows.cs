using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Input;
using System.Collections.Generic;

namespace DogSC.Replica {
 public partial class ExportWindow {
  readonly ExportSettings settings = new ExportSettings();
  readonly List<UIElement> videoSettings = new List<UIElement>();
  UniformGrid kindChoices;
  TextBlock extensionLabel;
  TextBlock[] summaryLabels;
  TextBlock[] exportValues;string generatedName;TextBlock folderLabel;
  void InitializeExportSurface(Studio studio,EditDocument document,ImageSource preview){
   doc=EditDocument.Deserialize(document.Serialize());outputFps=doc.FrameRate<45?30:doc.FrameRate<75?60:90;Owner=studio.Window;Title="导出作品";Width=840;Height=634;WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;FontFamily=Owner.FontFamily;FontSize=12;Resources=Owner.Resources;Foreground=(Brush)FindResource("Ink");UI.Chrome(this);SetResourceReference(BackgroundProperty,"Panel");
   var surface=new Border {CornerRadius=new CornerRadius(20),BorderThickness=new Thickness(.7)};UI.Role(surface,Border.BackgroundProperty,"Panel");UI.Role(surface,Border.BorderBrushProperty,"Line");Content=surface;var root=new Grid();surface.Child=root;root.RowDefinitions.Add(new RowDefinition {Height=new GridLength(90)});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition {Height=new GridLength(86)});
   var header=new Grid {Margin=new Thickness(28,0,28,0)};header.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});header.ColumnDefinitions.Add(new ColumnDefinition());header.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});root.Children.Add(header);var symbol=UI.Icon("export",25);symbol.VerticalAlignment=VerticalAlignment.Center;header.Children.Add(symbol);var titles=new StackPanel {VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(14,0,0,0)};Grid.SetColumn(titles,1);header.Children.Add(titles);var title=UI.Text("导出作品",22);title.FontWeight=FontWeights.SemiBold;titles.Children.Add(title);var sub=UI.Text(doc.Name,12,"#858A8E");sub.TextWrapping=TextWrapping.NoWrap;sub.TextTrimming=TextTrimming.CharacterEllipsis;sub.Margin=new Thickness(0,5,0,0);titles.Children.Add(sub);var dismiss=UI.Button("",Close);dismiss.Content=UI.Icon("close",17);dismiss.Width=dismiss.Height=32;dismiss.Padding=new Thickness(7);dismiss.VerticalAlignment=VerticalAlignment.Center;UI.Role(dismiss,Control.BackgroundProperty,"Well");Grid.SetColumn(dismiss,2);header.Children.Add(dismiss);header.MouseLeftButtonDown+=(s,e)=>{if(e.Source is Grid||e.Source is TextBlock)try{DragMove();}catch{}};
   var bodyFrame=new Border {BorderThickness=new Thickness(0,.7,0,.7)};UI.Role(bodyFrame,Border.BorderBrushProperty,"Line");Grid.SetRow(bodyFrame,1);root.Children.Add(bodyFrame);var body=new Grid {Margin=new Thickness(28)};bodyFrame.Child=body;body.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(376)});body.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(49)});body.ColumnDefinitions.Add(new ColumnDefinition());var divider=new Border {Width=.7,HorizontalAlignment=HorizontalAlignment.Center};UI.Role(divider,Border.BackgroundProperty,"Line");Grid.SetColumn(divider,1);body.Children.Add(divider);
   panel=new StackPanel();var settingsScroll=new ScrollViewer {Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};settingsScroll.SetResourceReference(StyleProperty,"SlimScrollViewer");body.Children.Add(settingsScroll);panel.Children.Add(UI.Text("文件名",12,"#858A8E"));var nameRow=new Grid();nameRow.ColumnDefinitions.Add(new ColumnDefinition());nameRow.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(70)});var nameCard=new Border {CornerRadius=new CornerRadius(12),Height=44,BorderThickness=new Thickness(.7),Child=nameRow};UI.Role(nameCard,Border.BackgroundProperty,"Surface");UI.Role(nameCard,Border.BorderBrushProperty,"Line");panel.Children.Add(nameCard);generatedName=doc.Name+"-"+outputFps+"fps";fileName=new TextBox {Text=generatedName,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(11,3,11,3),FontSize=13};nameRow.Children.Add(fileName);var extension=new Border {CornerRadius=new CornerRadius(15),Margin=new Thickness(6,0,9,0),Height=28,Child=UI.Text(".mp4",12,"#858A8E")};UI.Role(extension,Border.BackgroundProperty,"Well");((TextBlock)extension.Child).HorizontalAlignment=HorizontalAlignment.Center;((TextBlock)extension.Child).VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(extension,1);nameRow.Children.Add(extension);extensionLabel=(TextBlock)extension.Child;
   outputFolder=Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);if(!Directory.Exists(outputFolder))outputFolder=Path.GetDirectoryName(doc.Source);var location=UI.Button("",()=>{using(var picker=new System.Windows.Forms.FolderBrowserDialog()){picker.SelectedPath=outputFolder;if(picker.ShowDialog(new FormsWindowOwner(this))==System.Windows.Forms.DialogResult.OK){outputFolder=picker.SelectedPath;folderLabel.Text=outputFolder;folderLabel.ToolTip=outputFolder;}}});location.Style=(Style)FindResource("PlainButton");location.Margin=new Thickness(0,4,0,20);location.Height=36;location.HorizontalContentAlignment=HorizontalAlignment.Stretch;var pathRow=new Grid();pathRow.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(25)});pathRow.ColumnDefinitions.Add(new ColumnDefinition());pathRow.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(16)});pathRow.Children.Add(UI.Icon("folder",16));folderLabel=UI.Text(outputFolder,12,"#858A8E");folderLabel.TextWrapping=TextWrapping.NoWrap;folderLabel.TextTrimming=TextTrimming.CharacterEllipsis;folderLabel.ToolTip=outputFolder;Grid.SetColumn(folderLabel,1);pathRow.Children.Add(folderLabel);var arrow=UI.Icon("right",12);Grid.SetColumn(arrow,2);pathRow.Children.Add(arrow);location.Content=pathRow;panel.Children.Add(location);
   ExportHeading("导出内容");
   kindChoices=new UniformGrid {Columns=2,Margin=new Thickness(0,10,0,23)};
   var video=ExportChoice("视频成片",()=>SelectOutput(false));
   video.Margin=new Thickness(0,0,5,0);
   var audioOnly=ExportChoice("仅音频",()=>SelectOutput(true));
   audioOnly.Margin=new Thickness(5,0,0,0);
   audioOnly.IsEnabled=doc.Audio;
   if(!doc.Audio){audioOnly.ToolTip="素材没有可导出的音轨";ToolTipService.SetShowOnDisabled(audioOnly,true);}
   kindChoices.Children.Add(video);kindChoices.Children.Add(audioOnly);
   panel.Children.Add(kindChoices);bump(kindChoices,"视频成片");
   int firstVideoSetting=panel.Children.Count;
   ExportHeading("分辨率");var resolutions=new UniformGrid {Columns=5,Margin=new Thickness(0,10,0,23)};foreach(string text in new[]{"原始","720p","1080p","1440p","4K"}){string choice=text;var b=ExportChoice(text,()=>{outputHeight=choice=="原始"?Math.Min(doc.Width,doc.Height):choice=="4K"?2160:int.Parse(choice.TrimEnd('p'));bump(resolutions,choice);UpdateSummary();});b.Margin=new Thickness(0,0,6,0);resolutions.Children.Add(b);}panel.Children.Add(resolutions);bump(resolutions,"1080p");
   ExportHeading("帧率");var rates=new UniformGrid {Columns=3,Margin=new Thickness(0,10,0,0)};foreach(int rate in new[]{30,60,90}){int f=rate;var b=ExportChoice(rate+" FPS",()=>{outputFps=f;bump(rates,f+" FPS");if(fileName.Text==generatedName){generatedName=doc.Name+"-"+outputFps+"fps";fileName.Text=generatedName;}UpdateSummary();});b.Margin=new Thickness(0,0,6,0);rates.Children.Add(b);}panel.Children.Add(rates);bump(rates,outputFps+" FPS");
   var codecs=new UniformGrid {Columns=2,Margin=new Thickness(0,12,0,10)};
   foreach(var label in new[]{"H.264","HEVC"}){
    var b=ExportChoice(label,()=>{settings.Hevc=label=="HEVC";bump(codecs,label);UpdateSummary();});
    b.Margin=new Thickness(0,0,6,0);codecs.Children.Add(b);
   }
   panel.Children.Add(codecs);bump(codecs,"H.264");
   var qualities=new UniformGrid {Columns=3,Margin=new Thickness(0,0,0,12)};
   foreach(var label in new[]{"节省空间","高画质","最高画质"}){
    var b=ExportChoice(label,()=>{settings.Quality=label=="节省空间"?0:label=="高画质"?1:2;bump(qualities,label);UpdateSummary();});
    b.Margin=new Thickness(0,0,6,0);qualities.Children.Add(b);
   }
   panel.Children.Add(qualities);bump(qualities,"高画质");
   var hardware=new CheckBox {Content="优先使用硬件编码",ToolTip="试编码不可用时使用 CPU。不同编码器的画质和文件大小会有差异。"};
   hardware.Click+=(s,e)=>settings.Hardware=hardware.IsChecked==true;
   panel.Children.Add(hardware);
   videoSettings.AddRange(panel.Children.Cast<UIElement>().Skip(firstVideoSetting));
   summary=UI.Text("仅导出剪辑后的音轨，保留变速和音量设置。",12,"#858A8E");
   summary.Visibility=Visibility.Collapsed;panel.Children.Add(summary);
   var right=new StackPanel();Grid.SetColumn(right,2);body.Children.Add(right);right.Children.Add(UI.Text("当前画面",12,"#858A8E"));var previewCard=new Border {CornerRadius=new CornerRadius(16),BorderThickness=new Thickness(.7),Height=194,Margin=new Thickness(0,17,0,17),Padding=new Thickness(4),Child=new Image {Source=preview,Stretch=Stretch.Uniform}};UI.Role(previewCard,Border.BackgroundProperty,"Well");UI.Role(previewCard,Border.BorderBrushProperty,"Line");right.Children.Add(previewCard);exportValues=new TextBlock[4];summaryLabels=new TextBlock[4];string[] labels={"格式","分辨率","帧率","时长"};for(int i=0;i<labels.Length;i++){var row=new Grid {Height=28};row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});var caption=UI.Text(labels[i],12,"#858A8E");summaryLabels[i]=caption;caption.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(caption);var value=UI.Text("",12);value.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(value,1);row.Children.Add(value);exportValues[i]=value;right.Children.Add(row);}
   var footer=new Grid {Margin=new Thickness(28,16,28,16)};footer.ColumnDefinitions.Add(new ColumnDefinition());footer.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});Grid.SetRow(footer,2);root.Children.Add(footer);var info=new StackPanel {VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,18,0)};footer.Children.Add(info);status=UI.Text("",11,"#858A8E");status.TextWrapping=TextWrapping.NoWrap;status.TextTrimming=TextTrimming.CharacterEllipsis;info.Children.Add(status);progress=new ProgressBar {Height=5,Minimum=0,Maximum=100,Margin=new Thickness(0,8,0,0),Visibility=Visibility.Collapsed};info.Children.Add(progress);var buttons=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(buttons,1);footer.Children.Add(buttons);cancel=UI.Button("取消",CancelOrOpen);cancel.Style=(Style)FindResource("PlainButton");cancel.Margin=new Thickness(0,0,16,0);cancel.Padding=new Thickness(8);start=UI.Button("",BeginExport);start.Content=UI.IconLabel("export","开始导出视频",17);start.Style=(Style)FindResource("AccentButton");start.Padding=new Thickness(22,10,22,10);start.Height=42;buttons.Children.Add(cancel);buttons.Children.Add(start);start.IsDefault=true;PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){Close();e.Handled=true;}};Closing+=(s,e)=>{if(cancellation!=null){e.Cancel=true;closeAfterCancel=true;CancelOrOpen();}};Loaded+=(s,e)=>UI.ClampDialog(this);UpdateSummary();
  }
  void ExportHeading(string text){var label=UI.Text(text,13);label.FontWeight=FontWeights.Medium;panel.Children.Add(label);}
  Button ExportChoice(string text,Action action){var b=UI.Button(text,action);b.Tag=text;b.Height=38;b.FontSize=12;b.Padding=new Thickness(3,6,3,6);return b;}
  void SelectExportChoice(Panel choices,string selected){foreach(Button b in choices.Children){bool active=(string)b.Tag==selected;b.Content=(string)b.Tag+(active?" ✓":"");UI.Role(b,Control.BackgroundProperty,active?"SelectedControl":"Well");UI.Role(b,Control.ForegroundProperty,active?"Ink":"Secondary");b.Effect=active?new DropShadowEffect {BlurRadius=5,ShadowDepth=1,Opacity=.04}:null;}}
  void SelectOutput(bool audioOnly){
   if(done||cancellation!=null||audioOnly&&!doc.Audio)return;
   settings.AudioOnly=audioOnly;
   bump(kindChoices,audioOnly?"仅音频":"视频成片");
   foreach(var element in videoSettings)element.Visibility=audioOnly?Visibility.Collapsed:Visibility.Visible;
   summary.Visibility=audioOnly?Visibility.Visible:Visibility.Collapsed;
   extensionLabel.Text=audioOnly?".m4a":".mp4";
   if(fileName.Text==generatedName){
    generatedName=doc.Name+(audioOnly?"-音频":"-"+outputFps+"fps");
    fileName.Text=generatedName;
   }
   start.Content=UI.IconLabel("export",audioOnly?"开始导出音频":"开始导出视频",17);
   UpdateSummary();
  }
  void UpdateExportSummary(){
   if(exportValues==null)return;
   bool audioOnly=settings.AudioOnly;
   var size=SceneLayout.OutputSize(doc,outputHeight-outputHeight%2);
   summaryLabels[1].Text=audioOnly?"编码":"分辨率";
   summaryLabels[2].Text=audioOnly?"音量":"帧率";
   exportValues[0].Text=audioOnly?"M4A":settings.Hevc?"MP4 · HEVC":"MP4 · H.264";
   exportValues[1].Text=audioOnly?"AAC":size[0]+" × "+size[1];
   exportValues[2].Text=audioOnly?doc.Style.Volume.ToString("P0"):outputFps+" fps";
   exportValues[3].Text=UI.Time(doc.Length);
   double bits=(doc.Audio?192000:0)+(audioOnly?0:size[0]*(double)size[1]*outputFps*new[]{.10,.16,.24}[settings.Quality]);
   if(cancellation==null&&!done)status.Text="预计大小 · 约 "+Math.Max(.1,bits*doc.Length/8000000).ToString("0.0",CultureInfo.InvariantCulture)+" MB";
  }
 }
 public partial class RecorderWindow {
  readonly Dictionary<string,Button> recordingModes=new Dictionary<string,Button>();
  void InitializeRecorderSurface(Studio host){
   studio=host;Owner=host.Window;Title="DogSC · 录制";Width=1020;Height=166;WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;ResizeMode=ResizeMode.NoResize;Topmost=true;ShowInTaskbar=true;FontFamily=Owner.FontFamily;FontSize=12;Resources=UI.LightSurfaceResources(Owner.Resources);Left=Math.Max(0,SystemParameters.WorkArea.Left+(SystemParameters.WorkArea.Width-Width)/2);Top=SystemParameters.WorkArea.Bottom-Height-36;
   UI.TextClarity(this,true);var layers=new Grid();Content=layers;var shadow=new Border {Background=Brushes.White,CornerRadius=new CornerRadius(26),Margin=new Thickness(7),IsHitTestVisible=false,Effect=new DropShadowEffect {BlurRadius=14,Opacity=.1,ShadowDepth=3}};layers.Children.Add(shadow);var card=new Border {Background=new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#FEFEFE"),(Color)ColorConverter.ConvertFromString("#F4F7F9"),90),CornerRadius=new CornerRadius(26),BorderBrush=UI.Brush("#E4E8EB"),BorderThickness=new Thickness(.7),Padding=new Thickness(20,14,20,14),Margin=new Thickness(7)};layers.Children.Add(card);var root=new Grid();card.Child=root;root.RowDefinitions.Add(new RowDefinition {Height=new GridLength(64)});root.RowDefinitions.Add(new RowDefinition {Height=new GridLength(12)});root.RowDefinitions.Add(new RowDefinition {Height=new GridLength(32)});var bar=new DockPanel();root.Children.Add(bar);
   var close=UI.Button("",Close);close.Style=(Style)FindResource("OrbButton");close.Width=close.Height=40;close.Content=UI.Icon("close",20);close.Margin=new Thickness(10,0,0,0);close.Foreground=UI.Brush("#384146");close.ToolTip="关闭录制浮条";DockPanel.SetDock(close,Dock.Right);bar.Children.Add(close);memoButton=UI.Button("",()=>{studio.Memo.Toggle(this);if(studio.Memo.Suspended)state.Text="停止录制后将恢复备忘录";});memoButton.Content=MemoWindow.MemoIcon(18);memoButton.Width=memoButton.Height=38;memoButton.Padding=new Thickness(0);memoButton.Margin=new Thickness(10,0,0,0);memoButton.ToolTip="打开备忘录";DockPanel.SetDock(memoButton,Dock.Right);bar.Children.Add(memoButton);studio.Memo.VisibilityChanged+=UpdateMemoButton;Closed+=(s,e)=>studio.Memo.VisibilityChanged-=UpdateMemoButton;
   start=UI.Button("",ToggleRecording);start.Content=UI.IconLabel("record","开始录制",12);start.Width=118;start.Height=40;start.Background=UI.Brush("#353A3D");start.Foreground=Brushes.White;start.Margin=new Thickness(14,0,0,0);DockPanel.SetDock(start,Dock.Right);bar.Children.Add(start);pauseButton=UI.Button("",TogglePause);pauseButton.Width=76;pauseButton.Height=40;pauseButton.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(pauseButton,Dock.Right);bar.Children.Add(pauseButton);UpdatePauseButton();options=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};bar.Children.Add(options);
   foreach(var choice in new[]{new[]{"显示器","monitor"},new[]{"窗口","window"},new[]{"区域","motion"},new[]{"设备","device"}}){string name=choice[0];var stack=new StackPanel {VerticalAlignment=VerticalAlignment.Center};var icon=UI.Icon(choice[1],26);icon.HorizontalAlignment=HorizontalAlignment.Center;stack.Children.Add(icon);var label=UI.Text(name,11,"#7C858B");label.HorizontalAlignment=HorizontalAlignment.Center;label.Margin=new Thickness(0,7,0,0);stack.Children.Add(label);var button=UI.Button("",()=>SelectMode(name));button.Content=stack;button.Width=64;button.Height=62;button.Padding=new Thickness(1);button.Background=Brushes.Transparent;button.BorderBrush=Brushes.Transparent;button.Foreground=UI.Brush("#7C858B");if(name=="设备"){button.IsEnabled=false;button.ToolTip="外接设备采集尚未移植";}recordingModes[name]=button;options.Children.Add(button);}
   options.Children.Add(RecordingDivider());mic=UI.Button("",Microphone);UI.MenuKeyboardEntry(mic);mic.Style=(Style)FindResource("OrbButton");mic.Margin=new Thickness(5,0,5,0);UI.Orb(mic,"mic",false);mic.ToolTip="麦克风 · 点击选择设备";options.Children.Add(mic);var camera=UI.Button("",()=>{});camera.Style=(Style)FindResource("OrbButton");camera.Margin=new Thickness(5,0,5,0);UI.Orb(camera,"camera",false);camera.IsEnabled=false;camera.ToolTip="摄像头采集尚未移植";options.Children.Add(camera);var system=UI.Button("",()=>{});system.Style=(Style)FindResource("OrbButton");system.Margin=new Thickness(5,0,5,0);UI.Orb(system,"sound",false);system.IsEnabled=false;system.ToolTip="系统声音采集尚未移植";options.Children.Add(system);options.Children.Add(RecordingDivider());
   Button folder=null;folder=UI.Button("",()=>{var menu=new ContextMenu {Resources=Resources,PlacementTarget=folder};var open=new MenuItem {Header="打开素材目录"};open.Click+=(s,e)=>System.Diagnostics.Process.Start("explorer.exe",DogSC.Windows.Media.Q(RecordFolder()));menu.Items.Add(open);var copy=new MenuItem {Header="复制目录路径"};copy.Click+=(s,e)=>Clipboard.SetText(RecordFolder());menu.Items.Add(copy);menu.IsOpen=true;});folder.Width=154;folder.Height=54;folder.Margin=new Thickness(5,0,0,0);var folderContent=new Grid();folderContent.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(33)});folderContent.ColumnDefinitions.Add(new ColumnDefinition());folderContent.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(13)});folderContent.Children.Add(UI.Icon("folder",25));var titles=new StackPanel();titles.Children.Add(new TextBlock {Text="保存到",FontSize=11,Foreground=UI.Brush("#7C858B")});titles.Children.Add(new TextBlock {Text="项目",FontSize=13,Foreground=UI.Brush("#303638"),FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,3,0,0)});Grid.SetColumn(titles,1);folderContent.Children.Add(titles);var arrow=UI.Icon("chevron",11);Grid.SetColumn(arrow,2);folderContent.Children.Add(arrow);folder.Content=folderContent;folder.ToolTip=RecordFolder();options.Children.Add(folder);
   var details=new Grid {Margin=new Thickness(4,0,4,0)};details.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(350)});details.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(138)});details.ColumnDefinitions.Add(new ColumnDefinition());Grid.SetRow(details,2);root.Children.Add(details);sources=new ComboBox {FontSize=11,Background=Brushes.White};details.Children.Add(sources);var rateRow=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(14,0,0,0)};Grid.SetColumn(rateRow,1);details.Children.Add(rateRow);var rateLabel=UI.Text("帧率",11,"#7C858B");rateLabel.VerticalAlignment=VerticalAlignment.Center;rateLabel.Margin=new Thickness(0,0,7,0);rateRow.Children.Add(rateLabel);frameRates=new ComboBox {Width=84,FontSize=11,ItemsSource=new[]{30,60,90},SelectedItem=PreferredRate(),Background=Brushes.White,ToolTip="录制目标帧率（FPS）"};rateRow.Children.Add(frameRates);state=UI.Text("停止录制后自动保存到项目",10,"#939DA3");state.TextWrapping=TextWrapping.NoWrap;state.TextTrimming=TextTrimming.CharacterEllipsis;state.VerticalAlignment=VerticalAlignment.Center;state.HorizontalAlignment=HorizontalAlignment.Right;Grid.SetColumn(state,2);details.Children.Add(state);AddRecordingCommands(details);frameRates.SelectionChanged+=(s,e)=>{if(!testingCapture)try{Directory.CreateDirectory(Path.GetDirectoryName(ratePreference));File.WriteAllText(ratePreference,CaptureRate.ToString(CultureInfo.InvariantCulture));}catch{state.Text="帧率已设置，但未能保存偏好";}};SelectMode("显示器");UpdateRecordingModes();UpdateMemoButton();timer.Interval=TimeSpan.FromMilliseconds(16);timer.Tick+=(s,e)=>Sample();Loaded+=(s,e)=>SetWindowDisplayAffinity(new WindowInteropHelper(this).Handle,0x11);card.MouseLeftButtonDown+=(s,e)=>{if(!UI.InteractiveSource(e.OriginalSource as DependencyObject))try{DragMove();}catch{}};Closing+=(s,e)=>{if(IsRecording){e.Cancel=true;state.Text="请先停止录制，素材写入后再关闭。";}};
  }
  Border RecordingDivider(){return new Border {Width=.7,Height=36,Background=UI.Brush("#E1E6E8"),Margin=new Thickness(10,0,10,0)};}
  void UpdateRecordingModes(){foreach(var item in recordingModes){item.Value.Background=item.Key==mode?UI.Brush("#EBF4EF"):Brushes.Transparent;item.Value.Foreground=UI.Brush(item.Key==mode?"#303D36":"#7C858B");}}
 }
}
