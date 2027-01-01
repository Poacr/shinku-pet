using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
namespace ShinkuPet {
// One undecorated drawing per gesture. Both accessories are rendered at a
// fixed scale over the same anchors, including when previewing in the closet.
internal sealed class CasualCostume : IDisposable {
    readonly Dictionary<string,Bitmap> plates=new Dictionary<string,Bitmap>();
    readonly Dictionary<string,Bitmap> stills=new Dictionary<string,Bitmap>();
    // Detach the decoded pixels from the manifest stream. GDI+ may try
    // to reopen a closed PNG stream when cloning a cached image lazily.
    static Bitmap CopyPixels(Bitmap source){
        var rect=new Rectangle(Point.Empty,source.Size);
        var result=new Bitmap(rect.Width,rect.Height,PixelFormat.Format32bppArgb);
        var input=source.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try {
            var output=result.LockBits(rect,ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            try {
                var bytes=new byte[rect.Width*4];
                for(int y=0;y<rect.Height;y++){
                    System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(input.Scan0,input.Stride*y),bytes,0,bytes.Length);
                    System.Runtime.InteropServices.Marshal.Copy(bytes,0,IntPtr.Add(output.Scan0,output.Stride*y),bytes.Length);
                }
            } finally { result.UnlockBits(output); }
        } finally { source.UnlockBits(input); }
        return result;
    }
    internal static Bitmap Load(string name){
        using(var stream=typeof(Art).Assembly.GetManifestResourceStream("pose-"+name+".png")){
            if(stream==null) throw new InvalidDataException("Missing pose "+name);
            using(var raw=new Bitmap(stream)) return CopyPixels(raw);
        }
    }
    internal Bitmap Source(Art art,string pose){
        if(pose=="adjust") pose="idle";
        if(pose=="mail"){
            int variant=art.CasualBeret ? (art.CasualGlasses?2:5) : (art.CasualGlasses?6:7);
            return Plate("mail-"+variant);
        }
        if(Art.ReactionColumn(pose)<0 && Array.IndexOf(Art.Names,pose)<0 &&
           pose!="tea" && pose!="read" && pose!="sleep" && pose!="love") pose="peek";
        return Plate("casual-"+pose);
    }
    Bitmap Plate(string name){
        Bitmap b;
        if(!plates.TryGetValue(name,out b)) plates.Add(name,b=Load(name));
        return b;
    }
    internal Bitmap Still(Art art,string name,int size){
        if(name=="adjust" && !art.CasualGlasses) name="idle";
        if(name=="mail")return Source(art,name);
        string key=name+"-"+size+(art.CasualBeret?"h":"")+(art.CasualGlasses?"g":"");
        Bitmap result;
        if(stills.TryGetValue(key,out result)) return result;
        var source=Source(art,name);
        result=source.Width==size ? CopyPixels(source) : new Bitmap(size,size,PixelFormat.Format32bppArgb);
        using(var g=Graphics.FromImage(result)){
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            if(source.Width!=size)g.DrawImage(source,new Rectangle(0,0,size,size),0,0,source.Width,source.Height,GraphicsUnit.Pixel);
            Wear(g,art,name,0,size,0);
        }
        stills.Add(key,result);
        return result;
    }
    public void Dispose(){
        foreach(var p in plates.Values)p.Dispose();
        foreach(var p in stills.Values)p.Dispose();
        plates.Clear();stills.Clear();
    }
    static void Rim(Graphics g,int lx,int ly,int rx,int ry,int delta){
        CasualFrames.Lens(g,lx-25,ly-11,lx+24,ly-18,ly,true);
        CasualFrames.Lens(g,rx-24,ry-13,rx+24,ry-15,ry,true);
        using(var wire=new Pen(Color.FromArgb(222,49,76),2.25f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
            float a=ly-15,b=ry-10;
            g.DrawBezier(wire,lx+24,a,lx+31,a-4+delta,rx-32,b-3+delta,rx-24,b);
        }
    }
    static void Frames(Graphics g,string pose){
        switch(pose){
         case "love":{
             var s=g.Save();g.TranslateTransform(173,143);g.RotateTransform(-17);
             CasualFrames.Lens(g,-64,7,-14,3,20,true); CasualFrames.Lens(g,14,3,64,7,20,true);
             using(var pen=new Pen(Color.FromArgb(222,41,67),2.15f){StartCap=LineCap.Round,EndCap=LineCap.Round})
                 g.DrawBezier(pen,-14,3,-8,-1,8,-1,14,3);
             g.Restore(s);break;
         }
         case "tea":case "sleep":case "read":CasualFrames.Glass(g,pose);break;
         case "pad":Rim(g,128,191,203,189,0);break;
         case "focus":Rim(g,129,189,202,189,0);break;
         case "surprise":Rim(g,129,187,202,187,0);break;
         case "jump":Rim(g,126,183,206,175,0);break;
         case "type":Rim(g,130,188,203,188,0);break;
         case "wheel":Rim(g,130,183,205,177,0);break;
         case "peek":Rim(g,131,188,205,182,0);break;
         case "blink":Rim(g,131,187,205,180,0);break;
         case "wink":Rim(g,131,184,205,178,0);break;
         default:Rim(g,131,186,207,179,0);break;
        }
    }
    static float Ease(float p,float a,float b){return QuietMotion.Ease((p-a)/(b-a));}
    static float Travel(float p){return Ease(p,.02f,.18f)-.105f*Ease(p,.18f,.24f);}
    public static void Wear(Graphics g,Art art,string name,float p,int width,int flex){
        if(name=="mail")return;
        var state=g.Save();g.ScaleTransform(width/320f,width/320f);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        if(art.CasualBeret){
            var cap=g.Save();float offset=0;
            if(name!="read"&&name!="tea"&&name!="sleep"&&name!="love"){
               offset=name=="jump"?-13:name=="type"?-7:-10;
            }
            g.TranslateTransform(.16f*flex,offset);
            CasualFrames.Beret(g,art.BeretFabric,name);g.Restore(cap);
        }
        if(name=="adjust"){
            const int aa=3;
            using(var front=new Bitmap(aa*200,aa*204,PixelFormat.Format32bppPArgb))
            using(var fg=Graphics.FromImage(front)){
               fg.SmoothingMode=SmoothingMode.AntiAlias;
               fg.PixelOffsetMode=PixelOffsetMode.Half;fg.ScaleTransform(aa,aa);
               fg.TranslateTransform(-52,-114);
               float pressure=Travel(p);
               Coat(fg);
               var lenses=fg.Save();
               fg.TranslateTransform(.8f*pressure,-3.65f*pressure);Frames(fg,"idle");fg.Restore(lenses);
               Index(fg,pressure);
               g.PixelOffsetMode=PixelOffsetMode.Half;
               g.DrawImage(front,new Rectangle(52,114,200,204),0,0,front.Width,front.Height,GraphicsUnit.Pixel);
            }
        }
        else if(art.CasualGlasses){Frames(g,name);}
        g.Restore(state);
    }
    static Color C(int n,int alpha=255){return Color.FromArgb(alpha,n>>16,(n>>8)&255,n&255);}
    const int Ink=0x471326;
    static GraphicsPath P(float x,float y,params float[] v){
        var path=new GraphicsPath();
        for(int n=0;n<v.Length;n+=6){path.AddBezier(x,y,v[n],v[n+1],v[n+2],v[n+3],v[n+4],v[n+5]);x=v[n+4];y=v[n+5];}
        return path;
    }
    static void Stroke(Graphics g,GraphicsPath p,float width,int color=Ink,int alpha=255){
        using(p)using(var pen=new Pen(C(color,alpha),width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})g.DrawPath(pen,p);
    }
    static void Fill(Graphics g,GraphicsPath p,int fill,int bottom=0,float width=0,int color=Ink){
        using(p){
            p.CloseFigure();var bounds=fill==0xfffcf6?new RectangleF(77,176,39,74):p.GetBounds();bounds.Inflate(.6f,.6f);
            using(var b=new LinearGradientBrush(bounds,C(fill),C(bottom==0?fill:bottom),80))g.FillPath(b,p);
            if(width>0)using(var pen=new Pen(C(color),width){LineJoin=LineJoin.Round})g.DrawPath(pen,p);
        }
    }
    static void Coat(Graphics g){
        // Keep the original collar. The front panel starts under its two points.
        Fill(g,P(132,242,135,232,141,228,148,227,150,231,156,237,162,241,
          167,239,169,235,173,233,178,236,182,239,186,241,191,239,194,231,196,227,
          205,228,212,238,218,253,230,270,234,291,218,300,197,309,138,309,119,298,
          113,282,120,258,132,242),0xfffcfb,0xf3dfe7,2);
        Fill(g,P(155,242,163,238,181,237,189,241,183,248,182,263,198,279,
          171,276,147,274,142,277,155,267,159,254,155,242),0xdebecd,0xf2dce3);
        Fill(g,P(170,240,172,239,177,239,179,240,180,253,184,277,185,289,
          180,293,168,293,162,291,165,276,168,251,170,240),0x9b1839,0xd4344e,1.9f);
        Stroke(g,P(172,247,171,254,170,262,170,267),1.3f,0xe44359);
        Fill(g,P(165,237,167,231,174,229,179,232,182,234,181,239,178,242,
           176,244,171,244,168,243,167,241,166,239,165,237),0xde344e,0x9e1739,1.9f);
        Fill(g,P(116,283,140,286,183,287,222,283,225,288,224,298,218,302,
          197,310,146,311,126,305,121,301,117,296,116,283),0x8b1030,0xbb2441,2.1f);
        Fill(g,P(123,289,164,293,190,292,224,288,226,291,226,297,220,300,
          194,309,150,310,125,304,121,300,121,294,123,289),0xb62745,0x921632);
        Stroke(g,P(163,292,162,296,161,302,160,306),1.3f,0x6c142a);
        Stroke(g,P(183,292,183,298,185,303,186,306),1.25f,0x7e132a);
        // Far arm rests against the shirt.
        Fill(g,P(201,229,211,231,217,252,226,265,234,281,227,299,214,304,
          202,309,181,307,177,291,172,277,189,260,201,262,204,250,201,239,201,229),
             0xfffdfc,0xf5e6e8,2.1f);
        Fill(g,P(225,275,229,293,207,313,186,299,207,305,221,292,225,275),0xefdde6,0xd9b7c8);
        Stroke(g,P(201,263,206,262,214,263,218,269),1.5f,0xbe8ca1);
        Fill(g,P(181,264,190,253,205,256,212,268,216,278,209,293,196,294,
          180,295,174,277,181,264),0xfff8f9,0xefdce4,1.75f);
        Stroke(g,P(202,261,209,264,212,279,207,285),1.1f,0xc08f9e);
        Fill(g,P(189,289,184,288,178,282,179,276,175,274,176,269,179,267,
          177,262,180,259,184,259,183,253,187,251,191,252,195,253,201,259,202,265,
          206,273,204,284,200,287,196,290,193,290,189,289),0xfffbf5,0xffdfd3,2.05f,0x481523);
        Stroke(g,P(184,259,188,258,190,260,193,261),1.3f,0xb76465);
        Stroke(g,P(179,267,182,265,186,266,189,267),1.35f,0xba6663);
        Stroke(g,P(179,276,182,273,185,274,188,275),1.2f,0xc16e68);
        // Near shoulder flows into a bent elbow, then up into a narrow shirt cuff.
        Fill(g,P(145,226,133,226,127,236,117,246,110,250,101,255,95,263,
          80,278,95,301,115,304,133,306,155,290,150,265,149,251,144,239,145,226),
          0xfffbfa,0xf0dee6,2.15f);
        Fill(g,P(146,246,144,257,152,265,145,278,145,264,141,259,146,246),0xf1dee7,0xd6b1c1);
        Stroke(g,P(140,237,135,245,139,253,140,256),1.35f,0xd8afbf);
        Fill(g,P(78,243,79,233,95,229,108,239,115,250,132,255,137,269,
          143,291,128,305,111,305,96,306,81,296,79,282,77,272,76,253,78,243),
          0xfffdfd,0xf3e5ed,2.2f);
        Fill(g,P(80,263,84,277,88,292,109,296,124,299,133,285,136,280,
          136,293,123,305,110,303,87,301,78,283,80,263),0xf9edf2,0xe0bdcf);
        Stroke(g,P(112,252,117,258,117,264,120,266),1.45f,0xb9859b);
        Stroke(g,P(110,254,111,258,109,261,109,264),1.1f,0xd9b5c2);
        Fill(g,P(76,230,80,226,100,223,109,230,112,237,115,248,113,253,
          105,262,88,264,78,255,76,249,75,235,76,230),0xfffcfc,0xf1dfe8,1.95f);
        Stroke(g,P(107,234,108,242,110,247,110,252),1.05f,0xbd8193);
        using(var b=new SolidBrush(C(0xfffafa)))using(var p=new Pen(C(0x9f5069),1.3f)){
            g.FillEllipse(b,102,247,4.2f,4.2f);g.DrawEllipse(p,102,247,4.2f,4.2f);
        }
        Stroke(g,P(79,232,87,228,99,227,107,231),1.8f,0x976679);
    }
    static void Index(Graphics g,float t){
        // The pad is tangent to the lower outside bend of the red wire.
        // Its anchor follows the precise travel of the lens. The knuckles,
        // cuff and shoulder have fixed endpoints throughout.
        float dx=.8f*t,dy=-3.65f*t;
        Fill(g,P(79,229,78,220,79,212,84,205,
            89,198,99+dx,187+dy,102+dx,184+dy,
            105+dx,180.8f+dy,110+dx,182.8f+dy,109+dx,187+dy,
            109+dx,192+dy,102,199,100,203,
            108,201,113,204,111,210,
            115,212,114,217,112,219,
            115,223,113,228,110,229,
            111,233,107,236,103,234,
            101,239,98,245,92,247,
            85,244,80,238,79,229),0xfffcf6,0xffe0d6,2.25f,0x40101c);
        Fill(g,P(81,228,83,234,92,242,100,234,
             99,239,95,243,92,245,86,242,82,236,81,228),0xffd9ca,0xf2a099);
        Stroke(g,P(99.9f,203,97,202.2f,95,203,93.8f,204),1.35f,0xa34c51);
        Stroke(g,P(111,210,107,208,104,209,101,209.7f),1.25f,0xa95356);
        Stroke(g,P(112,219,108,216,105,217,102,217.5f),1.3f,0xae5958);
        Stroke(g,P(110,229,108,227,106,226.7f,104,227),1.3f,0xb3565c);
        Stroke(g,P(103,234,104,231,104,229,104,227.7f),1.2f,0x913e43);
        Stroke(g,P(85,207,88,202,90,201,92,199),.9f,0xfffdf7);
    }
}
}
