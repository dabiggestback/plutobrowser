using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace PlutoBrowser
{
    public class BrowserTab
    {
        public WebView2 WebView { get; set; }
        public string   Title   { get; set; } = "New Tab";
        public string   Url     { get; set; } = "";
    }

    public static class W32
    {
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern int  SendMessage(IntPtr h, int msg, int w, int l);
        public const int WM_NCLBUTTONDOWN = 0xA1, HT_CAPTION = 0x2;
        public const string BACK    = "\uE72B", FORWARD = "\uE72A", REFRESH = "\uE72C",
                            STOP    = "\uE711", HOME    = "\uE80F", STAR    = "\uE734",
                            STARFIL = "\uE735", SUN     = "\uE706", MOON    = "\uE708",
                            MORE    = "\uE712", LOCK    = "\uE72E", ADD     = "\uE710",
                            CLOSE   = "\uE8BB", MIN     = "\uE921", MAX     = "\uE922",
                            RESTORE = "\uE923", SHIELD  = "\uEA18", SHIELDX = "\uE785";
    }

    // ══════════════════════════════════════════════════════════════════════
    //  CHROME PANEL
    // ══════════════════════════════════════════════════════════════════════
    public class Chrome : UserControl
    {
        private const int TR=36, TL=46, TW=190, TH=28, TP=6, BS=32, BG=2, WW=44;

        public Color Bg, Act, Inact, Acc, Tx, Sub, Inp, Bdr, Hov;
        public bool  IsMax;
        public string RefIco=W32.REFRESH, StarIco=W32.STAR, ThemeIco=W32.SUN;
        public string ShieldIco=W32.SHIELD;
        public Color  ShieldCol=Color.FromArgb(72,199,110);

        private List<BrowserTab> _tabs;
        private int _active;
        private string _url = "";
        private int _hTab=-1, _hBtn=-1;
        private TextBox _urlBox;

        public event Action<int>    TabClick, TabClose;
        public event Action         NewTab, Back, Forward, Refresh, Home, Bookmark, AdBlock, Theme;
        public event Action<string> Go;
        public event Action<Point>  Menu;
        public event Action         WinMin, WinMax, WinClose;

        public Chrome(List<BrowserTab> tabs, int active)
        {
            _tabs=tabs; _active=active;
            DoubleBuffered=true; Height=TR+TL;
            _urlBox=new TextBox
            {
                BorderStyle=BorderStyle.None,
                Font=new Font("Segoe UI",11f),
                Visible=false
            };
            _urlBox.KeyDown+=(s,e)=>{
                if(e.KeyCode==Keys.Enter){ e.SuppressKeyPress=true; Go?.Invoke(_urlBox.Text); HideUrl(); }
                if(e.KeyCode==Keys.Escape) HideUrl();
            };
            _urlBox.LostFocus+=(s,e)=>HideUrl();
            Controls.Add(_urlBox);
            MouseMove  +=(s,e)=>OnMov(e);
            MouseLeave +=(s,e)=>{ _hTab=-1; _hBtn=-1; Invalidate(); };
            MouseClick +=(s,e)=>OnClk(e);
            MouseDown  +=(s,e)=>OnDwn(e);
        }

        public void Sync(List<BrowserTab> tabs, int active, string url)
        { _tabs=tabs; _active=active; _url=url; if(!_urlBox.Visible) Invalidate(); }

        public void SetUrl(string u)
        { _url=u; if(_urlBox.Visible) _urlBox.Text=u; Invalidate(); }

        public void ShowUrl()
        {
            var r=UrlR();
            _urlBox.BackColor=Inp; _urlBox.ForeColor=Tx;
            _urlBox.SetBounds(r.X+30, r.Y+(r.Height-_urlBox.Height)/2, r.Width-36, _urlBox.Height);
            _urlBox.Text=_url; _urlBox.Visible=true; _urlBox.Focus(); _urlBox.SelectAll();
            Invalidate();
        }

        public void HideUrl() { _urlBox.Visible=false; Invalidate(); }

        protected override void OnPaintBackground(PaintEventArgs e)
        { using var br=new SolidBrush(Bg); e.Graphics.FillRectangle(br,ClientRectangle); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            DrawTabs(g);
            DrawToolbar(g);
        }

        private void DrawTabs(Graphics g)
        {
            using var bgbr=new SolidBrush(Bg);
            g.FillRectangle(bgbr, 0, 0, Width, TR);

            for(int i=0; i<_tabs.Count; i++)
            {
                bool act=i==_active, hov=i==_hTab&&!act;
                var r=TabR(i);
                Color bg=act ? Act : (hov ? Color.FromArgb(35,255,255,255) : Color.FromArgb(15,255,255,255));
                using(var path=TabPath(r,7)) using(var br=new SolidBrush(bg)) g.FillPath(br,path);
                if(act) using(var br2=new SolidBrush(Act)) g.FillRectangle(br2, r.X+1, r.Bottom-3, r.Width-2, 4);
                using(var br3=new SolidBrush(Color.FromArgb(act?120:60, Acc))) g.FillEllipse(br3, r.X+9, r.Y+(r.Height-12)/2, 12, 12);
                using var sf=new StringFormat{ LineAlignment=StringAlignment.Center, Trimming=StringTrimming.EllipsisCharacter, FormatFlags=StringFormatFlags.NoWrap };
                using var tf=new Font("Segoe UI",9f);
                using var tb=new SolidBrush(act?Tx:Sub);
                string title=_tabs[i].Title.Length>0 ? _tabs[i].Title : "New Tab";
                g.DrawString(title, tf, tb, new RectangleF(r.X+26, r.Y, r.Width-48, r.Height), sf);
                var cr=CloseR(i); bool hc=_hBtn==100+i;
                if(act||hov)
                {
                    if(hc) using(var hbr=new SolidBrush(Color.FromArgb(180,200,50,50))) using(var pp=RR(cr,4)) g.FillPath(hbr,pp);
                    using var cf=new Font("Segoe MDL2 Assets",7f);
                    using var cb=new SolidBrush(hc?Color.White:Sub);
                    Ico(g, W32.CLOSE, cf, cb, cr);
                }
            }

            // New tab "+" button
            int px=TP+_tabs.Count*(TW+4)+2;
            var pr=new Rectangle(px, TR-TH+(TH-24)/2, 24, 24);
            bool ph=_hBtn==99;
            if(ph) using(var hbr=new SolidBrush(Hov)) using(var pp=RR(pr,6)) g.FillPath(hbr,pp);
            using var pf=new Font("Segoe MDL2 Assets",10f);
            using var pc=new SolidBrush(ph?Acc:Sub);
            Ico(g, W32.ADD, pf, pc, pr);

            // Window caption buttons (right side of tab row)
            string[] wi={ W32.MIN, IsMax?W32.RESTORE:W32.MAX, W32.CLOSE };
            for(int i=0; i<3; i++)
            {
                var wr=WinR(i); bool wh=_hBtn==200+i;
                Color whBg = i==2 ? Color.FromArgb(196,43,28) : Color.FromArgb(60,255,255,255);
                if(wh) using(var hbr=new SolidBrush(whBg)) g.FillRectangle(hbr,wr);
                using var wf=new Font("Segoe MDL2 Assets",9f);
                using var wb=new SolidBrush(i==2&&wh ? Color.White : Sub);
                Ico(g, wi[i], wf, wb, wr);
            }
        }

        private void DrawToolbar(Graphics g)
        {
            using var bg=new SolidBrush(Act);
            g.FillRectangle(bg, 0, TR, Width, TL);
            using var sep=new Pen(Bdr,1f);
            g.DrawLine(sep, 0, Height-1, Width, Height-1);

            int y=TR+(TL-BS)/2;

            // Nav buttons
            string[] ni={ W32.BACK, W32.FORWARD, RefIco, W32.HOME };
            for(int i=0; i<4; i++)
            {
                var r=new Rectangle(8+i*(BS+BG), y, BS, BS);
                bool h=_hBtn==i;
                if(h) using(var hbr=new SolidBrush(Hov)) using(var pp=RR(r,BS/2)) g.FillPath(hbr,pp);
                using var nf=new Font("Segoe MDL2 Assets",12f);
                using var nb=new SolidBrush(Sub);
                Ico(g, ni[i], nf, nb, r);
            }

            // URL bar
            if(!_urlBox.Visible)
            {
                var ur=UrlR();
                using var ubg=new SolidBrush(Inp);
                using var up=RR(ur, ur.Height/2);
                g.FillPath(ubg,up);
                using var lf=new Font("Segoe MDL2 Assets",9f);
                using var lb=new SolidBrush(Color.FromArgb(130,Sub));
                Ico(g, W32.LOCK, lf, lb, new Rectangle(ur.X+6, ur.Y, 22, ur.Height));
                string disp=_url.Replace("https://www.","").Replace("https://","").Replace("http://","");
                if(disp.Length>100) disp=disp[..100]+"...";
                using var uf=new Font("Segoe UI",11f);
                using var ub=new SolidBrush(Tx);
                using var usf=new StringFormat{ LineAlignment=StringAlignment.Center, Trimming=StringTrimming.EllipsisCharacter, FormatFlags=StringFormatFlags.NoWrap };
                g.DrawString(disp, uf, ub, new RectangleF(ur.X+30, ur.Y, ur.Width-36, ur.Height), usf);
            }

            // Right buttons: star, shield, theme, menu
            string[] ri={ StarIco, ShieldIco, ThemeIco, W32.MORE };
            Color[]  rc={ Sub, ShieldCol, Sub, Sub };
            int rw=(BS+BG)*4+12;
            int rx2=Width-rw+4;
            for(int i=0; i<4; i++)
            {
                var r=new Rectangle(rx2+i*(BS+BG), y, BS, BS);
                bool h=_hBtn==4+i;
                if(h) using(var hbr=new SolidBrush(Hov)) using(var pp=RR(r,BS/2)) g.FillPath(hbr,pp);
                using var rf2=new Font("Segoe MDL2 Assets",13f);
                using var rb=new SolidBrush(rc[i]);
                Ico(g, ri[i], rf2, rb, r);
            }
        }

        private void Ico(Graphics g, string s, Font f, SolidBrush b, Rectangle r)
        {
            using var sf=new StringFormat{ Alignment=StringAlignment.Center, LineAlignment=StringAlignment.Center };
            g.DrawString(s, f, b, new RectangleF(r.X, r.Y, r.Width, r.Height), sf);
        }

        private GraphicsPath TabPath(Rectangle r, int rad)
        {
            var p=new GraphicsPath();
            p.AddArc(r.X, r.Y, rad*2, rad*2, 180, 90);
            p.AddArc(r.Right-rad*2, r.Y, rad*2, rad*2, 270, 90);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            p.CloseFigure(); return p;
        }

        private GraphicsPath RR(Rectangle r, int rad)
        {
            int d=Math.Max(2, Math.Min(rad*2, Math.Min(r.Width, r.Height)));
            var p=new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right-d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right-d, r.Bottom-d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom-d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        private Rectangle TabR(int i)   => new(TP+i*(TW+4), TR-TH, TW, TH);
        private Rectangle CloseR(int i) => new(TP+i*(TW+4)+TW-22, TR-TH+(TH-16)/2, 16, 16);
        private Rectangle WinR(int i)   => new(Width-WW*(3-i), 0, WW, TR);
        private Rectangle UrlR()
        {
            int le=8+4*(BS+BG)+4;
            int rw=(BS+BG)*4+12;
            return new Rectangle(le, TR+(TL-34)/2, Width-le-rw, 34);
        }

        private void OnMov(MouseEventArgs e)
        {
            int p1=_hTab, p2=_hBtn;
            _hTab=-1; _hBtn=-1;
            for(int i=0;i<3;i++) if(WinR(i).Contains(e.Location)){_hBtn=200+i;goto done;}
            for(int i=0;i<_tabs.Count;i++) if(CloseR(i).Contains(e.Location)){_hBtn=100+i;goto done;}
            for(int i=0;i<_tabs.Count;i++) if(TabR(i).Contains(e.Location)){_hTab=i;goto done;}
            int px=TP+_tabs.Count*(TW+4)+2;
            if(new Rectangle(px,0,28,TR).Contains(e.Location)){_hBtn=99;goto done;}
            int by=TR+(TL-BS)/2;
            for(int i=0;i<4;i++) if(new Rectangle(8+i*(BS+BG),by,BS,BS).Contains(e.Location)){_hBtn=i;goto done;}
            int rw2=(BS+BG)*4+12, rx2=Width-rw2+4;
            for(int i=0;i<4;i++) if(new Rectangle(rx2+i*(BS+BG),by,BS,BS).Contains(e.Location)){_hBtn=4+i;goto done;}
            done:
            if(_hTab!=p1||_hBtn!=p2) Invalidate();
        }

        private void OnClk(MouseEventArgs e)
        {
            for(int i=0;i<3;i++) if(WinR(i).Contains(e.Location)){ new Action[]{WinMin,WinMax,WinClose}[i]?.Invoke(); return; }
            for(int i=0;i<_tabs.Count;i++) if(CloseR(i).Contains(e.Location)){ TabClose?.Invoke(i); return; }
            for(int i=0;i<_tabs.Count;i++) if(TabR(i).Contains(e.Location)){ TabClick?.Invoke(i); return; }
            int px=TP+_tabs.Count*(TW+4)+2;
            if(new Rectangle(px,0,28,TR).Contains(e.Location)){ NewTab?.Invoke(); return; }
            int by=TR+(TL-BS)/2;
            Action[] nav={Back,Forward,Refresh,Home};
            for(int i=0;i<4;i++) if(new Rectangle(8+i*(BS+BG),by,BS,BS).Contains(e.Location)){ nav[i]?.Invoke(); return; }
            int rw=(BS+BG)*4+12, rs=Width-rw+4;
            Action[] rbtn={Bookmark,AdBlock,Theme,null};
            for(int i=0;i<4;i++)
            {
                var r=new Rectangle(rs+i*(BS+BG),by,BS,BS);
                if(r.Contains(e.Location)){ if(i==3) Menu?.Invoke(new Point(r.X,r.Bottom)); else rbtn[i]?.Invoke(); return; }
            }
            if(UrlR().Contains(e.Location)) ShowUrl();
        }

        private void OnDwn(MouseEventArgs e)
        {
            if(e.Y<TR && e.Button==MouseButtons.Left && _hTab<0 && _hBtn<0)
            { W32.ReleaseCapture(); W32.SendMessage(FindForm()?.Handle??IntPtr.Zero, W32.WM_NCLBUTTONDOWN, W32.HT_CAPTION, 0); }
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  STATUS BAR
    // ══════════════════════════════════════════════════════════════════════
    public class StatusBar : UserControl
    {
        public Color Bg, Fg, Line;
        private string _l="Ready", _r="";
        public StatusBar(){ DoubleBuffered=true; Height=22; }
        public void L(string s){ _l=s; Invalidate(); }
        public void R(string s){ _r=s; Invalidate(); }
        protected override void OnPaintBackground(PaintEventArgs e)
        { using var br=new SolidBrush(Bg); e.Graphics.FillRectangle(br,ClientRectangle); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using var pen=new Pen(Line); g.DrawLine(pen,0,0,Width,0);
            using var f=new Font("Segoe UI",7.5f);
            using var br=new SolidBrush(Fg);
            g.DrawString(_l, f, br, new RectangleF(10,0,Width/2f,Height),
                new StringFormat{LineAlignment=StringAlignment.Center});
            g.DrawString(_r, f, br, new RectangleF(0,0,Width-10,Height),
                new StringFormat{Alignment=StringAlignment.Far,LineAlignment=StringAlignment.Center});
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  MAIN FORM
    // ══════════════════════════════════════════════════════════════════════
    public partial class MainForm : Form
    {
        private static readonly string DataDir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"PlutoBrowser");
        private static readonly string ExtDir        = Path.Combine(DataDir,"Extensions");
        private static readonly string UBlockDir     = Path.Combine(ExtDir,"ublock");
        private static readonly string BookmarksFile = Path.Combine(DataDir,"bookmarks.json");
        private static readonly string HistoryFile   = Path.Combine(DataDir,"history.json");
        private static readonly string SettingsFile  = Path.Combine(DataDir,"settings.json");

        private List<BrowserTab> _tabs      = new();
        private int              _activeIdx = -1;
        private bool             _adBlock   = true;
        private bool             _darkMode  = true;
        private int              _adsBlocked=0, _trackersBlocked=0;
        private List<string>     _bookmarks = new();
        private List<string>     _history   = new();
        private CoreWebView2Environment _env;
        private bool             _uBlockReady=false, _uBlockLoaded=false;

        private Color _chrome,_active,_inactive,_accent,_text,_sub,_input,_border,_hover,_bg;

        private Chrome    _cp;
        private Panel     _content;
        private StatusBar _sb;

        private const int WM_NCHITTEST=0x84, RZ=6;
        private const int HTLEFT=10,HTRIGHT=11,HTTOP=12,HTTOPLEFT=13,HTTOPRIGHT=14;
        private const int HTBOTTOM=15,HTBOTTOMLEFT=16,HTBOTTOMRIGHT=17;

        public MainForm()
        {
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(ExtDir);
            LoadAll();
            InitializeComponent();
            FormBorderStyle=FormBorderStyle.None;
            Size=new Size(1280,860);
            MinimumSize=new Size(800,500);
            StartPosition=FormStartPosition.CenterScreen;
            SetColors();
            BackColor=_bg;
            BuildUI();
            Load+=async(s,e)=>{ await InitEnvAsync(); await AddTabAsync("https://www.google.com"); };
        }

        protected override void WndProc(ref Message m)
        {
            if(m.Msg==WM_NCHITTEST && WindowState!=FormWindowState.Maximized)
            {
                var p=PointToClient(new Point(m.LParam.ToInt32()&0xFFFF, m.LParam.ToInt32()>>16));
                bool l=p.X<RZ, r=p.X>Width-RZ, t=p.Y<RZ, b=p.Y>Height-RZ;
                if(t&&l){m.Result=(IntPtr)HTTOPLEFT;return;}
                if(t&&r){m.Result=(IntPtr)HTTOPRIGHT;return;}
                if(b&&l){m.Result=(IntPtr)HTBOTTOMLEFT;return;}
                if(b&&r){m.Result=(IntPtr)HTBOTTOMRIGHT;return;}
                if(l){m.Result=(IntPtr)HTLEFT;return;}
                if(r){m.Result=(IntPtr)HTRIGHT;return;}
                if(t){m.Result=(IntPtr)HTTOP;return;}
                if(b){m.Result=(IntPtr)HTBOTTOM;return;}
            }
            base.WndProc(ref m);
        }

        // ── THEME ─────────────────────────────────────────────────────────
        private void SetColors()
        {
            if(_darkMode)
            {
                _chrome=Color.FromArgb(22,22,22);    _active=Color.FromArgb(38,38,38);
                _inactive=Color.FromArgb(22,22,22);  _accent=Color.FromArgb(130,170,255);
                _text=Color.FromArgb(220,220,220);   _sub=Color.FromArgb(150,150,150);
                _input=Color.FromArgb(50,50,50);     _border=Color.FromArgb(55,55,55);
                _hover=Color.FromArgb(65,65,65);     _bg=Color.FromArgb(18,18,18);
            }
            else
            {
                _chrome=Color.FromArgb(236,239,245); _active=Color.FromArgb(255,255,255);
                _inactive=Color.FromArgb(215,220,230);_accent=Color.FromArgb(26,115,232);
                _text=Color.FromArgb(24,26,32);      _sub=Color.FromArgb(85,90,105);
                _input=Color.FromArgb(224,228,238);  _border=Color.FromArgb(198,202,215);
                _hover=Color.FromArgb(202,207,220);  _bg=Color.FromArgb(243,246,252);
            }
        }

        private void ApplyTheme()
        {
            SetColors();
            BackColor=_bg; _content.BackColor=_bg;
            _sb.Bg=_active; _sb.Fg=_sub; _sb.Line=_border; _sb.Invalidate();
            _cp.Bg=_chrome; _cp.Act=_active; _cp.Inact=_inactive; _cp.Acc=_accent;
            _cp.Tx=_text; _cp.Sub=_sub; _cp.Inp=_input; _cp.Bdr=_border; _cp.Hov=_hover;
            _cp.ThemeIco =_darkMode?W32.SUN:W32.MOON;
            _cp.ShieldIco=_adBlock?W32.SHIELD:W32.SHIELDX;
            _cp.ShieldCol=_adBlock?Color.FromArgb(72,199,110):Color.FromArgb(220,75,75);
            _cp.Invalidate();
            UpdateStatus();
        }

        // ── BUILD UI ──────────────────────────────────────────────────────
        private void BuildUI()
        {
            _sb=new StatusBar{ Dock=DockStyle.Bottom, Bg=_active, Fg=_sub, Line=_border };
            _sb.R("Ad Block ON  |  Ads: 0  Trackers: 0");
            Controls.Add(_sb);

            _content=new Panel{ Dock=DockStyle.Fill, BackColor=_bg };
            Controls.Add(_content);

            _cp=new Chrome(_tabs, _activeIdx)
            {
                Dock=DockStyle.Top,
                Bg=_chrome, Act=_active, Inact=_inactive, Acc=_accent,
                Tx=_text, Sub=_sub, Inp=_input, Bdr=_border, Hov=_hover,
                ThemeIco=W32.SUN, ShieldIco=W32.SHIELD,
                ShieldCol=Color.FromArgb(72,199,110)
            };

            _cp.TabClick  += idx => SwitchTab(idx);
            _cp.TabClose  += idx => CloseTab(idx);
            _cp.NewTab    += async () => await AddTabAsync();
            _cp.Go        += async url => await NavAsync(url);
            _cp.Back      += () => ActiveWV()?.GoBack();
            _cp.Forward   += () => ActiveWV()?.GoForward();
            _cp.Refresh   += OnRefresh;
            _cp.Home      += async () => await AddTabAsync();
            _cp.Bookmark  += OnBookmark;
            _cp.AdBlock   += OnAdBlockToggle;
            _cp.Theme     += () => { _darkMode=!_darkMode; SaveSettings(); ApplyTheme(); };
            _cp.Menu      += pt => ShowMenu(PointToScreen(pt));
            _cp.WinMin    += () => WindowState=FormWindowState.Minimized;
            _cp.WinMax    += () => {
                WindowState=WindowState==FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                _cp.IsMax=WindowState==FormWindowState.Maximized;
                _cp.Invalidate();
            };
            _cp.WinClose  += () => Close();
            Controls.Add(_cp);

            KeyPreview=true;
            KeyDown+=async(s,e)=>{
                if(e.Control) switch(e.KeyCode)
                {
                    case Keys.T: await AddTabAsync();    e.Handled=true; break;
                    case Keys.W: CloseTab(_activeIdx);   e.Handled=true; break;
                    case Keys.L: _cp.ShowUrl();          e.Handled=true; break;
                    case Keys.R: ActiveWV()?.Reload();   e.Handled=true; break;
                    case Keys.D: OnBookmark();           e.Handled=true; break;
                }
                if(e.KeyCode==Keys.F5)            { ActiveWV()?.Reload();    e.Handled=true; }
                if(e.Alt&&e.KeyCode==Keys.Left)   { ActiveWV()?.GoBack();    e.Handled=true; }
                if(e.Alt&&e.KeyCode==Keys.Right)  { ActiveWV()?.GoForward(); e.Handled=true; }
                if(e.KeyCode==Keys.Escape)        { ActiveWV()?.Stop();      e.Handled=true; }
            };
        }

        // ── M3 MENU ───────────────────────────────────────────────────────
        private Form _menuForm;

        private void ShowMenu(Point screenPt)
        {
            _menuForm?.Close();
            var items=new(string ico, string lbl, Action act)[]
            {
                (W32.ADD,  "New Tab",            async()=>await AddTabAsync()),
                ("\uE81C", "History",             ()=>ShowList("History",  _history)),
                ("\uE8A4", "Bookmarks",           ()=>ShowList("Bookmarks",_bookmarks)),
                ("",       "---",                 null),
                (_darkMode?W32.SUN:W32.MOON, _darkMode?"Light Mode":"Dark Mode",
                                                  ()=>{_darkMode=!_darkMode;SaveSettings();ApplyTheme();}),
                ("",       "---",                 null),
                ("\uE74C", "Extensions",          ()=>ShowExtensions()),
                ("\uE946", "About Pluto Browser", ()=>ShowAbout()),
            };

            int iH=40, sH=10, mW=220;
            int tot=items.Sum(i=>i.lbl=="---"?sH:iH)+12;

            var f=new Form
            {
                FormBorderStyle=FormBorderStyle.None,
                StartPosition=FormStartPosition.Manual,
                Size=new Size(mW,tot),
                BackColor=_active,
                ShowInTaskbar=false,
                TopMost=true
            };
            f.Location=new Point(Math.Max(0,screenPt.X-mW+8), Math.Max(0,screenPt.Y-tot-4));
            f.Region=MkRegion(mW,tot,12);
            f.Paint+=(s,e)=>{
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                using var p=new Pen(_border,1.5f);
                using var path=MkPath(new Rectangle(0,0,f.Width-1,f.Height-1),12);
                e.Graphics.DrawPath(p,path);
            };

            int y=6;
            foreach(var (ico,lbl,act) in items)
            {
                if(lbl=="---")
                {
                    var sep=new Panel{ Location=new Point(12,y+4), Size=new Size(mW-24,1), BackColor=_border };
                    f.Controls.Add(sep); y+=sH; continue;
                }
                var a=act;
                var row=new Panel{ Location=new Point(4,y), Size=new Size(mW-8,iH), BackColor=Color.Transparent, Cursor=Cursors.Hand };
                row.Paint+=(s,e)=>{
                    e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                    e.Graphics.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    if(!string.IsNullOrEmpty(ico))
                    {
                        using var iF=new Font("Segoe MDL2 Assets",11f);
                        using var iB=new SolidBrush(_sub);
                        var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
                        e.Graphics.DrawString(ico,iF,iB,new RectangleF(10,0,28,iH),sf);
                    }
                    using var lF=new Font("Segoe UI",10f);
                    using var lB=new SolidBrush(_text);
                    var lsf=new StringFormat{LineAlignment=StringAlignment.Center};
                    e.Graphics.DrawString(lbl,lF,lB,new RectangleF(44,0,mW-56,iH),lsf);
                };
                row.MouseEnter+=(s,e)=>{ row.BackColor=_hover; };
                row.MouseLeave+=(s,e)=>{ row.BackColor=Color.Transparent; };
                row.Click+=(s,e)=>{ f.Close(); a?.Invoke(); };
                f.Controls.Add(row);
                y+=iH;
            }

            f.Deactivate+=(s,e)=>f.Close();
            _menuForm=f;
            f.Show(this);
        }

        private Region MkRegion(int w,int h,int r)
        { using var p=MkPath(new Rectangle(0,0,w,h),r); return new Region(p); }

        private GraphicsPath MkPath(Rectangle r, int rad)
        {
            int d=rad*2;
            var p=new GraphicsPath();
            p.AddArc(r.X,r.Y,d,d,180,90);
            p.AddArc(r.Right-d,r.Y,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
            p.AddArc(r.X,r.Bottom-d,d,d,90,90);
            p.CloseFigure(); return p;
        }

        private void ShowAbout()
        {
            MessageBox.Show(
                "Pluto Browser v1.0\n" +
                "Powered by WebView2 (Chromium)\n\n" +
                "Theme:         " + (_darkMode?"Dark":"Light") + "\n" +
                "uBlock Origin: " + (_uBlockReady?"Active":"Not installed") + "\n" +
                "History:       " + _history.Count + " pages\n" +
                "Bookmarks:     " + _bookmarks.Count,
                "Pluto Browser", MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        private void ShowExtensions()
        {
            bool ok=_uBlockReady && Directory.Exists(UBlockDir) && File.Exists(Path.Combine(UBlockDir,"manifest.json"));
            var dlg=new Form
            {
                Text="Extensions — Pluto Browser",
                Size=new Size(520,400),
                StartPosition=FormStartPosition.CenterParent,
                BackColor=_bg, ForeColor=_text,
                FormBorderStyle=FormBorderStyle.FixedDialog,
                MaximizeBox=false, MinimizeBox=false
            };

            var title=new Label{ Text="Installed Extensions", Font=new Font("Segoe UI",14f), ForeColor=_text, BackColor=Color.Transparent, Location=new Point(20,16), AutoSize=true };
            var panel=new Panel{ Location=new Point(16,56), BackColor=_active, Size=new Size(dlg.ClientSize.Width-32,200) };
            panel.Paint+=(s,e)=>{
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                using var path=MkPath(new Rectangle(0,0,panel.Width-1,panel.Height-1),12);
                using var br=new SolidBrush(_active); e.Graphics.FillPath(br,path);
                using var pen=new Pen(_border,1f); e.Graphics.DrawPath(pen,path);
            };

            var iconLbl=new Label{ Text=W32.SHIELD, Font=new Font("Segoe MDL2 Assets",22f), ForeColor=Color.FromArgb(72,199,110), BackColor=Color.Transparent, Location=new Point(16,20), Size=new Size(48,48), TextAlign=ContentAlignment.MiddleCenter };
            var nameLbl=new Label{ Text="uBlock Origin", Font=new Font("Segoe UI",11f,FontStyle.Bold), ForeColor=_text, BackColor=Color.Transparent, Location=new Point(72,20), AutoSize=true };
            var verLbl =new Label{ Text=ok?"v1.62.0  Active":"Not installed", Font=new Font("Segoe UI",9f), ForeColor=ok?Color.FromArgb(72,199,110):Color.FromArgb(220,75,75), BackColor=Color.Transparent, Location=new Point(72,46), AutoSize=true };
            var descLbl=new Label{ Text="Efficient wide-spectrum content blocker.", Font=new Font("Segoe UI",9f), ForeColor=_sub, BackColor=Color.Transparent, Location=new Point(72,68), Size=new Size(340,20) };

            var reinstallBtn=new Button
            {
                Text=ok?"Reinstall":"Install Now",
                FlatStyle=FlatStyle.Flat,
                Location=new Point(panel.Width-110,28),
                Size=new Size(94,30),
                BackColor=_accent, ForeColor=Color.White,
                Cursor=Cursors.Hand,
                Font=new Font("Segoe UI",9f)
            };
            reinstallBtn.FlatAppearance.BorderSize=0;
            reinstallBtn.Click+=async(s,e)=>{
                reinstallBtn.Text="Installing..."; reinstallBtn.Enabled=false;
                try{ if(Directory.Exists(UBlockDir)) Directory.Delete(UBlockDir,true); }catch{}
                _uBlockReady=false; _uBlockLoaded=false;
                await EnsureUBlockAsync();
                verLbl.Text=_uBlockReady?"v1.62.0  Active (restart tabs to apply)":"Install failed";
                verLbl.ForeColor=_uBlockReady?Color.FromArgb(72,199,110):Color.FromArgb(220,75,75);
                reinstallBtn.Text="Reinstall"; reinstallBtn.Enabled=true;
            };

            panel.Controls.AddRange(new Control[]{ iconLbl, nameLbl, verLbl, descLbl, reinstallBtn });

            var note=new Label
            {
                Text="To add extensions, visit the Chrome Web Store and click Add Extension.\r\nOr drop unpacked Chromium extensions into:\r\n" + ExtDir,
                Font=new Font("Segoe UI",8.5f), ForeColor=_sub, BackColor=Color.Transparent,
                Location=new Point(16,272), Size=new Size(dlg.ClientSize.Width-32,56)
            };

            var closeBtn=new Button
            {
                Text="Close", FlatStyle=FlatStyle.Flat,
                Size=new Size(88,30), BackColor=_active, ForeColor=_text,
                Location=new Point(dlg.ClientSize.Width-104,330), Cursor=Cursors.Hand
            };
            closeBtn.FlatAppearance.BorderColor=_border;
            closeBtn.Click+=(s,e)=>dlg.Close();

            dlg.Controls.AddRange(new Control[]{ title, panel, note, closeBtn });
            dlg.Show(this);
        }

        // ── ENV + UBLOCK ──────────────────────────────────────────────────
        private async System.Threading.Tasks.Task InitEnvAsync()
        {
            _sb.L("Setting up browser...");
            try
            {
                var opts=new CoreWebView2EnvironmentOptions{ AreBrowserExtensionsEnabled=true };
                _env=await CoreWebView2Environment.CreateAsync(null,DataDir,opts);
                await EnsureUBlockAsync();
                _sb.L("Browser ready.");
            }
            catch(Exception ex){ _sb.L("Error: "+ex.Message); }
        }

        private async System.Threading.Tasks.Task EnsureUBlockAsync()
        {
            string manifest=Path.Combine(UBlockDir,"manifest.json");
            if(Directory.Exists(UBlockDir) && File.Exists(manifest))
            {
                try
                {
                    string mt=File.ReadAllText(manifest);
                    if(mt.Contains("1.62")){ _uBlockReady=true; _sb.R("uBlock Origin ready"); return; }
                    Directory.Delete(UBlockDir,true);
                }
                catch{ try{ Directory.Delete(UBlockDir,true); }catch{} }
            }
            try
            {
                _sb.L("Downloading uBlock Origin 1.62.0...");
                string dlUrl="https://github.com/gorhill/uBlock/releases/download/1.62.0/uBlock0_1.62.0.chromium.zip";
                string zipPath=Path.Combine(ExtDir,"ublock.zip");
                using var http=new HttpClient();
                http.DefaultRequestHeaders.Add("User-Agent","PlutoBrowser/1.0");
                var bytes=await http.GetByteArrayAsync(dlUrl);
                await File.WriteAllBytesAsync(zipPath,bytes);
                string tempOut=Path.Combine(ExtDir,"_ublock_temp");
                if(Directory.Exists(tempOut)) Directory.Delete(tempOut,true);
                ZipFile.ExtractToDirectory(zipPath,tempOut);
                string extRoot=null;
                if(File.Exists(Path.Combine(tempOut,"manifest.json"))) extRoot=tempOut;
                else foreach(var sub in Directory.GetDirectories(tempOut))
                    if(File.Exists(Path.Combine(sub,"manifest.json"))){ extRoot=sub; break; }
                if(extRoot==null){ _sb.L("uBlock install failed."); return; }
                if(Directory.Exists(UBlockDir)) Directory.Delete(UBlockDir,true);
                if(extRoot==tempOut) Directory.Move(tempOut,UBlockDir);
                else{ Directory.Move(extRoot,UBlockDir); if(Directory.Exists(tempOut)) Directory.Delete(tempOut,true); }
                File.Delete(zipPath);
                _uBlockReady=true;
                _sb.L("uBlock Origin installed.");
            }
            catch(Exception ex){ _sb.L("uBlock download failed: "+ex.Message); }
        }

        // ── TABS ──────────────────────────────────────────────────────────
        private async System.Threading.Tasks.Task AddTabAsync(string url=null)
        {
            var tab=new BrowserTab();
            var wv=new WebView2{ Dock=DockStyle.Fill };
            _content.Controls.Add(wv); wv.BringToFront();
            _tabs.Add(tab); tab.WebView=wv; _activeIdx=_tabs.Count-1;
            Sync();
            try
            {
                if(_env==null)
                {
                    var opts=new CoreWebView2EnvironmentOptions{ AreBrowserExtensionsEnabled=true };
                    _env=await CoreWebView2Environment.CreateAsync(null,DataDir,opts);
                }
                await wv.EnsureCoreWebView2Async(_env);
            }
            catch{ return; }

            // Load uBlock once per profile
            if(_uBlockReady && !_uBlockLoaded && Directory.Exists(UBlockDir) && File.Exists(Path.Combine(UBlockDir,"manifest.json")))
            {
                try{ await wv.CoreWebView2.Profile.AddBrowserExtensionAsync(UBlockDir); _uBlockLoaded=true; _sb.R("uBlock Origin active"); }
                catch(Exception ex){ _sb.L("uBlock load error: "+ex.Message); }
            }

            // Wire CWS extension install intercept
            WireExtInstall(wv.CoreWebView2);

            // Override browser name on CWS
            await wv.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(
                "(function(){" +
                "try{" +
                "Object.defineProperty(navigator,'userAgentData',{" +
                "get:()=>({" +
                "brands:[{brand:'Chromium',version:'120'},{brand:'Pluto Browser',version:'1'}]," +
                "mobile:false,platform:'Windows'" +
                "})" +
                "});" +
                "}catch(e){}" +
                "})();"
            );

            wv.CoreWebView2.NavigationStarting  +=OnNavStart;
            wv.CoreWebView2.NavigationCompleted +=OnNavDone;
            wv.CoreWebView2.DocumentTitleChanged+=OnTitle;
            wv.CoreWebView2.SourceChanged       +=OnSource;
            wv.CoreWebView2.NewWindowRequested  +=async(s,e)=>{ e.Handled=true; await AddTabAsync(e.Uri); };

            SwitchTab(_activeIdx);
            await NavAsync(url??"https://www.google.com");
        }

        // ── EXTENSION INSTALL VIA CWS ─────────────────────────────────────
        private void WireExtInstall(CoreWebView2 wv)
        {
            wv.NavigationCompleted+=async(s,e2)=>{
                try
                {
                    string src=(s as CoreWebView2)?.Source??"";
                    if(src.Contains("chromewebstore.google.com") || src.Contains("chrome.google.com/webstore"))
                    {
                        // Inject JS to intercept the Add button and send extension ID via postMessage
                        await (s as CoreWebView2).ExecuteScriptAsync(
                            "(function(){" +
                            "function hook(){" +
                            "document.querySelectorAll('button').forEach(function(btn){" +
                            "if(!btn._pb&&(btn.innerText.includes('Add to')||btn.innerText.includes('Add extension'))){" +
                            "btn._pb=true;" +
                            "btn.addEventListener('click',function(ev){" +
                            "var m=location.href.match(/detail\\/[^\\/]+\\/([a-z]{32})/);" +
                            "if(!m)m=location.href.match(/\\/([a-z]{32})(?:[\\?#]|$)/);" +
                            "if(m){ev.preventDefault();ev.stopPropagation();window.chrome.webview.postMessage('INSTALL:'+m[1]);}" +
                            "},true);" +
                            "}" +
                            "});" +
                            "}" +
                            "hook();" +
                            "new MutationObserver(hook).observe(document.body,{childList:true,subtree:true});" +
                            "})();"
                        );
                    }
                }
                catch{}
            };

            wv.WebMessageReceived+=(s,e)=>{
                string msg=e.TryGetWebMessageAsString()??"";
                if(msg.StartsWith("INSTALL:"))
                {
                    string extId=msg.Replace("INSTALL:","").Trim();
                    if(extId.Length==32) _=InstallFromStoreAsync(extId);
                }
            };
        }

        private async System.Threading.Tasks.Task InstallFromStoreAsync(string extId)
        {
            try
            {
                this.Invoke(()=>_sb.L("Downloading extension..."));
                string dlUrl=
                    "https://clients2.google.com/service/update2/crx" +
                    "?response=redirect&prodversion=120.0.0.0&acceptformat=crx3" +
                    "&x=id%3D" + extId + "%26uc&nacl_arch=x86-64";
                string crxPath=Path.Combine(ExtDir, extId+".crx");
                using var http=new HttpClient();
                http.DefaultRequestHeaders.Add("User-Agent",
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120.0.0.0 Safari/537.36");
                var bytes=await http.GetByteArrayAsync(dlUrl);
                await File.WriteAllBytesAsync(crxPath,bytes);
                this.Invoke(()=>_sb.L("Installing extension..."));
                await ExtractAndLoadCrxAsync(crxPath,extId);
            }
            catch(Exception ex)
            {
                this.Invoke(()=>{
                    _sb.L("Extension install failed.");
                    MessageBox.Show(
                        "Could not install extension.\n\n" + ex.Message,
                        "Pluto Browser", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                });
            }
        }

        private async System.Threading.Tasks.Task ExtractAndLoadCrxAsync(string crxPath, string extId)
        {
            try
            {
                if(!File.Exists(crxPath)){ this.Invoke(()=>_sb.L("File not found.")); return; }
                byte[] data=File.ReadAllBytes(crxPath);
                int zipStart=FindZipOffset(data);
                if(zipStart<0){ this.Invoke(()=>_sb.L("Invalid extension file.")); return; }
                string destDir=Path.Combine(ExtDir,extId);
                string zipPath=crxPath+".zip";
                File.WriteAllBytes(zipPath, data[zipStart..]);
                if(Directory.Exists(destDir)) Directory.Delete(destDir,true);
                ZipFile.ExtractToDirectory(zipPath,destDir);
                File.Delete(zipPath);
                File.Delete(crxPath);
                if(!File.Exists(Path.Combine(destDir,"manifest.json")))
                { Directory.Delete(destDir,true); this.Invoke(()=>_sb.L("No manifest found.")); return; }

                // Read display name from manifest
                string name=extId;
                try
                {
                    var doc=JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(Path.Combine(destDir,"manifest.json")));
                    if(doc.TryGetProperty("name",out var n)) name=n.GetString()??name;
                }
                catch{}

                // Load extension into the shared profile - this persists across sessions
                // We call it on the first tab's profile (all tabs share the same profile)
                bool loaded = false;
                foreach(var t in _tabs)
                {
                    try
                    {
                        if(t.WebView?.CoreWebView2!=null)
                        {
                            await t.WebView.CoreWebView2.Profile.AddBrowserExtensionAsync(destDir);
                            loaded = true;
                            break; // only need to load once - profile is shared
                        }
                    }
                    catch{}
                }

                string finalName = name;
                this.Invoke(()=>{
                    _sb.L("Installed: " + finalName + " - reloading tabs...");
                });

                // Reload ALL tabs so the extension activates in them
                // Extensions loaded at runtime require a page reload to inject content scripts
                await System.Threading.Tasks.Task.Delay(500); // brief pause for extension to register
                foreach(var t in _tabs)
                {
                    try
                    {
                        if(t.WebView?.CoreWebView2!=null)
                            t.WebView.CoreWebView2.Reload();
                        await System.Threading.Tasks.Task.Delay(100);
                    }
                    catch{}
                }

                this.Invoke(()=>{
                    _sb.L("Installed: " + finalName);
                    MessageBox.Show(
                        finalName + " installed successfully!\n\nPluto Browser has reloaded all tabs to activate the extension.",
                        "Extension Installed", MessageBoxButtons.OK, MessageBoxIcon.None);
                });
            }
            catch(Exception ex){ this.Invoke(()=>_sb.L("Error: "+ex.Message)); }
        }

        private int FindZipOffset(byte[] d)
        {
            if(d.Length<16) return -1;
            if(d[0]=='C'&&d[1]=='r'&&d[2]=='2'&&d[3]=='4')
            {
                int ver=BitConverter.ToInt32(d,4);
                if(ver==2){ int pk=BitConverter.ToInt32(d,8),sk=BitConverter.ToInt32(d,12); return 16+pk+sk; }
                if(ver==3){ int hl=BitConverter.ToInt32(d,8); return 12+hl; }
            }
            for(int i=0;i<d.Length-4;i++)
                if(d[i]==0x50&&d[i+1]==0x4B&&d[i+2]==0x03&&d[i+3]==0x04) return i;
            return -1;
        }

        // ── NAVIGATION ────────────────────────────────────────────────────
        private async System.Threading.Tasks.Task NavAsync(string input)
        {
            if(string.IsNullOrWhiteSpace(input)) return;
            input=input.Trim();
            string url=input.StartsWith("http://")||input.StartsWith("https://") ? input
                      :input.Contains(".")&&!input.Contains(" ") ? "https://"+input
                      :"https://www.google.com/search?q="+Uri.EscapeDataString(input);
            var wv=ActiveWV(); if(wv?.CoreWebView2==null) return;
            if(_activeIdx>=0&&_activeIdx<_tabs.Count) _tabs[_activeIdx].Url=url;
            _cp.SetUrl(url); wv.CoreWebView2.Navigate(url);
        }

        private void OnRefresh()
        {
            var wv=ActiveWV(); if(wv==null) return;
            if(_cp.RefIco==W32.STOP) wv.CoreWebView2?.Stop(); else wv.Reload();
        }

        private void SwitchTab(int idx)
        {
            if(idx<0||idx>=_tabs.Count) return;
            _activeIdx=idx;
            foreach(Control c in _content.Controls) c.Visible=false;
            _tabs[idx].WebView.Visible=true; _tabs[idx].WebView.BringToFront();
            _cp.SetUrl(_tabs[idx].Url);
            Text=_tabs[idx].Title+" — Pluto Browser";
            Sync();
        }

        private void CloseTab(int idx)
        {
            if(_tabs.Count<=1) return;
            if(idx<0||idx>=_tabs.Count) return;
            var wv=_tabs[idx].WebView;
            _content.Controls.Remove(wv); try{ wv.Dispose(); }catch{}
            _tabs.RemoveAt(idx); _activeIdx=Math.Min(idx,_tabs.Count-1);
            SwitchTab(_activeIdx);
        }

        private void Sync() =>
            _cp.Sync(_tabs, _activeIdx,
                _activeIdx>=0&&_activeIdx<_tabs.Count ? _tabs[_activeIdx].Url : "");

        private WebView2 ActiveWV() =>
            _activeIdx>=0&&_activeIdx<_tabs.Count ? _tabs[_activeIdx].WebView : null;

        // ── WEBVIEW EVENTS ────────────────────────────────────────────────
        private void OnNavStart(object s, CoreWebView2NavigationStartingEventArgs e)
            => Invoke(()=>{ _cp.RefIco=W32.STOP; _cp.SetUrl(e.Uri); _sb.L("Loading..."); });

        private void OnNavDone(object s, CoreWebView2NavigationCompletedEventArgs e)
        {
            Invoke(()=>{
                _cp.RefIco=W32.REFRESH;
                var wv=s as CoreWebView2; string url=wv?.Source??"";
                if(_activeIdx>=0&&_activeIdx<_tabs.Count) _tabs[_activeIdx].Url=url;
                _cp.SetUrl(url); _sb.L(e.IsSuccess?"Done":"Failed to load");
                AddHistory(url);
            });
        }

        private void OnTitle(object s, object e)
        {
            Invoke(()=>{
                var wv=s as CoreWebView2;
                int idx=_tabs.FindIndex(t=>t.WebView?.CoreWebView2==wv);
                if(idx<0) return;
                _tabs[idx].Title=wv.DocumentTitle??"New Tab";
                if(idx==_activeIdx) Text=_tabs[idx].Title+" — Pluto Browser";
                _cp.Invalidate();
            });
        }

        private void OnSource(object s, CoreWebView2SourceChangedEventArgs e)
        {
            Invoke(()=>{
                var wv=s as CoreWebView2;
                int idx=_tabs.FindIndex(t=>t.WebView?.CoreWebView2==wv);
                if(idx==_activeIdx){ _tabs[idx].Url=wv?.Source??""; _cp.SetUrl(_tabs[idx].Url); }
            });
        }

        // ── ACTIONS ───────────────────────────────────────────────────────
        private void OnAdBlockToggle()
        {
            _adBlock=!_adBlock;
            _cp.ShieldIco=_adBlock?W32.SHIELD:W32.SHIELDX;
            _cp.ShieldCol=_adBlock?Color.FromArgb(72,199,110):Color.FromArgb(220,75,75);
            _cp.Invalidate(); UpdateStatus();
        }

        private void OnBookmark()
        {
            string url=ActiveWV()?.CoreWebView2?.Source??"";
            if(string.IsNullOrEmpty(url)){ ShowList("Bookmarks",_bookmarks); return; }
            if(_bookmarks.Contains(url)){ _bookmarks.Remove(url); _cp.StarIco=W32.STAR; }
            else{ _bookmarks.Add(url); _cp.StarIco=W32.STARFIL; }
            _cp.Invalidate(); SaveData();
        }

        private void AddHistory(string url)
        {
            if(string.IsNullOrWhiteSpace(url)||url=="about:blank") return;
            _history.Insert(0,url);
            if(_history.Count>500) _history=_history.Take(500).ToList();
            SaveData();
        }

        private void UpdateStatus()
        {
            _sb.R(_adBlock
                ? "Ad Block ON  |  Ads: " + _adsBlocked + "  Trackers: " + _trackersBlocked
                : "Ad Block DISABLED");
        }

        private void ShowList(string title, List<string> items)
        {
            var dlg=new Form{ Text=title+" — Pluto Browser", Size=new Size(580,500), StartPosition=FormStartPosition.CenterParent, BackColor=_bg, ForeColor=_text, FormBorderStyle=FormBorderStyle.FixedDialog, MaximizeBox=false };
            var search=new TextBox{ Dock=DockStyle.Top, Font=new Font("Segoe UI",10), BackColor=_input, ForeColor=_text, BorderStyle=BorderStyle.FixedSingle, PlaceholderText="Search...", Height=32 };
            var list=new ListBox{ Dock=DockStyle.Fill, Font=new Font("Segoe UI",9), BackColor=_active, ForeColor=_text, BorderStyle=BorderStyle.None };
            foreach(var it in items) list.Items.Add(it);
            search.TextChanged+=(s,e)=>{ list.Items.Clear(); string q=search.Text.ToLower(); foreach(var it in items) if(it.ToLower().Contains(q)) list.Items.Add(it); };
            list.DoubleClick+=(s,e)=>{ if(list.SelectedItem is string url){ dlg.Close(); _=NavAsync(url); } };
            var bot=new Panel{ Dock=DockStyle.Bottom, Height=44, BackColor=_active };
            bot.Paint+=(s,e)=>e.Graphics.DrawLine(new Pen(_border),0,0,bot.Width,0);
            var bc=new Button{ Text="Close",    FlatStyle=FlatStyle.Flat, BackColor=_active, ForeColor=_text, Size=new Size(88,28) };
            var bx=new Button{ Text="Clear All",FlatStyle=FlatStyle.Flat, BackColor=_active, ForeColor=_text, Size=new Size(88,28) };
            bc.FlatAppearance.BorderColor=_border; bx.FlatAppearance.BorderColor=_border;
            dlg.SizeChanged+=(s,e)=>{ bc.Location=new Point(dlg.ClientSize.Width-96,8); bx.Location=new Point(dlg.ClientSize.Width-192,8); };
            bc.Location=new Point(380,8); bx.Location=new Point(284,8);
            bc.Click+=(s,e)=>dlg.Close();
            bx.Click+=(s,e)=>{ if(MessageBox.Show("Clear all "+title.ToLower()+"?","Pluto Browser",MessageBoxButtons.YesNo)==DialogResult.Yes){ items.Clear(); list.Items.Clear(); SaveData(); } };
            bot.Controls.Add(bc); bot.Controls.Add(bx);
            dlg.Controls.Add(list); dlg.Controls.Add(search); dlg.Controls.Add(bot);
            dlg.Show();
        }

        // ── SAVE / LOAD ───────────────────────────────────────────────────
        private void SaveData()
        {
            try{ File.WriteAllText(BookmarksFile, JsonSerializer.Serialize(_bookmarks)); }catch{}
            try{ File.WriteAllText(HistoryFile,   JsonSerializer.Serialize(_history));   }catch{}
        }
        private void SaveSettings()
        {
            try{ File.WriteAllText(SettingsFile, JsonSerializer.Serialize(new{ darkMode=_darkMode, adBlock=_adBlock })); }catch{}
        }
        private void LoadAll()
        {
            try{ if(File.Exists(BookmarksFile)) _bookmarks=JsonSerializer.Deserialize<List<string>>(File.ReadAllText(BookmarksFile))??new(); }catch{}
            try{ if(File.Exists(HistoryFile))   _history  =JsonSerializer.Deserialize<List<string>>(File.ReadAllText(HistoryFile))  ??new(); }catch{}
            try{
                if(File.Exists(SettingsFile)){
                    var doc=JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(SettingsFile));
                    if(doc.TryGetProperty("darkMode",out var dm)) _darkMode=dm.GetBoolean();
                    if(doc.TryGetProperty("adBlock", out var ab)) _adBlock =ab.GetBoolean();
                }
            }catch{}
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SaveData(); SaveSettings();
            foreach(var t in _tabs) try{ t.WebView?.Dispose(); }catch{}
            base.OnFormClosed(e);
        }

        private void InitializeComponent(){ SuspendLayout(); ResumeLayout(false); }
    }
}
