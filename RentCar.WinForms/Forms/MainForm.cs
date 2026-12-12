namespace RentCar.WinForms.Forms;

/// <summary>Application shell: collapsible sidebar, top bar and the active page.</summary>
public class MainForm : Form
{
    sealed record NavItem(string Key, string Icon, string Title, Func<Control> Create);

    sealed class GradientPanel : Panel
    {
        public GradientPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            using var br = new LinearGradientBrush(ClientRectangle, Theme.Navy, Theme.Deep, 90f);
            e.Graphics.FillRectangle(br, ClientRectangle);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var glow = new SolidBrush(Color.FromArgb(14, Theme.Cyan));
            e.Graphics.FillEllipse(glow, -120, Height - 260, 360, 360);
        }
    }

    public static MainForm? Current { get; private set; }
    public bool LoggedOut { get; private set; }
    const int SidebarWide = 252, SidebarNarrow = 80;
    readonly LocalSettings local = LocalSettings.Load();
    readonly GradientPanel sidebar = new() { Dock = DockStyle.Left, Width = SidebarWide };
    readonly Panel navHost = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent };
    readonly Panel logo = new() { Dock = DockStyle.Top, Height = 92, BackColor = Color.Transparent };
    readonly Panel rightSide = new() { Dock = DockStyle.Fill, BackColor = Theme.Bg };
    readonly Panel content = new() { Dock = DockStyle.Fill, BackColor = Theme.Bg };
    readonly Panel topbar = new() { Dock = DockStyle.Top, Height = 72, BackColor = Color.White };
    readonly Label pageTitle = new() { AutoSize = true, Location = new Point(28, 14), Font = Theme.Font(11f, FontStyle.Bold), ForeColor = Theme.Blue, BackColor = Color.White, UseMnemonic = false };
    readonly Label dateLabel = new() { AutoSize = true, Location = new Point(30, 42), Font = Theme.Font(9f), ForeColor = Theme.Muted, BackColor = Color.White };
    readonly UserBadge badge = new() { Dock = DockStyle.Right };
    readonly Label burger = new() { Text = "☰", AutoSize = false, Size = new Size(36, 36), Cursor = Cursors.Hand, ForeColor = Theme.Mist,
        Font = Theme.Font(14f), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
    readonly ToolTip tip = new();
    readonly List<NavButton> navs = new();
    readonly List<NavItem> items = new();
    bool collapsed;

    public MainForm()
    {
        Current = this;
        Text = AppSettings.Current.CompanyName;
        Font = Theme.Font(10f);
        ClientSize = new Size(1440, 840);
        MinimumSize = new Size(1200, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        DoubleBuffered = true;

        BuildItems();
        BuildSidebar();
        BuildTopbar();

        rightSide.Controls.Add(content);   // fill first
        rightSide.Controls.Add(topbar);
        Controls.Add(rightSide);
        Controls.Add(sidebar);

        collapsed = local.SidebarCollapsed;
        ApplySidebar();
        NavigateTo("home");
        FormClosed += (_, _) => { if (Current == this) Current = null; };
    }

    // ------------------------------------------------------------ items by role
    void BuildItems()
    {
        var staff = AppSession.IsStaff;
        void Add(string key, string icon, string title, Permission p, Func<Control> create)
        {
            if (AppSession.Can(p)) items.Add(new NavItem(key, icon, title, create));
        }
        Add("home", "🏠", staff ? "Dashboard" : "Home", staff ? Permission.ViewDashboard : Permission.ViewClientHome,
            () => staff ? (Control)new DashboardView() : new ClientHomeView());
        Add("cars", "🚗", "Cars", Permission.ViewCars, () => new CarsView());
        Add("rentals", "🔑", staff ? "Rentals" : "My bookings", Permission.BookCar, () => new RentalsView());
        Add("clients", "👥", "Clients", Permission.ManageClients, () => new ClientsView());
        Add("payments", "💳", staff ? "Payments" : "My payments", Permission.ViewPayments, () => new PaymentsView());
        Add("maintenance", "🛠", "Maintenance", Permission.ViewMaintenance, () => new MaintenanceView());
        Add("users", "🛡", "Users", Permission.ManageUsers, () => new UsersView());
        Add("profile", "👤", "My profile", Permission.BookCar, () => new ProfileView());
    }

    void BuildSidebar()
    {
        // logo + burger
        logo.Paint += (s, e) =>
        {
            TextRenderer.DrawText(e.Graphics, "🚘", Theme.Emoji(20), new Point(26, 26), Color.White, TextFormatFlags.NoPadding);
            if (!collapsed)
                TextRenderer.DrawText(e.Graphics, AppSettings.Current.CompanyName, Theme.Font(17f, FontStyle.Bold),
                    new Point(66, 28), Color.White, TextFormatFlags.NoPadding);
        };
        burger.Click += (_, _) => { collapsed = !collapsed; local.SidebarCollapsed = collapsed; local.Save(); ApplySidebar(); };
        logo.Controls.Add(burger);
        logo.Resize += (_, _) => burger.Location = collapsed ? new Point((logo.Width - 36) / 2, 56) : new Point(logo.Width - 52, 24);

        // nav buttons (Dock.Top => add in reverse)
        for (var i = items.Count - 1; i >= 0; i--)
        {
            var it = items[i];
            var b = new NavButton { Key = it.Key, Icon = it.Icon, Title = it.Title, Dock = DockStyle.Top };
            b.Click += (_, _) => NavigateTo(it.Key);
            navHost.Controls.Add(b);
            navs.Insert(0, b);
        }

        var logout = new NavButton { Key = "logout", Icon = "⏻", Title = "Sign out", Dock = DockStyle.Bottom };
        logout.Click += (_, _) => SignOut();
        navs.Add(logout);

        sidebar.Controls.Add(navHost);     // fill first
        sidebar.Controls.Add(logout);
        sidebar.Controls.Add(logo);
    }

    void BuildTopbar()
    {
        topbar.Paint += (s, e) => { using var p = new Pen(Theme.Border); e.Graphics.DrawLine(p, 0, topbar.Height - 1, topbar.Width, topbar.Height - 1); };
        dateLabel.Text = DateTime.Now.ToString("dddd, dd MMMM yyyy");

        var menu = new ContextMenuStrip { Font = Theme.Font(10f), ShowImageMargin = false };
        menu.Items.Add("👤  My profile", null, (_, _) => NavigateTo("profile"));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("⏻  Sign out", null, (_, _) => SignOut());
        badge.Click += (_, _) => menu.Show(badge, new Point(0, badge.Height - 8));

        topbar.Controls.Add(pageTitle);
        topbar.Controls.Add(dateLabel);
        topbar.Controls.Add(badge);
    }

    void ApplySidebar()
    {
        sidebar.Width = collapsed ? SidebarNarrow : SidebarWide;
        foreach (var n in navs)
        {
            n.Collapsed = collapsed;
            tip.SetToolTip(n, collapsed ? n.Title : "");
        }
        burger.Location = collapsed ? new Point((sidebar.Width - 36) / 2, 56) : new Point(sidebar.Width - 52, 24);
        logo.Invalidate();
    }

    // ------------------------------------------------------------ navigation
    public static void GoTo(string key) => Current?.NavigateTo(key);

    /// <summary>Repaint the name/avatar in the top bar after a profile change.</summary>
    public void RefreshUser() => badge.Invalidate();

    void NavigateTo(string key)
    {
        var item = items.FirstOrDefault(i => i.Key == key);
        if (item == null) return;

        foreach (var n in navs) n.Active = n.Key == key;
        pageTitle.Text = AppSettings.Current.CompanyName + "  ›  " + item.Title;

        var old = content.Controls.Cast<Control>().FirstOrDefault();
        content.Controls.Clear();
        old?.Dispose();

        UI.Try(this, () =>
        {
            var view = item.Create();
            view.Dock = DockStyle.Fill;
            content.Controls.Add(view);
        });
    }

    void SignOut()
    {
        if (!UI.Confirm(this, "Do you want to sign out?", "Sign out")) return;
        LoggedOut = true;
        AppSession.SignOut();
        Close();
    }
}
