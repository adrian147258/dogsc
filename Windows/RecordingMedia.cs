// Optional recording streams. Preserve the original video and microphone
// segments if a mix, sidecar or final assembly cannot be completed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using DogSC.Windows;

namespace DogSC.Replica {
    static class RecordingMedia {
        internal static string CameraOutput(string part,int deviceIndex) {
            return " -map "+deviceIndex+":v:0 -an -vf pad=ceil(iw/2)*2:ceil(ih/2)*2 -r 30 -fps_mode cfr"+
                " -c:v libx264 -preset ultrafast -crf 18 -threads 2 -pix_fmt yuv420p -g 30"+
                " -movflags +frag_keyframe+empty_moov+default_base_moof -frag_duration 500000 "+Media.Q(part+".camera.mp4");
        }

        internal static string Mix(string part,bool microphone,double offset,double duration) {
            string result=part+".mix.mp4";
            string filter="[1:a:0]aresample=48000,asetpts=PTS-STARTPTS,apad[system];";
            if(microphone)
                filter+="[0:a:0]aresample=48000,asetpts=PTS-STARTPTS,apad[mic];[system][mic]amix=inputs=2:normalize=1";
            else filter+="[system]anull";
            filter+=",atrim=duration="+Media.N(duration)+"[mix]";
            // Stream zero remains playable in ordinary media players. Streams
            // one and two preserve independent input gains across pause/resume.
            if(microphone)
                filter+=";[0:a:0]aresample=48000,asetpts=PTS-STARTPTS,apad,atrim=duration="+Media.N(duration)+"[isolatedMic];"+
                    "[1:a:0]aresample=48000,asetpts=PTS-STARTPTS,apad,atrim=duration="+Media.N(duration)+"[isolatedSystem]";
            StudioMedia.Run("-v error -n -i "+Media.Q(part)+" -ss "+Media.N(offset)+" -i "+Media.Q(part+".system.m4a")+
                " -filter_complex "+Media.Q(filter)+" -map 0:v:0 -map [mix] "+(microphone?"-map [isolatedMic] -map [isolatedSystem] ":"")+"-c:v copy -c:a aac -b:a 192k"+
                " -t "+Media.N(duration)+" "+Media.Q(result),CancellationToken.None);
            return result;
        }

        internal static void CameraJoin(IList<string> parts,IList<double> durations,string output) {
            var list=output+".ffconcat";
            var entries=new StringBuilder("ffconcat version 1.0\n");
            for(int i=0;i<parts.Count;i++) {
                string file=parts[i]+".camera.mp4";
                var media=StudioMedia.Import(file);
                if(Math.Abs(media.Duration-durations[i])>Math.Max(.75,durations[i]*.02))
                    throw new IOException("摄像头与屏幕录制时长偏差过大。");
                entries.Append("file '"+file.Replace('\\','/').Replace("'","'\\''")+"'\nduration "+Media.N(durations[i])+"\n");
            }
            File.WriteAllText(list,entries.ToString(),new UTF8Encoding(false));
            StudioMedia.Run("-v error -n -f concat -safe 0 -i "+Media.Q(list)+
                " -an -vf fps=30,tpad=stop_mode=clone:stop_duration=1 -t "+Media.N(durations.Sum())+
                " -c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p "+Media.Q(output),CancellationToken.None);
            var joined=StudioMedia.Import(output);
            if(Math.Abs(joined.Duration-durations.Sum())>.1)throw new IOException("摄像头分段合并时间异常。");
        }
    }
}
