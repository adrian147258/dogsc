using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

namespace DogSC.Replica {
    public partial class MotionEvaluator {
        readonly Dictionary<MediaLane,CameraReader> layers=new Dictionary<MediaLane,CameraReader>();
        void CloseLayers(){foreach(var r in layers.Values)r.Dispose();layers.Clear();}
        internal void DrawLayers(Graphics g,double time,int w,int h){
            if(doc.Lanes.Count==0)return;
            foreach(var lane in doc.Lanes){
                if(!lane.Video)continue;
                CameraReader reader;
                if(lane.Hidden||time<lane.Start||time>=lane.Start+lane.Length){
                    if(layers.TryGetValue(lane,out reader)){reader.Dispose();layers.Remove(lane);}
                    continue;
                }
                if(!layers.TryGetValue(lane,out reader)){
                    reader=new CameraReader(lane.Asset.Path,RenderToken,lane.Asset.Rate);
                    layers.Add(lane,reader);
                }
                var image=reader.Read(lane.At(time));
                if(image==null)continue;
                double aspect=lane.Mask=="原始"?(double)image.Width/image.Height:1;
                int width=Math.Max(2,(int)Math.Round(Math.Min(w,h*aspect)*lane.Size));
                int height=Math.Max(2,(int)Math.Round(width/aspect));
                var dest=new Rectangle((int)Math.Round((w-width)*lane.X),(int)Math.Round((h-height)*lane.Y),width,height);
                double progress=(time-lane.Start)/lane.Length;
                double zoom=1+(lane.Zoom-1)*progress*progress*(3-2*progress);
                double fit=Math.Max(width/(double)image.Width,height/(double)image.Height)*zoom;
                float sw=(float)(width/fit),sh=(float)(height/fit);
                double alpha=lane.Fade<=0?1:Math.Min(1,Math.Min(time-lane.Start,lane.Start+lane.Length-time)/lane.Fade);
                var state=g.Save();
                try{
                    using(var mask=StudioRenderer.Round(dest,(float)(Math.Min(width,height)*(lane.Mask=="圆形"?.5:lane.Radius))))
                    using(var attrs=new ImageAttributes()){
                        g.SetClip(mask,CombineMode.Intersect);
                        var matrix=new ColorMatrix();matrix.Matrix33=(float)(lane.Opacity*alpha);attrs.SetColorMatrix(matrix);
                        g.DrawImage(image,dest,(image.Width-sw)/2,(image.Height-sh)/2,sw,sh,GraphicsUnit.Pixel,attrs);
                    }
                }finally{g.Restore(state);}
            }
        }
    }
}
