using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShinkuPet {
// Original full "study" illustration. Only the rims and the index fingertip
// are animated. No donor cels, skin patches, or motion of the face and hair.
internal sealed class StudyGlasses : IDisposable
{
    readonly Bitmap background;
    readonly Bitmap surface;
    const int AA = 3;
    static Color C(int rgb,int a=255) { return Color.FromArgb(a,rgb>>16,(rgb>>8)&255,rgb&255); }
    static GraphicsPath P(float x, float y, params float[] p) {
        var path=new GraphicsPath();
        for(int i=0;i<p.Length;i+=6) {
            path.AddBezier(x,y,p[i],p[i+1],p[i+2],p[i+3],p[i+4],p[i+5]);
            x=p[i+4]; y=p[i+5];
        }
        return path;
    }
    static void Line(Graphics g,GraphicsPath p,float w,int color,int a=255) {
        using(p)using(var pen=new Pen(C(color,a),w){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})g.DrawPath(pen,p);
    }
    static void Fill(Graphics g,GraphicsPath p,int color,int a=255) {
        using(p)using(var b=new SolidBrush(C(color,a))) g.FillPath(b,p);
    }
    static void Shade(Graphics g,GraphicsPath p,float x0,float y0,float x1,float y1,int start,int end){
        using(p)using(var b=new LinearGradientBrush(new PointF(x0,y0),new PointF(x1,y1),C(start),C(end))){
            b.WrapMode=WrapMode.TileFlipXY; g.FillPath(b,p);
        }
    }
    static void Wire(Graphics g,GraphicsPath p, float outer=3.45f,float inner=1.58f) {
        using(p)using(var dark=new Pen(C(0x390812),outer){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
        using(var red=new Pen(C(0xc62c3e),inner){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
            g.DrawPath(dark,p);
            g.DrawPath(red,p);
        }
    }
    static GraphicsPath Right(){
        return P(151.55f,181.6f,
          151.35f,168.8f,164.4f,160,181,160,
          198.4f,159.35f,209.2f,166.65f,209.2f,178.65f,
          209.2f,190.55f,195.8f,199.9f,176.4f,199.9f,
          161.3f,200.0f,151.45f,193.0f,151.55f,181.6f);
    }
    static GraphicsPath Left(){
        return P(111.9f,169.95f,
            126.5f,170.95f,135.55f,178.55f,135.25f,188.9f,
            135.1f,201.55f,122.85f,210.75f,106.55f,210.75f,
            91.1f,210.6f,82.0f,202.6f,82.0f,191.0f,
            82.0f,182.35f,85.1f,176.15f,90.1f,173.5f);
    }
    static GraphicsPath Bridge(){ return P(135.1f,187.95f,138.2f,183.55f,145.9f,183.4f,151.7f,185.8f); }
    static void Clean(Graphics g) {
        // Only the thin stationary strip revealed under each rim needs paint.
        Line(g,Bridge(),8.5f,0xfbe3da);
        Line(g,Right(),7.15f,0xfbe3da);
        Line(g,P(152.5f,175.5f,155,167,165,161,179.5f,160.1f,195.7f,159.5f,207.3f,164.9f,209.0f,177.1f),6.35f,0xfcfafa);
        // Where the wire crosses the existing iris the pupil and white
        // highlight stay registered to the original eye, never to the wire.
        Shade(g,P(166.7f,158.15f,171.1f,156.6f,186.5f,154.8f,193.25f,157.55f,
            194.6f,159.7f,194.6f,162.5f,194.35f,165.8f,
            185,163.4f,174.4f,164,167.4f,167.5f,167.05f,165,166.8f,160.7f,166.7f,158.15f),
            181,156,181,166.6f,0x62181e,0x982431);
        Line(g,P(166.8f,158,166.8f,161.3f,167.1f,164.1f,167.6f,167.2f),1.35f,0x3d0a14);
        Line(g,P(193.5f,157.1f,194.4f,160,194.6f,163.2f,194.3f,166.7f),1.25f,0x490d1b);
        Fill(g,P(178.2f,166,176.9f,157.6f,184.6f,156.7f,185.3f,164.1f,185.4f,170.4f,178.3f,171.8f,178.2f,166),0x560e12);
        using(var white=new SolidBrush(C(0xfffdfc))){
            g.FillEllipse(white,178.65f,150.7f,9.25f,8.9f);
            g.FillEllipse(white,179.05f,160.35f,2.8f,2.8f);
        }
        // Restore the light point where hair meets the right temple.
        Fill(g,P(208,169.2f,211,167.2f,214.3f,167.1f,216.1f,166.9f,215,172,212,178,210,181.2f,209.6f,177,208.6f,173,208,169.2f),0xfce2d8);
        Fill(g,P(215,166,218,166.7f,219,169,220.8f,171.2f,219,172.8f,213.4f,176.6f,210.8f,182.0f,212,174,214.6f,168,215,166),0xfadd9d);
        Line(g,P(216.1f,165,215.2f,171.5f,212,179,209.7f,184.2f),1.63f,0x502225);
        // Compact cheek, bang tip and the eyelash edge behind the left lens.
        Line(g,P(111.9f,169.95f,126.5f,170.95f,135.55f,178.55f,135.25f,188.9f,
            135.1f,201.55f,122.85f,210.75f,106.55f,210.75f,101,211,98,210,95,208.5f),7.2f,0xfbe5dc);
        Line(g,P(117.4f,170.6f,128.1f,172.7f,135.6f,180,135.3f,188.7f,135.2f,193.2f,133.35f,197.45f,130.1f,200.8f),5.65f,0xfcfaf9);
        Line(g,P(105.8f,167.1f,111,167.3f,116.7f,168.2f,119.3f,172.7f),3.8f,0x240710);
        Fill(g,P(79.75f,182,84,179.5f,87,181,89.8f,185.0f,90.9f,193.7f,94.1f,198.5f,98.6f,212,93.6f,210,86.0f,205,80.7f,207.8f,85,198,84,191,79.75f,182),0xf6a49c);
        Fill(g,P(80.5f,183.1f,84.1f,183.1f,87.8f,181.9f,89.7f,188,90.5f,191,86.8f,193,82.8f,193.4f,83,189.4f,81,186,80.5f,183.1f),0xffe2ab);
        Line(g,P(81,179.1f,83,184,85.6f,188.5f,89,188.9f),2.8f,0x47081b);
        Line(g,P(91.5f,195.3f,93.4f,201.7f,97,205.6f,98.1f,212.1f),2f,0x6a1829);
        Fill(g,P(83,200,89,201.5f,96.5f,207.6f,96.5f,212.8f,93,209.4f,87,209.7f,82.9f,210.4f,83,206.4f,84.1f,202.5f,83,200),0xe6857e);
    }
    static void Tip(Graphics g,float push){
        // The outer and inner roots coincide with the motionless knuckle.
        // Only the last joint extends, following exactly the lens displacement.
        float dx=.38f*push,dy=-2.85f*push;
        using(var outline=P(64.55f,209.9f,69,202,78.4f+dx,193.35f+dy,84.45f+dx,188.5f+dy,
                87.9f+dx,185.7f+dy,90.95f+dx,188+dy,90.95f+dx,192.1f+dy,
                91.1f+dx,199.3f+dy,84.3f,205.5f+dy*.33f,80.05f,211.6f)){
            using(var fill=new LinearGradientBrush(new PointF(75,197),new PointF(83.1f,207.7f),C(0xfff7f3),C(0xfbd6cb))){
                fill.WrapMode=WrapMode.TileFlipXY;g.FillPath(fill,outline);
            }
            Fill(g,P(86.85f+dx,201.5f+dy*.75f,89.25f+dx,198.05f+dy,90.0f+dx,195.2f+dy,89.9f+dx,191.9f+dy,
                89.1f+dx,197.35f+dy,81.65f,204.9f+dy*.2f,78.2f,210.7f,81.2f,210.55f,84.8f,204.2f,86.85f+dx,201.5f+dy*.75f),0xf2a59c,127);
            using(var ink=new Pen(C(0x2c0c17),2.14f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}) g.DrawPath(ink,outline);
        }
        Line(g,P(76.2f,212.6f,79.55f,211.85f,80.7f,211.5f,83.8f,211.65f),1.73f,0x481521);
    }
    static void DrawHardware(Graphics g,float push){
        var s=g.Save();
        g.TranslateTransform(.38f*push,-2.85f*push);
        Fill(g,P(208.15f,173.55f,209.1f,170.7f,214.95f,167.25f,217.7f,170.3f,
            217.55f,171.55f,211.35f,174.8f,208.9f,175.6f),0x4c0b18);
        Fill(g,P(208.5f,174.3f,211.1f,170.95f,214.3f,169.1f,216.5f,170.6f,
            213.35f,171.55f,211.75f,173.45f,208.5f,174.3f),0xda3746);
        Wire(g,Bridge(),4.2f,1.9f);
        Wire(g,Right());
        Wire(g,Left());
        // The left temple is mostly hidden by the upper lashes.
        Line(g,P(111.85f,169.9f,118.1f,170.7f,120,171.45f,122.4f,172.3f),1.75f,0x7a0d22,160);
        Line(g,P(88.5f,174.8f,87.4f,175.3f,82.7f,179.8f,82.7f,185.7f),2.3f,0x8a0a21,154);
        g.Restore(s);
        Tip(g,push);
    }
    internal StudyGlasses(Bitmap source){
        background=new Bitmap(320*AA,320*AA,PixelFormat.Format32bppPArgb);
        surface=new Bitmap(320*AA,320*AA,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(background)){
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var attr=new ImageAttributes()){
                attr.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(source,new Rectangle(0,0,320*AA,320*AA),0,0,320,320,GraphicsUnit.Pixel,attr);
            }
            g.ScaleTransform(AA,AA);Clean(g);
        }
    }
    static float Ease(float t,float a,float b){
        t=Math.Max(0,Math.Min(1,(t-a)/(b-a)));return t*t*(3-2*t);
    }
    public static float Amount(float p){
        return Ease(p,.02f,.18f)-.14f*Ease(p,.18f,.24f)+.047f*Ease(p,.24f,.30f);
    }
    public void Render(Graphics target,Rectangle region,float progress){
        using(var g=Graphics.FromImage(surface)){
            g.CompositingMode=CompositingMode.SourceCopy;
            g.DrawImageUnscaled(background,0,0);
            g.CompositingMode=CompositingMode.SourceOver;
            g.PixelOffsetMode=PixelOffsetMode.Half;g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(AA,AA);
            DrawHardware(g,Amount(progress));
        }
        var state=target.Save();
        target.PixelOffsetMode=PixelOffsetMode.Half;
        target.InterpolationMode=InterpolationMode.HighQualityBicubic;
        using(var attr=new ImageAttributes()){
            attr.SetWrapMode(WrapMode.TileFlipXY);
            target.DrawImage(surface,region,0,0,surface.Width,surface.Height,GraphicsUnit.Pixel,attr);
        }
        target.Restore(state);
    }
    public void Dispose(){background.Dispose();surface.Dispose();}
}
}
