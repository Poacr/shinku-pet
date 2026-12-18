using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Drawing.Text;

namespace ShinkuPet
{
    // The character, articulated arms, keyboard and mouse share one drawing space.
    internal sealed partial class GameDisplay : IDisposable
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

        internal sealed class Hand
        {
            internal PointF Position;
            internal string KeyName;
            private PointF start, end;
            private long began;
            private int duration,strike;
            public void Reset(PointF rest)
            {
                start=end=Position=rest;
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

        private static readonly PointF Home=new PointF(92,238);
        internal readonly Hand Left=new Hand();
        internal PointF MouseCenter { get; private set; }
        internal readonly Dictionary<string,RectangleF> Caps=new Dictionary<string,RectangleF>();
        private int revision=-1, generation=-1, costume=-1;
        private readonly CatHeadset accessory=new CatHeadset();
        private bool show,wearing,handMoving,faceMoving;
        private int lastFace;
        private float lastLift,lastTap;
        public bool Moving { get { return handMoving || faceMoving; } }

        public void Reset() { generation=-1; handMoving=faceMoving=false; }

        private void Row(string[] keys,int start,int end,float top,float height)
        {
            float total=0;
            for(int i=start;i<end;i++) total+=Weight(keys[i]);
            float x=15,avail=177-3.5f*(end-start-1);
            for(int i=start;i<end;i++)
            {
                float w=avail*Weight(keys[i])/total;
                Caps[keys[i]]=new RectangleF(x,top,w,height);
                x+=w+3.5f;
            }
        }

        private void Layout(GameInput board)
        {
            Caps.Clear();
            var keys=board.Profile.Keys;
            if(keys.Length<=4) Row(keys,0,keys.Length,251,40);
            else
            {
                int split=(keys.Length+1)/2;
                Row(keys,0,split,242,25);
                Row(keys,split,keys.Length,273,25);
            }
            Left.Reset(Home);
        }

        internal PointF Target(string key)
        {
            RectangleF r=Caps[key];
            return new PointF(r.X+r.Width/2,r.Y+8);
        }

        private void MoveHands(GameInput board,long t)
        {
            // The keyboard hand takes the most recent press and falls back to
            // the last held key. Chords stay illuminated independently.
            string key=board.Recent(0);
            handMoving=Left.Reach(key,key==null ? Home:Target(key),t,board.Strike(key));
            // Keep the mouse and the gripping fingers on one moving anchor.
            MouseCenter=new PointF(260+board.PadX*25,267+board.PadY*11);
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
        private static void Arm(Graphics g,int outfit,float sx,float sy,PointF target,bool left)
        {
            float sign=left?-1:1;
            float px=target.X,py=target.Y;
            float wx=px+sign*2,wy=py-15;
            float width=outfit==1?19:(outfit==2 || outfit==Art.Christmas)?25:29;
            float elbow=sx+sign*22+(wx-sx)*.39f;
            float bend=sy+(wy-sy)*.64f;
            Color edgeColor=Color.FromArgb(65,23,36);
            Color light=outfit==1?Color.FromArgb(255,244,229):Color.White;
            Color dark=outfit==1?Color.FromArgb(255,197,174):Color.FromArgb(210,176,205);
            if(outfit==Art.Christmas)
            {
                light=Color.FromArgb(216,39,64);
                dark=Color.FromArgb(117,9,44);
            }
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
                    Surface(g,path,Color.White,outfit==Art.Christmas ? Color.FromArgb(243,196,198):Color.FromArgb(211,177,205),1.55f);
                }
                using(var pen=new Pen(Color.FromArgb(175,129,159),1.4f))
                    g.DrawBezier(pen,-16,0,-8,-10,10,-10,16,-1);
                g.Restore(cuff);
            }
            if(!left) return;
            var save=g.Save();
            g.TranslateTransform(px,py);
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
            Box(g,new RectangleF(9,239,189,68),9,Color.FromArgb(170,94,117),Ink);
            Box(g,new RectangleF(9,235,189,68),9,Color.FromArgb(99,54,77),Ink);
            foreach(var item in Caps)
            {
                string name=item.Key;
                bool lit=show && b.Lit(name);
                RectangleF r=item.Value;
                bool touch=Left.KeyName==name && Left.Position.Y>=r.Y+4 && Math.Abs(Left.Position.X-Target(name).X)<6;
                if(touch) r.Y+=2;
                Key(g,r,show?ShortName(name):" ",lit);
            }
        }

        public bool Draw(Bitmap frame,Art art,int outfit,GameInput input,long t,bool labels,bool headset,float tap)
        {
            bool layout=generation!=input.Generation || show!=labels || costume!=outfit;
            // A quieter, subpixel breath during play. The desk stays grounded.
            float lift=(float)Math.Round(2.8*Math.Sin(t*.0019))*.25f;
            int face=input.Face.Frame(t);
            faceMoving=input.Face.Animating;
            if(!layout && wearing==headset && !handMoving && input.Revision==revision &&
               lift==lastLift && tap==lastTap && lastFace==face) return false;
            wearing=headset;
            if(layout) Layout(input);
            revision=input.Revision; generation=input.Generation; show=labels; costume=outfit;
            lastLift=lift; lastTap=tap; lastFace=face;
            MoveHands(input,t);
            float x=28, y=3+lift;
            using(var g=Graphics.FromImage(frame))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(frame.Width/320f,frame.Height/320f);
                if(outfit==Art.Christmas)
                {
                    // At the top of the breathing cycle the original fingers
                    // (y >= 249) still sit behind the desk, which starts at 226.
                    // Fit the smaller hat between the two ears over the band.
                    var body=art.TypingBody(outfit);
                    float top=y+43;
                    if(headset) accessory.Draw(g,body,true,x,top-16,Left.KeyName!=null,MouseActive(input));
                    else g.DrawImage(body,x+8,top,235,235);
                    SantaHat.Game(g,x,top,headset,tap);
                }
                else if(headset)
                    accessory.Draw(g,art.TypingBody(outfit),outfit==2,x,y,
                        Left.KeyName!=null,MouseActive(input));
                else g.DrawImage(art.TypingBody(outfit),x,y,251,251);
                if(face!=0) GameFace.Draw(g,outfit,headset,x,y,face);
                Desk(g);
                Keyboard(g,input);
                Mouse(g,input);
                float shoulders=y+(outfit==Art.Christmas?220:211);
                Arm(g,outfit,x+87,shoulders,Left.Position,true);
                Arm(g,outfit,x+174,shoulders,new PointF(MouseCenter.X,MouseCenter.Y-4),false);
                Grip(g,input);
            }
            return true;
        }

        public void Dispose()
        {
            accessory.Dispose();
            normal.Dispose(); tiny.Dispose(); centre.Dispose();
        }
    }
}
