// DogSC Windows. MIT, Copyright (c) 2026 神烦老狗.
// See AudioOnlyExportPipeline.swift and TimelineCompositionBuilder.swift.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using DogSC.Windows;

namespace DogSC.Replica {
    sealed class ExportSettings {
        public bool AudioOnly, Hevc, Hardware, SpeechPcm;
        public int Quality = 1;

        public string Encoder(int width, int height, CancellationToken token) {
            string codec = Hevc ? "hevc" : "h264";
            int q = new[] { 23, 18, 15 }[Quality];
            if (Hardware) {
                foreach (string candidate in new[] {
                    codec + "_nvenc -preset p4 -rc vbr -cq " + q + " -b:v 0",
                    codec + "_qsv -preset veryfast -global_quality " + q,
                    codec + "_amf -quality balanced -rc cqp -qp_i " + q + " -qp_p " + q
                }) {
                    // Test the actual pixel dimensions and options, not just the encoder list.
                    using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token)) {
                        timeout.CancelAfter(6000);
                        try {
                            StudioMedia.Run("-v error -f lavfi -i color=s=" + width + "x" + height +
                                " -frames:v 2 -pix_fmt nv12 -c:v " + candidate + " -f null -", timeout.Token);
                            return "-pix_fmt nv12 -c:v " + candidate;
                        } catch (Exception) { token.ThrowIfCancellationRequested(); }
                    }
                }
            }
            return "-pix_fmt yuv420p -c:v " + (Hevc ? "libx265" : "libx264") + " -preset veryfast -crf " + q;
        }
    }

    static partial class StudioRenderer {
        // Feed the same edit graph to MP4 and M4A. Retime each cut independently, and
        // pad before trimming so AAC priming/atempo cannot displace the next cut.
        static string MediaInput(EditDocument doc) {
            string seek = doc.Cuts.Count == 1 ? "-ss " + Media.N(doc.Cuts[0].Start) + " -t " + Media.N(doc.Cuts[0].End-doc.Cuts[0].Start) + " " : "";
            return seek + "-i " + Media.Q(doc.Cuts.Count==1?doc.AssetOf(doc.Cuts[0]).Path:doc.Source);
        }

        static string AudioGraph(EditDocument doc, int input) {
            var graph = new StringBuilder();
            var pads = new StringBuilder();
            for (int i=0; i<doc.Cuts.Count; ++i) {
                var c = doc.Cuts[i];
                string pad = "[cut" + i + "]";
                double origin = doc.Cuts.Count == 1 ? c.Start : 0;
                graph.Append("[" + input + ":a:0]atrim=start=" + Media.N(c.Start-origin) + ":end=" + Media.N(c.End-origin) +
                    ",asetpts=PTS-STARTPTS" + (c.Speed == 1 ? "" : ",atempo=" + Media.N(c.Speed)) +
                    ",apad,atrim=duration=" + Media.N(c.Length) + pad + ";\n");
                pads.Append(pad);
            }
            return graph.Append(pads).Append("concat=n=" + doc.Cuts.Count + ":v=0:a=1,volume=" +
                Media.N(doc.Style.Volume) + "[mix]").ToString();
        }

        static string OutputArgs(EditDocument doc, string work, int audioInput, string videoFilter,
                                 string encoder, string result,int nextInput=-1) {
            string graph = videoFilter;
            string args = "";
            if(doc.HasAudio){
                var mix=doc.MixPreview?new AudioTimeline(doc,audioInput,nextInput<0?audioInput+1:nextInput):null;
                graph+=(graph.Length==0?"":";\n")+(mix==null?AudioGraph(doc,audioInput):mix.Graph);
                if(mix!=null)args=mix.Inputs;
            }
            if (graph.Length != 0) {
                string file = Path.Combine(work, "edit.txt");
                File.WriteAllText(file, graph, new UTF8Encoding(false));
                args += " -/filter_complex " + Media.Q(file);
            }
            args += encoder == null ? " -vn" : (videoFilter.Length == 0 ? " -map 0:v:0 " : " -map [picture] ") + encoder;
            if(encoder==null&&result.EndsWith(".wav",StringComparison.OrdinalIgnoreCase))
                return args+" -map [mix] -ac 1 -ar 16000 -c:a pcm_s16le -t "+Media.N(doc.Length)+" "+Media.Q(result);
            args += doc.HasAudio ? " -map [mix] -c:a aac" + (encoder == null ? " -b:a 192k" : "") : " -an";
            return args + " -t " + Media.N(doc.Length) + " -movflags +faststart " + Media.Q(result);
        }

        static void Kill(Process p) {
            try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
        }

        static void Encode(string args, double length, string stage, Action<double,string> progress, CancellationToken token) {
            token.ThrowIfCancellationRequested();
            using (var process = Media.Start("ffmpeg", "-v error -nostats -progress pipe:1 " + args, true))
            using (token.Register(()=>Kill(process))) {
                try {
                    process.StandardInput.Close();
                    var errors = process.StandardError.ReadToEndAsync();
                    string line;
                    while ((line = process.StandardOutput.ReadLine()) != null) {
                        long us;
                        if (line.StartsWith("out_time_us=") && long.TryParse(line.Substring(12), out us))
                            progress(.1 + .88 * EditDocument.Clamp(us / (length * 1000000), 0, 1), stage);
                        token.ThrowIfCancellationRequested();
                    }
                    process.WaitForExit();
                    token.ThrowIfCancellationRequested();
                    if (process.ExitCode != 0) throw new Exception(errors.Result);
                } finally { Kill(process); process.WaitForExit(); }
            }
        }

        // A static frame, shadow and background can be drawn just once. Preserve
        // rounded corners using a transparent hole in the same GDI+ scene as preview.
        static bool StaticScene(EditDocument doc, int width, int height, string work, out string extra, out string graph, out Rectangle rect) {
            extra = graph = "";rect=Rectangle.Empty;
            if (doc.Titles.Count>0 || doc.Style.Background=="flow" || (doc.Cuts.Count==1 ? doc.MultiSource : !MediaDecode.CanBatch(doc)) || doc.Lanes.Any(l=>l.Video&&!l.Hidden) || (doc.ShowSubtitles && doc.Subtitles.Count>0) || doc.Style.CropWidth<1 || doc.Style.CropHeight<1 || doc.Camera.Active || doc.Style.Opening > 0 || doc.Overlays.Count != 0 ||
                doc.ScreenMotions.Count != 0 || doc.Zooms.Any(z=>!z.Automatic || doc.Style.AutoZoom) ||
                (doc.IndependentCursor && doc.Pointer.Count != 0 && doc.Cursor.Asset != "hidden")) return false;
            var layout = SceneLayout.Make(doc, width, height, new Pose());
            if (!new ScreenProjection(layout.Frame, ScreenMotionModels.Base(doc), width, height).Identity(layout.Frame)) return false;
            rect = Rectangle.Round(layout.Video);
            if (rect.Width < 2 || rect.Height < 2 || rect.Left < 0 || rect.Top < 0 ||
                rect.Right > width || rect.Bottom > height || doc.Style.Border > 0) return false;
            if (rect == new Rectangle(0,0,width,height) && layout.Radius == 0 && layout.Header == 0) {
                graph = doc.Cuts.Count==1?"scale=" + width + ":" + height + ":flags=lanczos[picture]":"null[picture]";
                return true;
            }
            string plate = Path.Combine(work, "frame.png");
            using (var canvas = new Bitmap(width,height,PixelFormat.Format32bppArgb))
            using (var frame = new Bitmap(2,2))
            using (var motion = new MotionEvaluator(doc))
            using (var wall = doc.Style.Background=="image" && File.Exists(doc.Style.ImagePath) ? Image.FromFile(doc.Style.ImagePath) : null) {
                using (var g = Graphics.FromImage(canvas)) {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    Draw(g, frame, doc, motion, 0, width, height, wall, canvas);
                    g.CompositingMode = CompositingMode.SourceCopy;
                    using (var outline = Round(layout.Frame,layout.Radius)) {
                        g.SetClip(outline);
                        g.FillRectangle(Brushes.Transparent, rect);
                    }
                }
                canvas.Save(plate, ImageFormat.Png);
            }
            extra = " -i " + Media.Q(plate);
            graph = (doc.Cuts.Count==1?"scale=" + rect.Width + ":" + rect.Height + ":flags=lanczos,format=rgb24,":"")+"pad=" +
                width + ":" + height + ":" + rect.Left + ":" + rect.Top +
                "[screen];[screen][1:v:0]overlay=0:0:format=rgb:repeatlast=1[picture]";
            return true;
        }

        public static void Export(EditDocument doc, string output, int height, int fps, Action<double,string> progress,
                                  CancellationToken token, Action<string> diagnostics=null, ExportSettings settings=null) {
            token.ThrowIfCancellationRequested();
            doc.Validate();
            settings = settings ?? new ExportSettings();
            if (settings.AudioOnly && !doc.HasAudio) throw new InvalidOperationException("素材没有可导出的音轨。");
            if (File.Exists(output)) throw new IOException("请选择一个新的导出文件名。");
            var size = SceneLayout.OutputSize(doc, height - height%2);
            int width = size[0];
            height = size[1];
            if(!settings.AudioOnly&&(width<2||height<2||width>16384||height>16384||(long)width*height>67108864))
                throw new InvalidOperationException("输出画布过大，请调整比例、裁切或分辨率。");
            string work = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output)), ".dogsc-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try {
                progress(0,"整理时间线");
                string result = Path.Combine(work, settings.AudioOnly ? (settings.SpeechPcm?"result.wav":"result.m4a") : "result.mp4");
                string input = MediaInput(doc);
                if (settings.AudioOnly) {
                    progress(.1, "混合音轨");
                    Encode(input + OutputArgs(doc, work, 0, "", null, result), doc.Length, "导出音频", progress, token);
                } else {
                    string encoder = settings.Encoder(width, height, token);
                    if (diagnostics != null) diagnostics(encoder);
                    string stage = "渲染画面 · " + encoder.Split(new[]{"-c:v "}, StringSplitOptions.None)[1].Split(' ')[0];
                    progress(.1,stage);
                    token.ThrowIfCancellationRequested();
                    string extra, filter;Rectangle rect;
                    if (StaticScene(doc, width, height, work, out extra, out filter, out rect)) {
                        int next=extra.Length==0?1:2;
                        string graph;
                        if(doc.Cuts.Count==1){
                            var cut = doc.Cuts[0];
                            graph = "[0:v:0]trim=duration=" + Media.N(cut.End-cut.Start) +
                                ",setpts=(PTS-STARTPTS)/" + Media.N(cut.Speed) + ",fps=" + fps +
                                ",tpad=stop_mode=clone:stop_duration=1,trim=end_frame=" + FrameCount(doc.Length,fps) + "," + filter;
                        }else{
                            string sources;
                            graph=MediaDecode.Batch(doc,fps,rect.Width,rect.Height,extra.Length>0,ref next,out sources)+filter;
                            extra+=sources;
                            encoder+=" -r "+fps+" -fps_mode cfr";
                        }
                        Encode(input + extra + OutputArgs(doc, work, 0, graph, encoder, result,next), doc.Length, stage, progress, token);
                    } else {
                        RenderTimeline(doc, width, height, fps, work, encoder, result, stage, progress, token);
                    }
                }
                token.ThrowIfCancellationRequested();
                File.Move(result,output);
                progress(1,"导出完成");
            } finally {
                try { Directory.Delete(work,true); } catch (IOException) {} catch (UnauthorizedAccessException) {}
            }
        }

        static int FrameCount(double time,int fps) {
            return checked((int)Math.Ceiling(time*fps-1e-7));
        }

        // The pipe and GDI+ share a buffer for the lifetime of the render. Dispose
        // the native image before unpinning, including on cancellation or failure.
        internal sealed class VideoBuffer:IDisposable {
            public readonly byte[] Bytes;
            public readonly Bitmap Image;
            GCHandle pin;

            public VideoBuffer(int width,int height) {
                Bytes=new byte[checked(width*height*4)];
                pin=GCHandle.Alloc(Bytes,GCHandleType.Pinned);
                try{
                    Image=new Bitmap(width,height,width*4,PixelFormat.Format32bppPArgb,pin.AddrOfPinnedObject());
                }catch{pin.Free();throw;}
            }

            public void Dispose() {
                try{Image.Dispose();}
                finally{if(pin.IsAllocated)pin.Free();}
            }
        }

        // Seek the decoder for each cut, with a bounded frame buffer even for
        // reverse-ordered cuts. Never encode/decode an intermediate timeline.
        static void RenderTimeline(EditDocument doc,int width,int height,int fps,string work,string encoder,
                                   string result,string stage,Action<double,string> progress,CancellationToken token) {
            string args = "-v error -f rawvideo -pixel_format bgra -video_size " + width + "x" + height +
                " -framerate " + fps + " -i pipe:0" + (doc.HasAudio ? " " + MediaInput(doc) : "") +
                OutputArgs(doc,work,1,"",encoder,result);
            int dw = Math.Min(doc.Width, (int)Math.Ceiling(width/doc.Style.CropWidth*Math.Max(1,doc.Zooms.Select(z=>z.Scale).DefaultIfEmpty(1).Max())));
            dw -= dw%2;
            int dh = Math.Max(2,(int)Math.Round((double)dw*doc.Height/doc.Width/2)*2);
            using (var source = new VideoBuffer(dw,dh))
            using (var canvas = new VideoBuffer(width,height))
            using (var g = Graphics.FromImage(canvas.Image))
            using (var wall = doc.Style.Background=="image" && File.Exists(doc.Style.ImagePath) ? Image.FromFile(doc.Style.ImagePath) : null)
            using (var cache = new SceneCache(doc,width,height,wall))
            using (var motion = new MotionEvaluator(doc))
            using (var writer = Media.Start("ffmpeg",args,false))
            using (token.Register(()=>Kill(writer))) {
                var input=source.Bytes;var output=canvas.Bytes;
                motion.RenderToken = token;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var errors = writer.StandardError.ReadToEndAsync();
                try {
                    double offset=0;
                    int frame=0, total=FrameCount(doc.Length,fps);
                    foreach (var cut in doc.Cuts) {
                        token.ThrowIfCancellationRequested();
                        offset += cut.Length;
                        int stop = FrameCount(offset,fps);
                        if (stop <= frame) continue;
                        string decode=MediaDecode.Pipe(doc,cut,cut.Start,fps,dw,dh,stop-frame);
                        using (var reader = Media.Start("ffmpeg",decode,true))
                        using (token.Register(()=>Kill(reader))) {
                            var decodeErrors = reader.StandardError.ReadToEndAsync();
                            try {
                                while (frame < stop) {
                                    token.ThrowIfCancellationRequested();
                                    int filled=0, count;
                                    while (filled<input.Length && (count=reader.StandardOutput.BaseStream.Read(input,filled,input.Length-filled))>0) filled+=count;
                                    token.ThrowIfCancellationRequested();
                                    if (filled != input.Length) throw new IOException("解码帧不完整。"+decodeErrors.Result);
                                    cache.Render(g,source.Image,doc,motion,frame/(double)fps,width,height,wall,canvas.Image);
                                    g.Flush(FlushIntention.Sync);
                                    writer.StandardInput.BaseStream.Write(output,0,output.Length);
                                    if (++frame%15==0) progress(.1+.88*frame/total,stage);
                                }
                                reader.WaitForExit();
                                if (reader.ExitCode!=0) throw new IOException(decodeErrors.Result);
                            } finally { Kill(reader); reader.WaitForExit(); }
                        }
                    }
                    writer.StandardInput.Close();
                    writer.WaitForExit();
                    if (writer.ExitCode!=0 || frame!=total) throw new IOException("导出失败。"+errors.Result);
                } catch {
                    token.ThrowIfCancellationRequested();
                    if (writer.HasExited && writer.ExitCode!=0) throw new IOException(errors.Result);
                    throw;
                } finally { Kill(writer); writer.WaitForExit(); }
            }
        }
    }
}
