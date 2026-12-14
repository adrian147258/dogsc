// CameraBeauty.swift exposes smoothing and whitening. Work only on the
// displayed camera rectangle and keep the source pixels immutable.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DogSC.Replica {
    sealed class CameraBeauty:IDisposable {
        Bitmap image;
        byte[] original,output;
        internal Bitmap Prepare(Bitmap source,RectangleF crop,Size size,CameraLayout settings) {
            if(image==null||image.Size!=size){
                Dispose();image=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppArgb);
                original=new byte[checked(size.Width*size.Height*4)];output=new byte[original.Length];
            }
            var area=new Rectangle(Point.Empty,size);
            using(var g=Graphics.FromImage(image))g.DrawImage(source,area,crop,GraphicsUnit.Pixel);
            var data=image.LockBits(area,ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            try{
                Marshal.Copy(data.Scan0,original,0,original.Length);
                Filter(original,output,area.Width,area.Height,settings.Smoothing,settings.Whitening);
                Marshal.Copy(output,0,data.Scan0,output.Length);
            }finally{image.UnlockBits(data);}
            return image;
        }
        // A soft chroma gate protects neutral backgrounds and a range gate
        // rejects neighbours across high-contrast features. No face identity
        // data, remote service or ML model is involved.
        internal static void Filter(byte[] input,byte[] result,int width,int height,double smoothing,double whitening) {
            Buffer.BlockCopy(input,0,result,0,input.Length);
            int stride=width*4;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                int i=y*stride+x*4;
                int b=input[i],g=input[i+1],r=input[i+2];
                int cb=128+((-43*r-85*g+128*b)>>8),cr=128+((128*r-107*g-21*b)>>8);
                int edge=Math.Min(Math.Min(cb-72,136-cb),Math.Min(cr-129,184-cr));
                if(edge<=0||r<=b||r<24)continue;
                double amount=Math.Min(1,edge/10.0);
                int rs=r,gs=g,bs=b,n=1;
                if(smoothing>0&&x>0&&x+1<width&&y>0&&y+1<height){
                    for(int yy=i-stride;yy<=i+stride;yy+=stride)for(int j=yy-4;j<=yy+4;j+=4){
                        if(j==i||Math.Abs(input[j+1]-g)>26||Math.Abs(input[j+2]-r)>32||Math.Abs(input[j]-b)>32)continue;
                        bs+=input[j];gs+=input[j+1];rs+=input[j+2];n++;
                    }
                }
                double smooth=amount*smoothing,lift=amount*whitening*.42;
                result[i]=Adjust(b,bs,n,smooth,lift);
                result[i+1]=Adjust(g,gs,n,smooth,lift);
                result[i+2]=Adjust(r,rs,n,smooth,lift);
            }
        }
        static byte Adjust(int value,int sum,int count,double smooth,double lift){
            double v=value+(sum/(double)count-value)*smooth;
            return (byte)Math.Min(255,Math.Round(v+v*(1-v/255)*lift));
        }
        public void Dispose(){if(image!=null)image.Dispose();image=null;}
    }
}
