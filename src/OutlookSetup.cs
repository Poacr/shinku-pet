using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ShinkuPet
{
    internal sealed class OutlookSetup : Form
    {
        private const string Portal = "https://entra.microsoft.com/#view/Microsoft_AAD_RegisteredApps/ApplicationsListBlade";
        private static readonly Color Ink = Color.FromArgb(66,42,56);
        private static readonly Color Rose = Color.FromArgb(170,63,89);
        private static readonly Color Muted = Color.FromArgb(123,91,105);
        private static readonly Color Pink = Color.FromArgb(250,229,232);
        private readonly OutlookWatch watch;
        private readonly Timer timer = new Timer { Interval=300 };
        private readonly Panel manage=new Panel(), add=new Panel(), guide=new Panel();
        private readonly ListView accounts=new ListView();
        private readonly ComboBox nickname=new ComboBox { MaxLength=16 };
        private readonly TextBox client=new TextBox(), tenant=new TextBox();
        private readonly Label status;
        private readonly Button primary, secondary;
        private Panel page;

        public OutlookSetup(Bitmap mail, Icon icon, OutlookWatch watch)
        {
            this.watch=watch;
            SuspendLayout();
            Text="收件箱 · 真红桌宠";
            Icon=icon;
            Font=new Font("Microsoft YaHei UI",10f);
            FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=false;
            StartPosition=FormStartPosition.CenterScreen;
            AutoScaleMode=AutoScaleMode.None;
            BackColor=Color.FromArgb(255,249,245);
            ForeColor=Ink;
            ClientSize=new Size(590,462);
            Caption(this,"Outlook 新邮件提醒",20,15,408,38,16,true);
            Caption(this,"收件箱有新邮件时，真红会举起信封。首次连接跳过旧邮件。",22,57,437,24);
            Caption(this,"约每 30 秒检查一次，使用收件箱编号、邮件编号和收件时间。",22,83,437,22,9.5f);
            Caption(this,"不读取邮件正文，也不会发送邮件。",22,106,437,22,9.5f);
            Controls.Add(new PictureBox { Image=mail, SizeMode=PictureBoxSizeMode.Zoom,
                Bounds=new Rectangle(454,13,116,116), TabStop=false });
            Controls.Add(new Panel { Bounds=new Rectangle(24,142,542,1), BackColor=Color.FromArgb(235,204,209) });

            foreach(var panel in new[]{manage,add,guide})
            {
                panel.Bounds=new Rectangle(24,156,542,198);
                Controls.Add(panel);
            }
            Caption(manage,"已添加的邮箱",0,0,200,29,11,true);
            Caption(manage,"重新添加同一邮箱可更新授权。",249,0,293,29,9.5f).TextAlign=ContentAlignment.MiddleRight;
            accounts.Bounds=new Rectangle(0,37,542,160);
            accounts.View=View.Details;
            accounts.FullRowSelect=true;
            accounts.HideSelection=accounts.MultiSelect=false;
            accounts.ForeColor=Ink;
            accounts.ShowItemToolTips=true;
            accounts.HeaderStyle=ColumnHeaderStyle.Nonclickable;
            accounts.BorderStyle=BorderStyle.FixedSingle;
            accounts.AccessibleName="邮箱及连接状态";
            accounts.Columns.Add("邮箱昵称",145);
            accounts.Columns.Add("连接状态",367);
            manage.Controls.Add(accounts);

            Caption(add,"添加邮箱",0,0,160,29,11,true);
            Link(add,"配置步骤",306,88,delegate { ShowPage(guide); });
            Link(add,"前往微软注册 ↗",400,142,OpenPortal);
            nickname.Items.AddRange(new[]{"个人邮箱","学校邮箱"});
            Field(nickname,"邮箱昵称",45);
            Field(client,"应用程序（客户端）ID",86);
            Field(tenant,"目录（租户）ID  ·  选填",127);
            Caption(add,"支持组织和个人账户的应用可共用，目录 ID 留空。单租户应用请填写目录 ID。",0,166,542,30,9.5f);

            Caption(guide,"首次注册微软应用",0,0,393,26,11,true);
            Link(guide,"前往微软注册 ↗",400,142,OpenPortal);
            string[] steps={
                "打开 Microsoft Entra 的「应用注册」，选择「新注册」，名称填「真红桌宠」。",
                "选择「任何组织目录中的帐户和个人 Microsoft 帐户」，然后注册。",
                "在「身份验证」中添加「移动和桌面应用程序」，重定向 URI 填 http://localhost",
                "在「API 权限」中添加 Microsoft Graph 的委托权限 Mail.ReadBasic。",
                "在「概述」复制应用程序（客户端）ID。回到这里，分别登录个人和学校邮箱。"
            };
            for(int i=0;i<steps.Length;i++)
            {
                Caption(guide,(i+1).ToString(),0,34+i*33,24,28,10,true).ForeColor=Rose;
                Caption(guide,steps[i],26,34+i*33,516,28,9.5f);
            }
            status=Caption(this,"",24,357,542,50);
            status.ForeColor=Rose;
            status.AutoEllipsis=true;
            primary=ActionButton(424,142,true);
            secondary=ActionButton(24,174,false);
            var close=ActionButton(322,90,false);
            close.Text="关闭";
            close.DialogResult=DialogResult.Cancel;
            CancelButton=close;
            AcceptButton=primary;
            primary.Click+=delegate {
                if(watch.SigningIn) return;
                if(page==manage) BeginAdd();
                else if(page==guide) ShowPage(add);
                else Connect();
            };
            secondary.Click+=delegate {
                if(watch.SigningIn) watch.CancelLogin();
                else if(page==manage) Disconnect();
                else ShowPage(manage);
                UpdateState();
            };
            accounts.SelectedIndexChanged+=delegate { if(page==manage) secondary.Enabled=accounts.SelectedItems.Count>0; };
            timer.Tick+=delegate { UpdateState(); };
            if(watch.Accounts.Count==0) BeginAdd();
            else ShowPage(manage);
            UpdateState();
            using(var screen=Graphics.FromHwnd(IntPtr.Zero))
            {
                float scale=screen.DpiX/96f;
                Scale(new SizeF(scale,screen.DpiY/96f));
                foreach(ColumnHeader col in accounts.Columns) col.Width=(int)(col.Width*scale);
            }
            ResumeLayout(false);
            timer.Start();
        }

        private Label Caption(Control parent,string text,int x,int y,int w,int h,float size=10,bool bold=false)
        {
            var label=new Label { Text=text, Bounds=new Rectangle(x,y,w,h), UseMnemonic=false,
                ForeColor=bold || size>=10 ? Ink : Muted, TextAlign=ContentAlignment.MiddleLeft,
                Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular) };
            parent.Controls.Add(label);
            return label;
        }

        private void Link(Control parent,string text,int x,int width,Action handler)
        {
            var link=new LinkLabel { Text=text, Bounds=new Rectangle(x,0,width,28),
                LinkColor=Rose, ActiveLinkColor=Ink, TextAlign=ContentAlignment.MiddleRight,
                LinkBehavior=LinkBehavior.HoverUnderline };
            link.LinkClicked+=delegate { handler(); };
            parent.Controls.Add(link);
        }

        private void Field(Control field,string name,int y)
        {
            Caption(add,name,0,y,163,26);
            field.AccessibleName=name;
            field.Bounds=new Rectangle(166,y,376,26);
            field.ForeColor=Ink;
            add.Controls.Add(field);
        }

        private Button ActionButton(int x,int width,bool filled)
        {
            var button=new Button { Bounds=new Rectangle(x,403,width,39), Cursor=Cursors.Hand,
                BackColor=filled?Rose:Pink, ForeColor=filled?Color.White:Rose,
                FlatStyle=FlatStyle.Flat, Font=new Font(Font,FontStyle.Bold) };
            button.FlatAppearance.BorderSize=0;
            Controls.Add(button);
            return button;
        }

        private void OpenPortal()
        {
            try { Process.Start(new ProcessStartInfo(Portal) { UseShellExecute=true }); }
            catch(System.ComponentModel.Win32Exception) { MessageBox.Show(this,"请在浏览器打开 entra.microsoft.com，搜索「应用注册」。",Text); }
        }

        private void ShowPage(Panel next)
        {
            page=next;
            manage.Visible=page==manage;
            add.Visible=page==add;
            guide.Visible=page==guide;
            UpdateButtons();
        }

        private void BeginAdd()
        {
            nickname.Text=!watch.Accounts.Any(a=>a.Label=="个人邮箱") ? "个人邮箱" :
                !watch.Accounts.Any(a=>a.Label=="学校邮箱") ? "学校邮箱" : "邮箱 "+(watch.Accounts.Count+1);
            client.Text=watch.ClientId;
            tenant.Text=watch.Tenant=="common" ? "" : watch.Tenant;
            ShowPage(add);
            if(client.Text.Length==0) client.Focus();
            else nickname.Focus();
        }

        private void Connect()
        {
            Guid id;
            string directory=tenant.Text.Trim().ToLowerInvariant();
            if(directory.Length==0) directory="common";
            if(nickname.Text.Trim().Length==0) { Alert("请给邮箱起一个昵称。",nickname); return; }
            if(!Guid.TryParse(client.Text.Trim(),out id) || id==Guid.Empty)
            {
                Alert("请填写应用程序（客户端）ID。可点「配置步骤」查看获取方式。",client);
                return;
            }
            if(directory!="common" && directory!="consumers" && directory!="organizations")
            {
                Guid tenantId;
                if(!Guid.TryParse(directory,out tenantId) || tenantId==Guid.Empty)
                {
                    Alert("请填写目录（租户）ID，或将此栏留空。",tenant);
                    return;
                }
                directory=tenantId.ToString();
            }
            watch.Connect(nickname.Text.Trim(),id.ToString(),directory);
            UpdateState();
        }

        private void Alert(string message,Control field)
        {
            MessageBox.Show(this,message,Text,MessageBoxButtons.OK,MessageBoxIcon.Information);
            field.Focus();
        }

        private void Disconnect()
        {
            if(accounts.SelectedItems.Count==0) return;
            var account=(OutlookAccount)accounts.SelectedItems[0].Tag;
            if(MessageBox.Show(this,"断开「"+account.Label+"」并清除本机保存的授权？邮件不会被删除。",
                Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.OK)
                watch.Disconnect(account);
        }

        private void UpdateState()
        {
            bool changed=accounts.Items.Count!=watch.Accounts.Count;
            for(int i=0;i<watch.Accounts.Count;i++)
            {
                var account=watch.Accounts[i];
                if(i>=accounts.Items.Count) accounts.Items.Add(new ListViewItem(new[]{"",""}));
                var item=accounts.Items[i];
                if(item.Tag!=account) { item.Tag=account; changed=true; }
                if(item.Text!=account.Label) item.Text=account.Label;
                if(item.SubItems[1].Text!=account.Status)
                {
                    item.SubItems[1].Text=account.Status;
                    item.ToolTipText=account.Label+" · "+account.Status;
                }
            }
            while(accounts.Items.Count>watch.Accounts.Count) accounts.Items.RemoveAt(accounts.Items.Count-1);
            if(changed && watch.Accounts.Count>0 && !watch.SigningIn && page==add) ShowPage(manage);
            else UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool pending=watch.SigningIn;
            add.Enabled=!pending;
            primary.Enabled=!pending;
            primary.BackColor=pending ? Pink : Rose;
            primary.Text=page==manage ? "添加邮箱" : page==guide ? "返回填写" : pending ? "等待登录…" : "登录并添加";
            secondary.Visible=pending || page==manage || (page==add && accounts.Items.Count>0);
            secondary.Text=pending ? "取消登录" : page==manage ? "断开并清除本机授权" : "返回邮箱列表";
            secondary.Enabled=page!=manage || accounts.SelectedItems.Count>0;
            status.Text=page==guide ? "只需公开的应用 ID。请勿创建或粘贴客户端密钥。" :
                !String.IsNullOrEmpty(watch.Status) ? watch.Status :
                page==manage ? "选中邮箱即可单独断开。其他邮箱会继续接收提醒。" : "登录将在微软网页中完成。请勿在这里输入密码或密钥。";
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            if(watch.SigningIn) watch.CancelLogin();
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
