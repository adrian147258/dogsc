// RecorderCore/FocusEffect.swift and ProjectModel.NormalizedCrop.
// MIT, Copyright (c) 2026 神烦老狗.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.IO;
using System.Threading.Tasks;

namespace DogSC.Replica {
    public sealed class SpatialFocus {
        public bool Linear;
        public string Target="animation";
        public double X=.5,Y=.5,Size=.45,Blur=.35,Softness=.5,Dimming=.18,Angle;
        public SpatialFocus Copy(){return (SpatialFocus)MemberwiseClone();}

        internal void Validate(){
            if(new[]{X,Y,Size,Blur,Softness,Dimming}.Any(v=>!EditDocument.Finite(v)||v<0||v>1)||
                Size<.1||!EditDocument.Finite(Angle)||Angle<0||Angle>360)
                throw new InvalidDataException("聚焦参数无效。");
        }

        static double Envelope(double t,double start,double end,double enter,double exit,string easing){
            enter=Math.Min(enter,(end-start)/2);exit=Math.Min(exit,(end-start)/2);
            if(enter>0&&t<start+enter)return MotionEvaluator.Ease((t-start)/enter,easing);
            if(exit>0&&t>end-exit)return MotionEvaluator.Ease((end-t)/exit,easing);
            return 1;
        }

        internal static Bitmap Apply(Bitmap source,EditDocument doc,MotionEvaluator motion,Pose pose,double t){
            // The 3D track owns focus when both effects are active.
            SpatialFocus focus;
            double amount,x,y;
            var screen=doc.ScreenMotions.FirstOrDefault(c=>c.Focus!=null&&t>=c.Start&&t<c.End);
            if(screen!=null){
                focus=screen.Focus;
                x=doc.Style.Left+screen.Target.X*doc.Style.CropWidth;
                y=doc.Style.Top+screen.Target.Y*doc.Style.CropHeight;
                amount=Envelope(t,screen.AnimationStart??screen.Start,screen.AnimationEnd??screen.End,screen.Transition,screen.Return,screen.Easing);
            }else{
                var z=doc.Zooms.LastOrDefault(c=>c.Focus!=null&&t>=c.Start&&t<c.End&&(!c.Automatic||doc.Style.AutoZoom));
                if(z==null)return null;
                focus=z.Focus;x=pose.X;y=pose.Y;
                amount=Envelope(t,z.Start,z.End,z.Transition,z.Transition,z.Easing);
            }
            if(amount<=.001||focus.Blur+focus.Dimming<=.001)return null;
            if(focus.Target=="fixed"){x=focus.X;y=focus.Y;}
            if(focus.Target=="pointer"){
                var cursor=motion.CursorAt(t);
                if(cursor.Visible){x=cursor.X;y=cursor.Y;}
            }
            return focus.Blend(source,x,y,amount);
        }

        unsafe Bitmap Blend(Bitmap source,double x,double y,double amount){
            int w=source.Width,h=source.Height,shortEdge=Math.Min(w,h);
            double clear=shortEdge*Size/2,feather=Math.Max(1,shortEdge*Softness*.4);
            double sin=Math.Sin(Angle*Math.PI/180),cos=Math.Cos(Angle*Math.PI/180);
            var area=new Rectangle(0,0,w,h);
            var result=source.Clone(area,PixelFormat.Format32bppArgb);
            try{
                EffectRenderer.Gaussian(result,Blur*shortEdge/36);
                var a=source.LockBits(area,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try{
                    var b=result.LockBits(area,ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
                    try{
                        Parallel.For(0,h,new ParallelOptions{MaxDegreeOfParallelism=4},row=>{
                            byte* from=(byte*)a.Scan0+a.Stride*row;
                            byte* to=(byte*)b.Scan0+b.Stride*row;
                            double dy=row+.5-y*h;
                            for(int col=0;col<w;col++){
                                double dx=col+.5-x*w;
                                double distance=Linear?Math.Abs(dy*cos-dx*sin):Math.Sqrt(dx*dx+dy*dy);
                                double v=EditDocument.Clamp((distance-clear)/feather,0,1);
                                double weight=v*v*(3-2*v)*amount;
                                for(int i=4*col;i<4*col+3;i++)
                                    to[i]=(byte)Math.Round(from[i]*(1-weight)+to[i]*(1-Dimming)*weight);
                            }
                        });
                    }finally{result.UnlockBits(b);}
                }finally{source.UnlockBits(a);}
                return result;
            }catch{result.Dispose();throw;}
        }
    }
}
