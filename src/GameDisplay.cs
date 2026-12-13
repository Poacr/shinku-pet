using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace ShinkuPet
{
    // A click-through strip rendered into the existing bubble window.
    internal sealed class GameDisplay : IDisposable
    {
        private readonly float zoom;
        private readonly Font normal, title, tiny;
        private readonly StringFormat centre = new StringFormat {
            Alignment=StringAlignment.Center, LineAlignment=StringAlignment.Center,
            FormatFlags=StringFormatFlags.NoWrap, Trimming=StringTrimming.EllipsisCharacter
        };
        private int revision=-1, width;
        private bool show;
        public Bitmap Image { get; private set; }
        private static readonly Color Border=Color.FromArgb(255,214,210);
        private static readonly Color Hot=Color.FromArgb(224,52,92);
        private static readonly Color Gold=Color.FromArgb(255,207,104);
        private static readonly Color Ink=Color.FromArgb(84,42,65);
        private static readonly Color Ivory=Color.FromArgb(255,249,237);

        public GameDisplay(int size)
        {
            zoom=Math.Max(.84f,Math.Min(1.22f,size/222f));
            normal=new Font("Microsoft YaHei UI",13f,FontStyle.Bold,GraphicsUnit.Pixel);
            title=new Font("Microsoft YaHei UI",12.5f,FontStyle.Bold,GraphicsUnit.Pixel);
            tiny=new Font("Microsoft YaHei UI",11.5f,FontStyle.Bold,GraphicsUnit.Pixel);
        }

        private static void Box(Graphics g,RectangleF r,float radius,Color fill,Color stroke)
        {
            using(var shape=Renderer.Pill(r.X,r.Y,r.Width,r.Height,radius))
            using(var b=new SolidBrush(fill))
            {
                g.FillPath(b,shape);
                if(stroke.A>0) using(var p=new Pen(stroke,1.45f)) g.DrawPath(p,shape);
            }
        }

        private void Text(Graphics g,string s,Font font,RectangleF box,Color color)
        {
            using(var ink=new SolidBrush(color)) g.DrawString(s,font,ink,box,centre);
        }

        private void Key(Graphics g,RectangleF r,string label,bool on)
        {
            float y=r.Y;
            r.Y+=2;
            Box(g,r,6,on?Gold:Color.FromArgb(204,144,151),Color.Transparent);
            r.Y=y+(on?1.8f:0);
            Box(g,r,6,on?Hot:Ivory,on?Gold:Border);
            Font font=label.Length>3 || label[0]>255 && label.Length>1 ? tiny:normal;
            // Draw a key label as a unit. Even at the smallest pet size it
            // must not be ellipsized into another key's abbreviation.
            using(var ink=new SolidBrush(on?Color.White:Ink))
            {
                var state=g.Save();
                float measured=g.MeasureString(label,font,PointF.Empty,StringFormat.GenericTypographic).Width;
                g.TranslateTransform(r.X+r.Width/2,r.Y+r.Height/2);
                g.ScaleTransform(Math.Min(1,(r.Width-5)/Math.Max(1,measured)),1);
                g.DrawString(label,font,ink,PointF.Empty,centre);
                g.Restore(state);
            }
        }

        private static string ShortName(string key)
        {
            switch(key) {
                case "Backspace": return "Bksp";
                case "Caps Lock": return "Caps";
                case "Delete": return "Del";
                case "Insert": return "Ins";
                case "Num Enter": return "N↵";
                case "Space": return "空格";
                case "Enter": return "回车";
                case "NumLock": return "Num";
                default: return key.StartsWith("Num ",StringComparison.Ordinal)?"N"+key.Substring(4):key;
            }
        }

        private static float Weight(string key)
        {
            if (key=="Space" || key=="Enter") return 36;
            return Math.Min(60, Math.Max(26, ShortName(key).Length*7+10));
        }

        private void Row(Graphics g,GameInput input,int start,int end,int y)
        {
            float total=0;
            string[] keys=input.Profile.Keys;
            for(int i=start;i<end;i++) total+=Weight(keys[i]);
            float x=11;
            float usable=width-116-5*(end-start-1);
            for(int i=start;i<end;i++)
            {
                float w=usable*Weight(keys[i])/total;
                Key(g,new RectangleF(x,y,w,23),ShortName(keys[i]),input.Lit(keys[i]));
                x+=w+5;
            }
        }

        private void Mouse(Graphics g,GameInput m)
        {
            float x=width-92;
            using(var rule=new Pen(Color.FromArgb(95,255,207,201),1))
                g.DrawLine(rule,x-6,14,x-6,78);
            Key(g,new RectangleF(x,21,30,22),"侧2",m.Lit("x2"));
            Key(g,new RectangleF(x,49,30,22),"侧1",m.Lit("x1"));
            x+=36+m.X*2.5f;
            float y=12+m.Y*2.5f;
            var body=new RectangleF(x,y,44,68);
            Box(g,body,20,Color.FromArgb(254,225,221),Border);
            using(var path=Renderer.Pill(x,y,44,68,20))
            {
                var state=g.Save();
                g.SetClip(path);
                using(var b=new SolidBrush(m.Lit("left")?Hot:Ivory))
                {
                    g.FillRectangle(b,x,y,22,30);
                    b.Color=m.Lit("right")?Hot:Ivory;
                    g.FillRectangle(b,x+22,y,22,30);
                }
                using(var pen=new Pen(Ink,1.7f))
                {
                    g.DrawLine(pen,x+22,y,x+22,y+30);
                    g.DrawLine(pen,x,y+30,x+44,y+30);
                }
                g.Restore(state);
            }
            bool scroll=m.Lit("wheelUp")||m.Lit("wheelDown")||m.Lit("wheelLeft")||m.Lit("wheelRight");
            float up=m.Lit("wheelUp")?-4:m.Lit("wheelDown")?4:0;
            float across=m.Lit("wheelLeft")?-3:m.Lit("wheelRight")?3:0;
            Box(g,new RectangleF(x+18+across,y+9+up,8,14),4,
                m.Lit("middle")?Hot:scroll?Gold:Color.FromArgb(242,179,180),Ink);
            float cx=x+22,cy=y+48;
            using(var p=new Pen(Color.FromArgb(227,163,169),1.4f))g.DrawEllipse(p,cx-12,cy-12,24,24);
            using(var dot=new SolidBrush(Ink))
            {
                if (Math.Abs(m.X)+Math.Abs(m.Y)>.045)
                {
                    var saved=g.Save();
                    g.TranslateTransform(cx,cy);
                    g.RotateTransform((float)(Math.Atan2(m.Y,m.X)*180/Math.PI));
                    float r=6+5*(float)Math.Sqrt(m.X*m.X+m.Y*m.Y);
                    dot.Color=Hot;
                    g.FillPolygon(dot,new[]{new PointF(r,0),new PointF(-4,-6),new PointF(-1,0),new PointF(-4,6)});
                    g.Restore(saved);
                }
                else g.FillEllipse(dot,cx-2.7f,cy-2.7f,5.4f,5.4f);
            }
        }

        public bool Update(GameInput input,bool keys)
        {
            if(!input.Active) return false;
            if(revision==input.Revision && show==keys) return false;
            revision=input.Revision;
            show=keys;
            int count=keys?input.Profile.Keys.Length:0;
            width=count>=11?338:count>=7?300:264;
            int w=(int)Math.Ceiling(width*zoom),h=(int)Math.Ceiling(94*zoom);
            if(Image==null || Image.Width!=w)
            {
                if(Image!=null) Image.Dispose();
                Image=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            }
            using(var g=Graphics.FromImage(Image))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(zoom,zoom);
                Box(g,new RectangleF(2,2,width-4,90),17,Color.FromArgb(242,68,37,56),Border);
                float mid=(width-94)/2f;
                using(var b=new SolidBrush(Gold))
                {
                    float y=keys?16:34;
                    g.FillPolygon(b,new[]{new PointF(18,y-6),new PointF(20,y-2),new PointF(25,y),
                        new PointF(20,y+2),new PointF(18,y+6),new PointF(16,y+2),new PointF(11,y),new PointF(16,y-2)});
                }
                Text(g,input.Profile.Name,title,new RectangleF(27,keys?4:22,mid*2-41,23),Ivory);
                if(count>4)
                {
                    int split=(count+1)/2;
                    Row(g,input,0,split,28);
                    Row(g,input,split,count,58);
                }
                else if(count>0) Row(g,input,0,count,41);
                else Text(g,"已隐藏键位",tiny,new RectangleF(8,45,width-116,21),Border);
                Mouse(g,input);
            }
            return true;
        }

        public void Dispose()
        {
            if(Image!=null) Image.Dispose();
            normal.Dispose(); tiny.Dispose(); title.Dispose(); centre.Dispose();
        }
    }
}
