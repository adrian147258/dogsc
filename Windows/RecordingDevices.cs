using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;
using DogSC.Windows;

namespace DogSC.Replica {
    public partial class RecorderWindow {
        Button cameraButton,soundButton;
        string cameraDevice;
        bool recordSystem;

        static Task<string[]> ListDevices(string kind) {
            return Task.Run(()=>{
                using(var process=Media.Start("ffmpeg","-hide_banner -list_devices true -f dshow -i dummy",false)){
                    var lines=process.StandardError.ReadToEnd().Split('\n');
                    process.WaitForExit();
                    var result=new List<string>();
                    foreach(string line in lines){
                        if(!line.Contains("("+kind+")"))continue;
                        int begin=line.IndexOf('"'),end=line.LastIndexOf('"');
                        if(begin>=0&&end>begin)result.Add(line.Substring(begin+1,end-begin-1));
                    }
                    return result.Distinct().ToArray();
                }
            });
        }
        async void ChooseInput(bool camera) {
            var button=camera?cameraButton:mic;
            string label=camera?"摄像头":"麦克风";
            state.Text="正在查找"+label+"…";
            try {
                var names=await ListDevices(camera?"video":"audio");
                if(!IsVisible||IsRecording||!button.IsEnabled)return;
                var menu=UI.PopupMenu(this,button);
                foreach(string name in new string[]{null}.Concat(names)){
                    var item=new MenuItem {Header=name??"关闭"+label,IsCheckable=true,IsChecked=(camera?cameraDevice:microphone)==name};
                    item.Click+=(s,e)=>{
                        if(IsRecording)return;
                        if(camera)cameraDevice=name;else microphone=name;
                        UI.Orb(button,camera?"camera":"mic",name!=null);
                        button.ToolTip=name??label+"已关闭";
                        state.Text=name==null?label+"已关闭":label+"已开启";
                    };
                    menu.Items.Add(item);
                }
                state.Text=names.Length==0?"未找到可用的 DirectShow "+label:"请选择"+label;
                menu.IsOpen=true;
            }catch(Exception ex){state.Text=ex.Message;}
        }

        async void LoadDeviceSources() {
            state.Text="正在查找视频设备…";
            try{
                var devices=await ListDevices("video");
                if(mode!="设备"||IsRecording||!IsVisible)return;
                sources.Items.Clear();
                foreach(var name in devices)sources.Items.Add(name);
                if(devices.Length>0)sources.SelectedIndex=0;
                state.Text=devices.Length==0?"未找到 DirectShow 视频设备":"单录摄像头 · 备忘录的阅读模式可滚动提词";
            }catch(Exception ex){state.Text=ex.Message;}
        }

        void SetupDevices(){
            mic=DeviceButton("mic","麦克风 · 点击选择设备",()=>ChooseInput(false));
            cameraButton=DeviceButton("camera","摄像头 · 同步录制独立画中画",()=>ChooseInput(true));
            soundButton=DeviceButton("sound","系统声音已关闭 · 点击录制默认播放设备的全部声音",()=>{
                recordSystem=!recordSystem;
                UI.Orb(soundButton,"sound",recordSystem);
                soundButton.ToolTip=recordSystem?"系统声音已开启 · 点击关闭":"系统声音已关闭 · 点击开启";
                state.Text=recordSystem?"将录制默认播放设备的全部声音":"系统声音已关闭";
            });
        }
        Button DeviceButton(string icon,string hint,Action click){
            var button=UI.Button("",click);
            UI.MenuKeyboardEntry(button);
            button.Style=(System.Windows.Style)FindResource("OrbButton");
            button.Margin=new System.Windows.Thickness(5,0,5,0);
            UI.Orb(button,icon,false);button.ToolTip=hint;
            options.Children.Add(button);return button;
        }
    }
}
