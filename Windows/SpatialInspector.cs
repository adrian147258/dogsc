using System;
using System.Windows.Controls;

namespace DogSC.Replica {
    public partial class Studio {
        void CropInspector(Appearance a){
            Section("裁切原始画面");
            Percent("左侧",0,.98,a.Left,v=>{a.Left=v;a.Right=Math.Min(a.Right,.98-v);});
            Percent("右侧",0,.98,a.Right,v=>{a.Right=v;a.Left=Math.Min(a.Left,.98-v);});
            Percent("顶部",0,.98,a.Top,v=>{a.Top=v;a.Bottom=Math.Min(a.Bottom,.98-v);});
            Percent("底部",0,.98,a.Bottom,v=>{a.Bottom=v;a.Top=Math.Min(a.Top,.98-v);});
            inspector.Children.Add(UI.Button("恢复完整画面",()=>{
                Checkpoint();a.Left=a.Top=a.Right=a.Bottom=0;Changed();BuildInspector();
            }));
        }

        void FocusInspector(SpatialFocus focus,Action<SpatialFocus> set,bool linear){
            Section("聚焦虚化");
            Toggle("启用聚焦",focus!=null,enabled=>{
                set(!enabled?null:linear?new SpatialFocus{Linear=true,Target="fixed",Size=.32,Dimming=0}:new SpatialFocus());
                BuildInspector();
            });
            if(focus==null)return;
            Buttons(new[]{"径向","线性"},focus.Linear?"线性":"径向",v=>{
                Checkpoint();focus.Linear=v=="线性";Changed();BuildInspector();
            });
            Choices("焦点",focus.Target,new[]{new[]{"跟随运镜","animation"},new[]{"跟随光标","pointer"},new[]{"固定位置","fixed"}},v=>focus.Target=v);
            if(focus.Target=="fixed")PositionPad(focus.X,focus.Y,(x,y)=>{focus.X=x;focus.Y=y;});
            if(focus.Linear)Slider("方向",0,360,focus.Angle,"°",v=>focus.Angle=v);
            Percent("清晰范围",.1,1,focus.Size,v=>focus.Size=v);
            Percent("虚化强度",0,1,focus.Blur,v=>focus.Blur=v);
            Percent("边缘柔和度",0,1,focus.Softness,v=>focus.Softness=v);
            Percent("外围暗度",0,1,focus.Dimming,v=>focus.Dimming=v);
        }
    }
}
