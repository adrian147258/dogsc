// Compile alongside either revision's media core. No display, audio device or user media needed.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using DogSC.Replica;
using DogSC.Windows;

class Benchmark {
    public static void Main(string[] args) {
        var root = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(root);
        var input = Path.Combine(root, "fixture.mp4");
        if (!File.Exists(input))
            StudioMedia.Run("-v error -n -f lavfi -i testsrc2=size=1280x720:rate=30 -f lavfi -i sine=frequency=440:sample_rate=48000 -t 3 -c:v libx264 -preset ultrafast -threads 2 -c:a aac " + Media.Q(input), CancellationToken.None);
        var doc = StudioMedia.Import(input);
        string scenario = args[1];
        if (scenario == "clean") {
            doc.Style.Frame = "none";
            doc.Style.Padding = doc.Style.Radius = doc.Style.Shadow = 0;
        } else if (scenario == "motion") {
            doc.Cuts = new List<Cut> { new Cut {Start=1, End=3, Speed=2}, new Cut {Start=0, End=1, Speed=.5} };
            doc.Zooms.Add(new Zoom {Start=.1, End=2.9, X=.6, Y=.5});
        } else if (scenario != "default") throw new ArgumentException("Unknown scenario");
        var output = Path.Combine(root, scenario + "-" + args[2] + ".mp4");
        var watch = Stopwatch.StartNew();
        StudioRenderer.Export(doc, output, 720, 30, (x,s)=>{}, CancellationToken.None);
        watch.Stop();
        var check = StudioMedia.Import(output);
        if (!check.Audio || check.Width!=1280 || check.Height!=720 || Math.Abs(check.FrameRate-30)>.01 || Math.Abs(check.Duration-3)>.05)
            throw new Exception("Output mismatch: " + check.Serialize());
        Console.WriteLine("{0},{1},{2},{3}", scenario, args[2], watch.Elapsed.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture), new FileInfo(output).Length);
    }
}
