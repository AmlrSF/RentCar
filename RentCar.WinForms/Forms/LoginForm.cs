namespace RentCar.WinForms.Forms;

/// <summary>Split-screen sign in / register screen with Google login.</summary>
public class LoginForm : Form
{
    readonly IAuthService auth = new AuthService();
    readonly LocalSettings local = LocalSettings.Load();

    readonly Panel left = new() { Dock = DockStyle.Left, Width = 470 };
    readonly Panel right = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    readonly FlowLayoutPanel form = new()
    {
        FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.White, Width = 380
    };

    readonly Label title = UI.Text("Welcome back", 24f, true, Theme.Navy);
    readonly Label subtitle = UI.Text("Sign in to your account", 10.5f, false, Theme.Muted);
    readonly ModernTextBox txtName = new() { Placeholder = "Full name" };
    readonly ModernTextBox txtPhone = new() { Placeholder = "Phone (optional)" };
    readonly ModernTextBox txtEmail = new() { Placeholder = "Email address" };
    readonly ModernTextBox txtPass = new() { Placeholder = "Password", Password = true };
    readonly ModernTextBox txtConfirm = new() { Placeholder = "Confirm password", Password = true };
    readonly CheckBox chkShow = UI.Check("Show password");
    readonly Label lblHint = UI.Text("At least 8 characters with letters and numbers", 8.75f, false, Theme.Muted);
    readonly Label lblError = new()
    {
        AutoSize = false, Width = 380, Height = 38, ForeColor = Theme.Danger,
        Font = Theme.Font(9.25f, FontStyle.Bold), BackColor = Color.White
    };
    readonly ModernButton btnMain = new() { Text = "Sign in" };
    readonly ModernButton btnGoogle = new() { Text = "Continue with Google", Kind = ButtonKind.Outline };
    readonly Label lnkToggle = UI.Text("", 9.75f, true, Theme.Blue);
    readonly FlowLayoutPanel demo = new() { AutoSize = true, WrapContents = true, Width = 380, BackColor = Color.White };

    bool registerMode;

    public LoginForm()
    {
        Text = AppSettings.Current.CompanyName + " - Sign in";
        ClientSize = new Size(1040, 700);
        MinimumSize = new Size(1000, 700);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.White;
        Font = Theme.Font(10f);

        left.Paint += PaintBrandPanel;

        // ---- form layout (vertical flow, hidden controls collapse automatically)
        title.Margin = new Padding(0, 0, 0, 2);
        subtitle.Margin = new Padding(0, 0, 0, 22);
        foreach (var c in new Control[] { txtName, txtPhone, txtEmail, txtPass, txtConfirm })
        { c.Width = 380; c.Margin = new Padding(0, 0, 0, 12); }
        chkShow.Margin = new Padding(2, 0, 0, 4);
        lblHint.Margin = new Padding(2, 0, 0, 6);
        lblError.Margin = new Padding(0, 0, 0, 4);
        btnMain.Width = 380; btnMain.Height = 46; btnMain.Margin = new Padding(0, 0, 0, 12);
        btnGoogle.Width = 380; btnGoogle.Height = 46; btnGoogle.Margin = new Padding(0, 0, 0, 14);
        lnkToggle.Cursor = Cursors.Hand; lnkToggle.Margin = new Padding(0, 0, 0, 14);

        form.Controls.AddRange(new Control[]
        {
            title, subtitle, txtName, txtPhone, txtEmail, txtPass, txtConfirm,
            chkShow, lblHint, lblError, btnMain, btnGoogle, lnkToggle
        });

        if (AppSettings.Current.ShowDemoHint) BuildDemoButtons();
        right.Controls.Add(form);
        Controls.Add(right);
        Controls.Add(left);

        chkShow.CheckedChanged += (_, _) => { txtPass.Password = !chkShow.Checked; txtConfirm.Password = !chkShow.Checked; };
        lnkToggle.Click += (_, _) => { registerMode = !registerMode; ApplyMode(); };
        btnMain.Click += (_, _) => Submit();
        btnGoogle.Click += async (_, _) => await GoogleSignIn();
        AcceptButton = btnMain;
        right.Resize += (_, _) => CenterForm();
        form.SizeChanged += (_, _) => CenterForm();

        txtEmail.Text = local.LastEmail ?? "";
        btnGoogle.Visible = AppSettings.Current.Google.IsConfigured;   // hidden until Google keys are set
        ApplyMode();
    }

    void BuildDemoButtons()
    {
        var caption = UI.Text("Quick demo login:", 8.75f, true, Theme.Muted);
        caption.Margin = new Padding(0, 6, 8, 0);
        demo.Controls.Add(caption);
        void Add(string text, string email, string pass)
        {
            var l = UI.Text(text, 9f, true, Theme.Blue);
            l.Cursor = Cursors.Hand;
            l.Margin = new Padding(0, 6, 12, 0);
            l.Click += (_, _) =>
            {
                registerMode = false; ApplyMode();
                txtEmail.Text = email; txtPass.Text = pass;
            };
            demo.Controls.Add(l);
        }
        Add("Admin", DbInitializer.DefaultAdminEmail, DbInitializer.DefaultAdminPassword);
        Add("Renter (staff)", "staff@rentcar.com", "Staff@123");
        Add("Client", "client@rentcar.com", "Client@123");
        form.Controls.Add(demo);
    }

    void ApplyMode()
    {
        title.Text = registerMode ? "Create your account" : "Welcome back";
        subtitle.Text = registerMode ? "Register as a client and start booking cars" : "Sign in to your account";
        btnMain.Text = registerMode ? "Create account" : "Sign in";
        btnMain.Width = 380;
        lnkToggle.Text = registerMode ? "Already have an account?  Sign in" : "New here?  Create an account";
        txtName.Visible = txtPhone.Visible = txtConfirm.Visible = lblHint.Visible = registerMode;
        demo.Visible = !registerMode;
        lblError.Text = "";
        CenterForm();
    }

    void CenterForm()
    {
        form.Location = new Point(Math.Max(20, (right.Width - form.Width) / 2),
                                  Math.Max(16, (right.Height - form.Height) / 2));
    }

    // ------------------------------------------------------------ actions
    void Submit()
    {
        lblError.Text = "";
        try
        {
            User user;
            if (registerMode)
            {
                if (txtPass.Text != txtConfirm.Text) throw new InvalidInputException("The two passwords do not match.");
                user = auth.Register(new RegisterRequest
                {
                    FullName = txtName.Text, Email = txtEmail.Text, Phone = txtPhone.Text, Password = txtPass.Text
                });
            }
            else user = auth.Login(txtEmail.Text, txtPass.Text);
            Finish(user);
        }
        catch (RentCarException ex) { lblError.Text = ex.Message; }
        catch (Exception ex)
        {
            AppLogger.Error(ex);
            lblError.Text = "Unexpected error: " + ex.Message;
        }
    }

    async Task GoogleSignIn()
    {
        lblError.Text = "";
        btnGoogle.Enabled = false;
        btnGoogle.Text = "Waiting for Google...";
        try
        {
            var p = await GoogleAuthHelper.SignInAsync();
            Finish(auth.LoginWithGoogle(p.Subject, p.Email, p.Name ?? p.Email));
        }
        catch (RentCarException ex) { lblError.Text = ex.Message; }
        catch (Exception ex)
        {
            AppLogger.Error(ex, "Google sign-in");
            lblError.Text = ex.Message.Length > 140 ? "Google sign-in failed. See the log for details." : ex.Message;
        }
        finally { btnGoogle.Enabled = true; btnGoogle.Text = "Continue with Google"; btnGoogle.Width = 380; }
    }

    void Finish(User user)
    {
        auth.StartSession(user);
        local.LastEmail = user.Email;
        local.Save();
        DialogResult = DialogResult.OK;
    }

    // ------------------------------------------------------------ brand panel
    void PaintBrandPanel(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = left.ClientRectangle;
        using (var br = new LinearGradientBrush(r, Theme.Navy, Theme.Blue, 60f)) g.FillRectangle(br, r);
        using (var c1 = new SolidBrush(Color.FromArgb(26, Theme.Light))) g.FillEllipse(c1, -110, r.Height - 300, 420, 420);
        using (var c2 = new SolidBrush(Color.FromArgb(20, Theme.Cyan))) g.FillEllipse(c2, r.Width - 220, -90, 330, 330);
        using (var c3 = new SolidBrush(Color.FromArgb(16, Color.White))) g.FillEllipse(c3, r.Width - 150, r.Height - 230, 200, 200);

        TextRenderer.DrawText(g, "🚘", Theme.Emoji(40), new Point(48, 54), Color.White, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, AppSettings.Current.CompanyName, Theme.Font(30f, FontStyle.Bold), new Point(48, 128), Color.White, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "Car rental management,\nbeautifully simple.", Theme.Font(14f), new Point(50, 184), Theme.Pale, TextFormatFlags.NoPadding);

        var items = new (string Icon, string Title, string Text)[]
        {
            ("📅", "Bookings & availability", "Never double-book a car again"),
            ("💳", "Payments & balances", "Track every dirham in and out"),
            ("📊", "Live dashboard", "Revenue, fleet status and alerts"),
            ("🛡", "Roles & security", "Admin, renter and client access"),
        };
        var y = 300;
        foreach (var (icon, t, text) in items)
        {
            var circle = new Rectangle(48, y, 44, 44);
            using (var b = new SolidBrush(Color.FromArgb(40, Color.White))) g.FillEllipse(b, circle);
            TextRenderer.DrawText(g, icon, Theme.Emoji(13), circle, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, t, Theme.Font(11f, FontStyle.Bold), new Point(106, y + 2), Color.White, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, text, Theme.Font(9.5f), new Point(106, y + 24), Theme.Light, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            y += 66;
        }
    }
}
