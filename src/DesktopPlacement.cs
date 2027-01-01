using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed class DesktopFade
    {
        private long entered=-1, changed;
        private bool dim;
        private byte start=255;
        public byte Alpha { get; private set; }
        public bool Animating { get { return Alpha!=(dim ? 56 : 255); } }

        public DesktopFade() { Alpha=255; }

        public bool Update(bool hover,long t)
        {
            if(!hover) entered=-1;
            else if(entered<0) entered=t;
            bool target=hover && t-entered>=250;
            if(dim!=target) { dim=target; changed=t; start=Alpha; }
            if(!Animating) return false;
            double u=Math.Max(0,Math.Min(1,(t-changed)/260.0));
            byte next=(byte)Math.Round(start+((dim?56:255)-start)*u*(2-u));
            if(Alpha==next) return false;
            Alpha=next;
            return true;
        }
    }

    // Absolute coordinates in settings.ini remain usable by older releases.
    // Relative positions survive taskbar moves and monitor rearrangements.
    internal sealed class DesktopPositions
    {
        internal const string FileName="positions.tsv";
        private const string Header="ShinkuPet.Positions\t1";
        private const int Unit=1000000;
        private readonly Dictionary<string,Point> saved=new Dictionary<string,Point>();
        public string Preferred { get; private set; }
        public int Count { get { return saved.Count; } }
        internal static string Key(string display,Size size)
        {
            return display+"\t"+size.Width+"\t"+size.Height;
        }
        private static int Ratio(int distance,int range)
        {
            return range<=0 ? 0 : (int)Math.Round(Unit*Math.Max(0,Math.Min(1,distance/(double)range)));
        }
        public void Remember(string display,Size resolution,Rectangle work,Size frame,Point position,int margin,bool explicitMove)
        {
            string key=Key(display,resolution);
            if(!saved.ContainsKey(key) && saved.Count>=64)
                saved.Remove(saved.Keys.FirstOrDefault(k=>k.Split('\t')[0]!=Preferred) ?? saved.Keys.First());
            saved[key]=new Point(Ratio(position.X-work.Left+margin,work.Width-frame.Width+2*margin),
                Ratio(position.Y-work.Top,work.Height-frame.Height));
            if(explicitMove || Preferred==null) Preferred=display;
        }

        public Point Restore(string display,Size resolution,Rectangle work,Size frame,int margin)
        {
            Point ratio;
            if(!saved.TryGetValue(Key(display,resolution),out ratio))
                {
                string prior=saved.Keys.LastOrDefault(k=>k.StartsWith(display+"\t",StringComparison.Ordinal)) ??
                    saved.Keys.LastOrDefault(k=>k.StartsWith(Preferred+"\t",StringComparison.Ordinal));
                ratio=prior==null ? new Point(Unit,Unit) : saved[prior];
            }
            return new Point(work.Left-margin+(int)Math.Round(ratio.X/(double)Unit*Math.Max(0,work.Width-frame.Width+2*margin)),
                work.Top+(int)Math.Round(ratio.Y/(double)Unit*Math.Max(0,work.Height-frame.Height)));
        }

        public IEnumerable<string> Labels()
        {
            foreach(var row in saved)
            {
                string[] parts=row.Key.Split('\t');
                yield return parts[0].Replace(@"\\.\","")+"　"+parts[1]+" × "+parts[2]+"　"+
                    Math.Round(row.Value.X*100.0/Unit)+"% / "+Math.Round(row.Value.Y*100.0/Unit)+"%";
            }
        }

        public void Save(string path)
        {
            var lines=new List<string>{Header,Preferred ?? ""};
            lines.AddRange(saved.Select(row=>row.Key+"\t"+row.Value.X+"\t"+row.Value.Y));
            string tmp=path+".new";
            File.WriteAllLines(tmp,lines);
            if(File.Exists(path)) File.Replace(tmp,path,null);
            else File.Move(tmp,path);
        }

        public static DesktopPositions Load(string path)
        {
            if(!File.Exists(path) || new FileInfo(path).Length>65536)
                throw new InvalidDataException("请检查位置记录文件。");
            var lines=File.ReadAllLines(path);
            if(lines.Length<2 || lines.Length>66 || lines[0]!=Header)
                throw new InvalidDataException("位置记录格式不正确。");
            var result=new DesktopPositions();
            for(int i=2;i<lines.Length;i++)
            {
                var parts=lines[i].Split('\t');
                int w,h,x,y;
                if(parts.Length!=5 || parts[0].Length<1 || parts[0].Length>64 || parts[0].Any(char.IsControl) ||
                    !Int32.TryParse(parts[1],out w) || !Int32.TryParse(parts[2],out h) || w<=0 || h<=0 ||
                    !Int32.TryParse(parts[3],out x) || !Int32.TryParse(parts[4],out y) || x<0 || y<0 || x>Unit || y>Unit ||
                    result.saved.ContainsKey(Key(parts[0],new Size(w,h))))
                    throw new InvalidDataException("位置记录无法读取。");
                result.saved.Add(Key(parts[0],new Size(w,h)),new Point(x,y));
            }
            result.Preferred=lines[1].Length==0 ? null : lines[1];
            if(result.Preferred!=null && !result.saved.Keys.Any(k=>k.StartsWith(result.Preferred+"\t",StringComparison.Ordinal)))
                throw new InvalidDataException("位置记录缺少对应的显示器。");
            return result;
        }

        private static int SnapAxis(int p,int min,int max)
        {
            if(max-min<38) return p;
            return p-min<19 ? min+8 : max-p<19 ? max-8 : p;
        }
        public static Point Snap(Point p,Rectangle work,Size frame)
        {
            return new Point(SnapAxis(p.X,work.Left,work.Right-frame.Width),
                SnapAxis(p.Y,work.Top,work.Bottom-frame.Height));
        }
    }

    internal sealed partial class Pet
    {
        private readonly DesktopFade fade=new DesktopFade();
        private static readonly string PositionFile=Path.Combine(Preferences.Folder,DesktopPositions.FileName);
        private DesktopPositions positions=new DesktopPositions();
        private Point snapFrom,snapTo;
        private long snapStart=-1;
        private bool displayPending;

        private void StartPositionMemory()
        {
            if(smoke) return;
            try
            {
                if(File.Exists(PositionFile))
                {
                    positions=DesktopPositions.Load(PositionFile);
                    RestoreDisplay();
                }
            }
            catch(IOException) { }
            catch(InvalidDataException) { }
            catch(UnauthorizedAccessException) { }
            RecordPosition(false);
        }

        private void RecordPosition(bool explicitMove)
        {
            if(smoke) return;
            Point p=desktopPosition ?? (snapStart>=0 ? snapTo : Location);
            var screen=Screen.FromRectangle(new Rectangle(p,Size));
            positions.Remember(screen.DeviceName,screen.Bounds.Size,screen.WorkingArea,Size,p,prefs.Size/11,explicitMove);
        }

        private void RestoreDisplay()
        {
            displayPending=false;
            if(smoke || closing || positions.Count==0 || motion.Dragging) return;
            var screen=Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==positions.Preferred) ?? Screen.PrimaryScreen;
            if(screen==null) return;
            snapStart=-1;
            desktopPosition=null;
            Location=Fit(positions.Restore(screen.DeviceName,screen.Bounds.Size,screen.WorkingArea,Size,prefs.Size/11));
            KeepOnScreen();
            Wake();
        }

        private void DisplayChanged()
        {
            if(displayPending || smoke || closing || !IsHandleCreated || positions.Count==0) return;
            displayPending=true;
            BeginInvoke(new Action(RestoreDisplay));
        }

        private void Settle(long t)
        {
            if(!prefs.EdgeSnap || motion.Board.Active) return;
            snapFrom=Location;
            snapTo=DesktopPositions.Snap(Location,Screen.FromControl(this).WorkingArea,Size);
            if(snapTo!=snapFrom) snapStart=t;
        }

        private void StepSnap(long t)
        {
            if(snapStart<0) return;
            double u=Math.Max(0,Math.Min(1,(t-snapStart)/140.0));
            if(u>=1 || motion.Board.Active)
            {
                snapStart=-1;
                Location=snapTo;
                return;
            }
            Location=new Point(snapTo.X+(int)Math.Round((snapFrom.X-snapTo.X)*(1-u)*(1-u)),
                snapTo.Y+(int)Math.Round((snapFrom.Y-snapTo.Y)*(1-u)*(1-u)));
        }
    }
}
