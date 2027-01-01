using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal static class WardrobeTests
    {
        private static Button ButtonOf(Wardrobe window,string title)
        {
            return window.Controls.OfType<Button>().SingleOrDefault(b=>b.Text==title);
        }

        internal static void Run()
        {
            var monitor=new Rectangle(-1920,0,1920,1080);
            if(!WardrobePlayer.AutoRight(new Point(-1800,250),monitor,false) ||
               WardrobePlayer.AutoRight(new Point(-80,250),monitor,true) ||
               !WardrobePlayer.AutoRight(new Point(-960,250),monitor,true))
                throw new Exception("Wardrobe facing must use current position");
            var live=new Preferences {Outfit=2,CasualGlasses=true,CasualBeret=true,GameFacing=Facing.Mode.Auto};
            using(var art=new Art())
            {
                using(var wardrobe=new Wardrobe(art,live,false,null))
                {
                    if(!Screen.FromPoint(Cursor.Position).WorkingArea.Contains(wardrobe.Bounds))
                        throw new Exception("Wardrobe extends outside its monitor");
                    // The dialog can be constructed without showing a window in CI.
                    if(ButtonOf(wardrobe,"贝雷帽")==null || ButtonOf(wardrobe,"私服眼镜")==null)
                        throw new Exception("Missing casual-only toggles");
                    var copy=new Preferences {Size=400,Keyboard=true};
                    wardrobe.Apply(copy);
                    if(copy.Outfit!=2 || !copy.CasualBeret || !copy.CasualGlasses || copy.GameFacing!=Facing.Mode.Auto ||
                        copy.Size!=400 || !copy.Keyboard) throw new Exception("Wardrobe changed unrelated settings");
                    wardrobe.CheckThemeStaging();
                }
                if(!live.CasualGlasses || !live.CasualBeret || !art.CasualGlasses || !art.CasualBeret)
                    throw new Exception("Preview changed the desktop");
                using(var player=new WardrobePlayer(art,live,false))
                {
                    int tested=0;
                    foreach(int id in new[]{0,1,2,4})
                    {
                        live.Outfit=id;
                        VerifyRoutes(player,id);
                        for(int style=0; style<(id==2?4:1); ++style)
                        {
                            art.CasualGlasses=live.CasualGlasses=(style&1)==0;
                            art.CasualBeret=live.CasualBeret=(style&2)==0;
                            for(int group=0;group<WardrobePlayer.Sections.Length;++group)
                            {
                                var clips=WardrobePlayer.Clips(id,group,live.CasualGlasses);
                                if(clips.Length==0 || clips.Length>12 || clips.Select(c=>c.Key).Distinct().Count()!=clips.Length)
                                    throw new Exception("Empty, duplicate or overflowing wardrobe category");
                                if(id==2 && group==4 && clips.Any(c=>c.Key=="adjust")!=live.CasualGlasses)
                                    throw new Exception("Adjustment and glasses must match");
                                foreach(var clip in clips)
                                {
                                    player.Select(clip);
                                    var frame=player.Frame(clip.Length/3);
                                    if(frame.Width!=320 || frame.Height!=320 || frame.GetPixel(160,180).A==0)
                                        throw new Exception("Empty trial frame "+id+" "+clip.Key);
                                    if(clip.Key=="game" || clip.Key=="adjust" || clip.Key=="study")
                                    {
                                        player.Frame(clip.Length);
                                        player.Frame(0);
                                    }
                                    tested++;
                                }
                            }
                        }
                    }
                    Console.WriteLine("Wardrobe preview rendered "+tested+" outfit / accessory clips.");
                }
            }
        }

        private static void VerifyRoutes(WardrobePlayer player,int id)
        {
            var clips=WardrobePlayer.Clips(id,4,true);
            player.Select(clips.Single(c=>c.Key=="feather"));
            using(var left=(Bitmap)player.Frame(1100).Clone())
            {
                player.Select(clips.Single(c=>c.Key=="featherRight"));
                using(var right=(Bitmap)player.Frame(1100).Clone())
                {
                    player.Frame(1600);
                    var replay=player.Frame(1100);
                    int leftCount=0,rightCount=0;
                    for(int y=0;y<320;y+=2)
                    for(int x=0;x<320;x+=2)
                    {
                        if(right.GetPixel(x,y)!=replay.GetPixel(x,y))
                            throw new Exception("Feather route changed after seeking");
                        if(left.GetPixel(x,y)==right.GetPixel(x,y)) continue;
                        if(x<95)leftCount++;
                        if(x>225)rightCount++;
                    }
                    if(leftCount<10 || rightCount<10) throw new Exception("Missing feather route for "+id);
                }
            }
        }
    }

    internal sealed partial class Wardrobe
    {
        internal void CheckThemeStaging()
        {
            StageTheme(CloneTheme(source.Export(0)));
            if(!Imported) throw new Exception("Missing staged theme");
            TryOn(1);
            if(Imported || source.HasCustom) throw new Exception("Unselected theme would overwrite live data");
            TryOn(3);
            if(!Imported) throw new Exception("Re-selected theme lost");
            ResetDraft();
            if(Imported || preview.HasCustom || source.HasCustom) throw new Exception("Reset did not discard import");
        }
    }
}
