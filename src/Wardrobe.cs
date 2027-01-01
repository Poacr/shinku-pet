using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Clip = ShinkuPet.WardrobePlayer.Clip;

namespace ShinkuPet
{
    internal sealed partial class Wardrobe : Form
    {
        internal static readonly string[] Names = { "日常装", "白裙", "私服", "自定义", "圣诞装" };
        // Persisted custom themes keep ID 3 even as more outfits are added.
        internal static readonly int[] Order = { 0, 1, 2, 4, 3 };

        private readonly Preferences draft=new Preferences();
        private readonly Art preview=new Art();
        private readonly Art source;
        private readonly WardrobePlayer player;
        private readonly Timer ticker=new Timer { Interval=32 };
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private readonly int equipped;
        private readonly Dictionary<int,Bitmap> cards=new Dictionary<int,Bitmap>();
        private readonly List<Control> dynamicRows=new List<Control>();
        private bool more, playing=true, repeat=true;
        private int category, index;
        private Clip[] clips;
        private double elapsed, rate=1;
        private long previous;
        private Tile play, loop, speed, settings;
        private Scene scene;
        private Scrubber slider;
        private Label actionName, counter, status;
        private bool stagedTheme;
        internal bool Imported { get { return stagedTheme && draft.Outfit==3; } }

        internal Wardrobe(Art live, Preferences prefs,bool right,Icon icon)
        {
            source=live;
            equipped=prefs.Outfit;
            if(live.HasCustom) preview.SetCustom(CloneTheme(live.Export(3)));
            draft.Outfit=equipped==3 && !preview.HasCustom ? 0 : equipped;
            draft.CasualGlasses=prefs.CasualGlasses;
            draft.CasualBeret=prefs.CasualBeret;
            draft.GameFacing=prefs.GameFacing;
            draft.ReverseDevices=prefs.ReverseDevices;
            draft.Headset=prefs.Headset;
            draft.Fixed=prefs.Fixed;
            player=new WardrobePlayer(preview,draft,right);
            Setup(icon);
            SelectClip(0,null,false);
            ticker.Tick+=delegate {
                long now=clock.ElapsedMilliseconds, delta=Math.Min(100,now-previous);
                previous=now;
                if(!playing || WindowState==FormWindowState.Minimized || !Visible || !Enabled) return;
                elapsed+=delta*rate;
                if(elapsed>=clips[index].Length)
                {
                    if(repeat) elapsed%=clips[index].Length;
                    else {elapsed=clips[index].Length; playing=false; Transport();}
                }
                RenderFrame();
            };
            Shown+=delegate {previous=clock.ElapsedMilliseconds; ticker.Start();};
        }

        internal void Apply(Preferences prefs)
        {
            prefs.Outfit=draft.Outfit;
            prefs.CasualGlasses=draft.CasualGlasses;
            prefs.CasualBeret=draft.CasualBeret;
            prefs.Headset=draft.Headset;
            prefs.GameFacing=draft.GameFacing;
            prefs.Fixed=draft.Fixed;
        }

        private static Dictionary<string,Bitmap> CloneTheme(Dictionary<string,Bitmap> images)
        {
            var copy=new Dictionary<string,Bitmap>();
            foreach(var image in images) copy[image.Key]=(Bitmap)image.Value.Clone();
            return copy;
        }

        internal Dictionary<string,Bitmap> CopyCustom()
        {
            if(!Imported) throw new InvalidOperationException("请先选中已导入的自定义主题。");
            return CloneTheme(preview.Export(3));
        }

        private void StageTheme(Dictionary<string,Bitmap> images)
        {
            preview.SetCustom(images);
            stagedTheme=true;
            InvalidateCard(3);
            draft.Outfit=3; more=false;
            SelectClip(0,null,false);
        }

        private const string ZipFilter="真红主题包 (*.zip)|*.zip";
        private void Import()
        {
            using(var file=new OpenFileDialog {Title="导入自定义主题",Filter=ZipFilter,RestoreDirectory=true})
            {
                if(file.ShowDialog(this)!=DialogResult.OK) return;
                try { StageTheme(ThemeFile.Load(file.FileName)); }
                catch(Exception e) {MessageBox.Show(this,e.Message,"导入主题",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
            }
        }

        private void Export()
        {
            using(var file=new SaveFileDialog {Title="导出所选装扮",FileName="真红_"+Names[draft.Outfit]+".zip",
                DefaultExt="zip",RestoreDirectory=true,Filter=ZipFilter})
            {
                if(file.ShowDialog(this)!=DialogResult.OK) return;
                try { ThemeFile.Export(file.FileName,preview.Export(draft.Outfit)); }
                catch(Exception e) {MessageBox.Show(this,e.Message,"导出装扮",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
            }
        }

        private void InvalidateCard(int id)
        {
            Bitmap old;
            if(cards.TryGetValue(id,out old)) {cards.Remove(id); old.Dispose();}
        }

        private Bitmap Card(int id)
        {
            Bitmap b;
            if(!cards.TryGetValue(id,out b))
            {
                // Use the same composition and scale as the live stage, including accessories.
                var motion=new Motion(42,draft);
                using(var renderer=new Renderer(preview,motion,112))
                {
                    renderer.Draw(id,1000);
                    cards[id]=b=(Bitmap)renderer.Frame.Clone();
                }
            }
            return b;
        }

        private void ResetDraft()
        {
            if(stagedTheme)
            {
                preview.SetCustom(source.HasCustom ? CloneTheme(source.Export(3)) : null);
                InvalidateCard(3);
                stagedTheme=false;
            }
            more=false; playing=repeat=true; rate=1;
            draft.Outfit=0; draft.Fixed=false;
            draft.CasualBeret=draft.CasualGlasses=draft.Headset=true;
            draft.GameFacing=Facing.Mode.Auto;
            SelectClip(0,null,false);
        }

        private void TryOn(int outfit)
        {
            string desired=clips[index].Key;
            draft.Outfit=outfit;
            int group=category;
            if(desired=="adjust" || desired=="study")
            {
                if(outfit==0) desired="study";
                else if(outfit==2 && draft.CasualGlasses) desired="adjust";
                else {group=0; desired="idle";}
            }
            SelectClip(group,desired,true);
        }

        private void SelectClip(int group,string key,bool keep)
        {
            double pos=keep && clips!=null ? elapsed/clips[index].Length : 0;
            if(preview.CasualBeret!=draft.CasualBeret || preview.CasualGlasses!=draft.CasualGlasses)
                InvalidateCard(2);
            preview.CasualGlasses=draft.CasualGlasses;
            preview.CasualBeret=draft.CasualBeret;
            category=group;
            clips=WardrobePlayer.Clips(draft.Outfit,group,draft.CasualGlasses);
            index=Math.Max(0,Array.FindIndex(clips,c=>c.Key==key));
            elapsed=pos*clips[index].Length;
            player.Select(clips[index]);
            scene.Game=group==2;
            scene.Heading=Names[draft.Outfit]+"　／　"+WardrobePlayer.Sections[group];
            actionName.Text=clips[index].Title;
            counter.Text=(index+1).ToString("00")+" / "+clips.Length.ToString("00");
            RenderFrame();
            PanelRows();
            previous=clock.ElapsedMilliseconds;
        }

        private void RefreshChoice() {SelectClip(category,clips[index].Key,true);}
        private void NextClip(int step)
        {
            SelectClip(category,clips[(index+step+clips.Length)%clips.Length].Key,false);
        }

        private void RenderFrame()
        {
            scene.Picture=player.Frame((int)elapsed);
            scene.Invalidate();
            slider.Value=elapsed/clips[index].Length;
            slider.Invalidate();
        }

        private void Transport()
        {
            play.Symbol=playing?"pause":"play"; play.AccessibleName=playing?"暂停":"播放";
            play.Invalidate();
            loop.On=repeat; loop.Invalidate();
            speed.Text=Rate(rate); speed.Invalidate();
        }

        private static string Rate(double n) {return n.ToString(System.Globalization.CultureInfo.InvariantCulture)+"×";}

        private void TogglePlay()
        {
            if(!playing && elapsed>=clips[index].Length) elapsed=0;
            playing=!playing;
            Transport();
        }

        private void Seek(double point)
        {
            playing=false;
            elapsed=point*clips[index].Length;
            RenderFrame();
            Transport();
        }

        private void PrivateWear(int y)
        {
            Toggle("贝雷帽","beret",460,y,draft.CasualBeret,delegate {draft.CasualBeret=!draft.CasualBeret; RefreshChoice();});
            Toggle("私服眼镜","glasses",789,y,draft.CasualGlasses,delegate {
                draft.CasualGlasses=!draft.CasualGlasses;
                if(!draft.CasualGlasses && clips[index].Key=="adjust") SelectClip(0,null,false);
                else RefreshChoice();
            });
        }

        private void Headset(int y)
        {
            Toggle("猫耳耳机","headphones",460,y,draft.Headset,delegate {
                draft.Headset=!draft.Headset;
                if(category!=2) SelectClip(2,null,false); else RefreshChoice();
            });
        }

        private void Direction(int y)
        {
            string[] captions={"自动","朝左","朝右"};
            for(int i=0;i<3;i++)
            {
                Facing.Mode choice=(Facing.Mode)i;
                Row(captions[i],780+i*62,y,58,34,delegate {
                    draft.GameFacing=choice;
                    if(category!=2) SelectClip(2,null,false); else RefreshChoice();
                },choice==draft.GameFacing);
            }
        }

        private void Grip(int y)
        {
            Toggle("固定握柄","gamepad-2",460,y,draft.Fixed,delegate {
                draft.Fixed=!draft.Fixed; SelectClip(draft.Fixed?3:0,null,false);
            });
        }

        private void SettingsRows()
        {
            Caption("外观与配饰",460,84,200,true);
            Caption(draft.Outfit==2?"私服 · 桌面和游戏共用":Names[draft.Outfit],700,84,260,false,true);
            int start=129;
            if(draft.Outfit==2) { PrivateWear(start); start+=50; }
            Headset(start);
            Caption("仅游戏模式",740,start+3,220,false,true);
            Caption("游戏朝向",460,start+55,140);
            Direction(start+51);
            Divider(start+106);
            Caption("手柄与播放",460,start+124,240,true);
            Grip(start+169);
            Caption("切换到握柄姿势",740,start+172,220,false,true);
            Toggle("循环播放","repeat",460,start+220,repeat,delegate {repeat=!repeat;PanelRows();});
            Caption("播放速度",460,start+274,240);
            int x=780;
            foreach(double value in new[]{.5,1,1.5})
            {
                double choice=value;
                Row(Rate(value),x,start+271,58,34,delegate {rate=choice;PanelRows();},rate==value); x+=62;
            }
        }

        private void ClosetRows()
        {
            Caption("选择装扮",460,80,200,true);
            Caption("已穿戴　"+Names[equipped],700,80,260,false,true);
            int count=preview.HasCustom?5:4;
            for(int i=0;i<count;i++)
            {
                int outfit=Order[i], cell=511/count;
                var card=Row(Names[outfit],460+cell*i,119,cell-9,132,delegate {TryOn(outfit);},outfit==draft.Outfit);
                card.Picture=Card(outfit);
            }
            Divider(310);
            for(int i=0;i<WardrobePlayer.Sections.Length;i++)
            {
                int group=i;
                var tab=Row(WardrobePlayer.Sections[i],460+i*102,264,95,46,delegate {SelectClip(group,null,false);},group==category);
                tab.Symbol=WardrobePlayer.Icons[i]; tab.Style=TileStyle.Tab;
            }
            for(int i=0;i<clips.Length;i++)
            {
                string key=clips[i].Key;
                Row(clips[i].Title,460+i%4*128,328+i/4*44,119,37,delegate { SelectClip(category,key,false); },index==i);
            }
            Divider(474);
            int y=draft.Outfit==2 && (category==2 || category==3)?490:510;
            if(category==2) {Headset(y); Direction(y);}
            else if(category==3) Grip(y);
            else if(draft.Outfit!=2 && draft.Outfit!=3)
            {
                Caption("专属动作",460,y+3,150);
                string key=draft.Outfit==0?"diary":draft.Outfit==1?"butterfly":"cocoa";
                string title=draft.Outfit==0?"写日记":draft.Outfit==1?"看蝴蝶":"热可可";
                Row(title+"  ›",862,y,99,35,delegate {SelectClip(4,key,false);},true);
            }
            if(draft.Outfit==2) PrivateWear(y==490 ? 532 : y);
        }

        private void PanelRows()
        {
            SuspendLayout();
            try
            {
                var focus=ActiveControl;
                string restore=focus!=null && dynamicRows.Contains(focus)?focus.AccessibleName:null;
                foreach(var c in dynamicRows) c.Dispose();
                dynamicRows.Clear();
                settings.Text=more?"返回衣橱":"试穿设置"; settings.On=more;
                if(more) SettingsRows(); else ClosetRows();
                status.Text=Imported?"主题已载入，应用后保存":stagedTheme?"未选中自定义，导入的主题不会保存":draft.Outfit==3 && category==2?
                    "自定义主题的游戏模式使用日常装":"仅试穿，应用后生效";
                Transport();
                if(restore!=null)
                {
                    var found=dynamicRows.Find(c=>c.AccessibleName==restore);
                    if(found!=null) found.Focus();
                }
            }
            finally {ResumeLayout(false);}
        }

        protected override bool ProcessCmdKey(ref Message msg,Keys keys)
        {
            if(keys==Keys.Escape && more) { more=false; PanelRows(); return true; }
            if(ActiveControl!=slider && (keys==Keys.Left || keys==Keys.Right))
            {
                NextClip(keys==Keys.Left?-1:1); return true;
            }
            return base.ProcessCmdKey(ref msg,keys);
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing)
            {
                ticker.Dispose();
                player.Dispose();
                preview.Dispose();
                foreach(var bitmap in cards.Values) bitmap.Dispose();
                cards.Clear();
                if(backdrop!=null) { backdrop.Dispose(); backdrop=null; }
                foreach(var font in fonts) font.Dispose();
                fonts.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
