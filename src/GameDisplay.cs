using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Drawing.Text;

namespace ShinkuPet
{
    // The character, articulated arms, keyboard and mouse share one drawing space.
    internal sealed class GameDisplay : IDisposable
    {
        private readonly Font normal, tiny;
        private readonly StringFormat centre = new StringFormat {
            Alignment=StringAlignment.Center, LineAlignment=StringAlignment.Center,
            FormatFlags=StringFormatFlags.NoWrap, Trimming=StringTrimming.EllipsisCharacter
        };
        private static readonly Color Border=Color.FromArgb(255,214,210);
        private static readonly Color Hot=Color.FromArgb(224,52,92);
        private static readonly Color Gold=Color.FromArgb(255,207,104);
        private static readonly Color Ink=Color.FromArgb(84,42,65);
        private static readonly Color Ivory=Color.FromArgb(255,249,237);

        public GameDisplay()
        {
            normal=new Font("Microsoft YaHei UI",14f,FontStyle.Bold,GraphicsUnit.Pixel);
            tiny=new Font("Microsoft YaHei UI",12.5f,FontStyle.Bold,GraphicsUnit.Pixel);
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

        private void Mouse(Graphics g,GameInput m)
        {
            float x=232;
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

        internal sealed class Hand
        {
            internal PointF Position;
            internal string KeyName;
            private PointF start, end;
            private long began;
            private int duration,strike;
            public void Home(float x)
            {
                start=end=Position=new PointF(x,244);
                KeyName=null;
                duration=strike=0;
            }
            public bool Reach(string key, PointF goal, long t,int serial)
            {
                if(key!=KeyName || end!=goal || strike!=serial)
                {
                    start=Position; end=goal; began=t; KeyName=key; strike=serial;
                    duration=key==null ? 112 : 58;
                }
                if(duration==0 || t-began>=duration) { Position=end; return false; }
                float u=Math.Max(0,(float)(t-began)/duration);
                float ease=u*u*(3-2*u);
                Position=new PointF(start.X+(end.X-start.X)*ease,
                    start.Y+(end.Y-start.Y)*ease-8*(float)Math.Sin(u*Math.PI));
                return true;
            }
        }

        internal readonly Hand Left=new Hand(), Right=new Hand();
        internal readonly Dictionary<string,RectangleF> Caps=new Dictionary<string,RectangleF>();
        private int revision=-1, generation=-1, costume=-1;
        private bool show;
        private float lastLift;
        private readonly string[] blanks={"1","2","3","4","5","6","7","8","9","0"};
        public bool Moving {get;private set;}

        public void Reset() { generation=-1; Moving=false; }

        private void Row(string[] keys,int start,int end,float top,float height)
        {
            float total=0;
            for(int i=start;i<end;i++) total+=Weight(keys[i]);
            float x=13,avail=218-4.5f*(end-start-1);
            for(int i=start;i<end;i++)
            {
                float w=avail*Weight(keys[i])/total;
                Caps[keys[i]]=new RectangleF(x,top,w,height);
                x+=w+4.5f;
            }
        }

        private void Layout(GameInput board,bool labels)
        {
            Caps.Clear();
            var keys=labels?board.Profile.Keys:blanks;
            if(keys.Length<=4) Row(keys,0,keys.Length,256,39);
            else
            {
                int split=(keys.Length+1)/2;
                Row(keys,0,split,247,25);
                Row(keys,split,keys.Length,278,25);
            }
            Left.Home(75); Right.Home(175);
        }

        internal PointF Target(string key)
        {
            RectangleF r=Caps[key];
            return new PointF(r.X+r.Width/2,r.Y+8);
        }

        private void MoveHands(GameInput board,long t)
        {
            string l=null,r=null,first=board.Recent(0);
            if (show && first!=null)
            {
                float primary=Target(first).X;
                if(primary<122) l=first; else r=first;
                // A chord can use both hands. Keep the nearer hand on the most
                // recent key when adjacent fingers would overlap or cross.
                for(int i=1;board.Recent(i)!=null;i++)
                {
                    string other=board.Recent(i);
                    float next=Target(other).X;
                    if(Math.Abs(primary-next)<32 || Math.Min(primary,next)>147 || Math.Max(primary,next)<100) continue;
                    l=primary<next ? first:other; r=l==first ? other:first;
                    break;
                }
            }
            else if (!show && first!=null) l="2";
            PointF a=l==null ? new PointF(75,244):Target(l);
            PointF b=r==null ? new PointF(175,244):Target(r);
            if(a.X+36>b.X)
            {
                if(l==null) a.X=b.X-36;
                else if(r==null) b.X=a.X+36;
            }
            Moving=Left.Reach(l,a,t,board.Strike(show?l:first)) | Right.Reach(r,b,t,board.Strike(r));
        }

        private static void Surface(Graphics g,GraphicsPath path,Color light,Color shade,float line)
        {
            RectangleF bounds=path.GetBounds();
            using(var fill=new LinearGradientBrush(bounds,light,shade,90f))
            using(var pen=new Pen(Color.FromArgb(65,23,36),line))
            {
                pen.LineJoin=LineJoin.Round;
                g.FillPath(fill,path); g.DrawPath(pen,path);
            }
        }

        // Curved tapered sleeve from the shoulder to a cuff just behind the
        // knuckles. The index finger's lowest point is exactly the key target.
        private static void Arm(Graphics g,int outfit,float sx,float sy,Hand hand,bool left)
        {
            float sign=left?-1:1;
            float px=hand.Position.X,py=hand.Position.Y;
            float wx=px+sign*2,wy=py-15;
            float width=outfit==1?19:outfit==2?25:29;
            float elbow=sx+sign*22+(wx-sx)*.39f;
            float bend=sy+(wy-sy)*.64f;
            Color edgeColor=Color.FromArgb(65,23,36);
            Color light=outfit==1?Color.FromArgb(255,244,229):Color.White;
            Color dark=outfit==1?Color.FromArgb(255,197,174):Color.FromArgb(210,176,205);
            using(var arm=new GraphicsPath())
            using(var gradient=new LinearGradientBrush(new PointF(sx,sy-10),new PointF(wx,wy+10),light,dark))
            using(var edge=new Pen(edgeColor,width+3.7f))
            using(var fabric=new Pen(gradient,width))
            {
                arm.AddBezier(sx,sy,elbow,sy+4,elbow,bend,wx,wy);
                edge.StartCap=edge.EndCap=fabric.StartCap=fabric.EndCap=LineCap.Round;
                g.DrawPath(edge,arm);
                g.DrawPath(fabric,arm);
            }
            if(outfit!=1)
            {
                var cuff=g.Save();
                g.TranslateTransform(wx,wy);
                g.RotateTransform(Math.Max(-37,Math.Min(37,(sx-wx)*.65f)));
                using(var path=new GraphicsPath())
                {
                    path.AddBezier(-17,4,-24,-19,20,-22,17,4);
                    path.AddBezier(17,4,11,14,-9,15,-17,4);
                    Surface(g,path,Color.White,Color.FromArgb(211,177,205),1.55f);
                }
                using(var pen=new Pen(Color.FromArgb(175,129,159),1.4f))
                    g.DrawBezier(pen,-16,0,-8,-10,10,-10,16,-1);
                g.Restore(cuff);
            }
            var save=g.Save();
            g.TranslateTransform(px,py);
            if(!left) g.ScaleTransform(-1,1);
            using(var paw=new GraphicsPath())
            {
                paw.AddBezier(-16,-11,-16,-27,8,-29,15,-15);
                paw.AddBezier(15,-15,20,-6,13,-3,10,-7);
                paw.AddBezier(10,-7,11,-2,6,0,4,-4);
                paw.AddBezier(4,-4,3,1,-4,2,-6,-4);
                paw.AddBezier(-6,-4,-10,-1,-16,-3,-16,-11);
                paw.CloseFigure();
                Surface(g,paw,Color.FromArgb(255,249,233),Color.FromArgb(255,207,190),1.9f);
            }
            using(var ink=new Pen(Color.FromArgb(137,67,71),1.25f))
            {
                ink.StartCap=ink.EndCap=LineCap.Round;
                g.DrawLine(ink,-6,-4,-7,-10);
                g.DrawLine(ink,4,-4,3,-10);
                g.DrawLine(ink,10,-7,9,-11);
            }
            g.Restore(save);
        }

        private void Keyboard(Graphics g,GameInput b)
        {
            Box(g,new RectangleF(2,237,240,81),13,Ivory,Ivory);
            Box(g,new RectangleF(5,239,234,76),10,Color.FromArgb(188,115,122),Ink);
            Box(g,new RectangleF(5,237,234,73),10,Color.FromArgb(100,54,66),Ink);
            foreach(var item in Caps)
            {
                string name=item.Key;
                bool lit=show && b.Lit(name);
                RectangleF r=item.Value;
                bool touch=(Left.KeyName==name && Left.Position.Y>=r.Y+4 && Math.Abs(Left.Position.X-Target(name).X)<6)
                        || (Right.KeyName==name && Right.Position.Y>=r.Y+4 && Math.Abs(Right.Position.X-Target(name).X)<6);
                if(touch) r.Y+=2;
                Key(g,r,show?ShortName(name):" ",lit);
            }
            var save=g.Save();
            g.TranslateTransform(34,231);
            g.ScaleTransform(.91f,.98f);
            Mouse(g,b);
            g.Restore(save);
        }

        public bool Draw(Bitmap frame,Art art,int outfit,GameInput input,long t,bool labels)
        {
            bool layout=generation!=input.Generation || show!=labels || costume!=outfit;
            float lift=(float)Math.Round(1.35*Math.Sin(t*.0028));
            if(!layout && !Moving && input.Revision==revision && lift==lastLift) return false;
            if(layout) Layout(input,labels);
            revision=input.Revision; generation=input.Generation; show=labels; costume=outfit;
            lastLift=lift;
            MoveHands(input,t);
            float x=5+input.X*4, y=3+lift+input.Y*2;
            using(var g=Graphics.FromImage(frame))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(frame.Width/320f,frame.Height/320f);
                g.DrawImage(art.TypingBody(outfit),x,y,251,251);
                Keyboard(g,input);
                Arm(g,outfit,x+87,y+211,Left,true);
                Arm(g,outfit,x+174,y+211,Right,false);
            }
            return true;
        }

        public void Dispose()
        {
            normal.Dispose(); tiny.Dispose(); centre.Dispose();
        }
    }
}
