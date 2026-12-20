// KADR — Film kitabxanası və kinoteatr bilet satışı
// Visual Studio-da bölmələri #region başlıqları ilə açıb bağlamaq olar.
using System.Security.Cryptography;
using System.Text.Json;
#if !KADR_TESTS
using System.Text;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using QRCoder;
#endif

namespace CinemaSystem;

#if !KADR_TESTS
#region 1. Proqramın başlanğıcı, giriş və əsas pəncərə
static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try { using var local = new Store(); Application.Run(new Cinema(local)); }
        catch (Exception e) { MessageBox.Show(e.Message, "KADR"); }
    }
}
sealed class Surface : Panel { public Surface() { DoubleBuffered = true; } }
sealed class Cinema : Form
{
    static Color Hex(string s) => ColorTranslator.FromHtml("#" + s);
    static readonly Color Night = Hex("151416"), PanelBg = Hex("242124"), Soft = Hex("393335"),
        Muted = Hex("C7BBB1"), Mint = Hex("FFA277"), Gold = Hex("F9D998"), Red = Hex("FF8986");
    readonly Surface frame = new() { Size = new Size(1060, 684) };
    readonly Store db;
    int me;
    string role = "", email = "";
    bool busy;
    public Cinema(Store local)
    {
        db = local;
        Text = "KADR   /   Film kitabxanası • Kinoteatr bilet satışı sistemi";
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Night; ForeColor = Color.White; AutoScaleMode = AutoScaleMode.None;
        ClientSize = new(1100, 704); MinimumSize = new(760, 520);
        AutoScroll = true; DoubleBuffered = true; Controls.Add(frame);
        void Center() => frame.Location = new(Math.Max(0, (ClientSize.Width - frame.Width) / 2), Math.Max(0, (ClientSize.Height - frame.Height) / 2));
        Resize += (_, _) => Center(); Center();
        Shown += (_, _) => Login(db.Data.Members.Count == 0);

    }
    static Font F(float size, bool bold = false) => new("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
    static T Put<T>(Control p, T c, int x, int y, int w, int h) where T : Control
    { c.SetBounds(x, y, w, h); p.Controls.Add(c); return c; }
    static Surface Box(Control p, int x, int y, int w, int h, Color? bg = null, bool scroll = false) =>
        Put(p, new Surface { BackColor = bg ?? PanelBg, AutoScroll = scroll }, x, y, w, h);
    static Label L(Control p, string text, int x, int y, int w, int h, int size = 15, Color? color = null, bool bold = false) =>
        Put(p, new Label
        {
            Text = text,
            Font = F(size, bold),
            ForeColor = color ?? Color.White,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false,
            AutoEllipsis = true
        }, x, y, w, h);
    static TextBox Input(Control p, string hint, int x, int y, int w, bool password = false)
    {
        var b = Box(p, x, y, w, 40, Soft);
        return Put(b, new TextBox
        {
            PlaceholderText = hint,
            Font = F(16),
            BackColor = Soft,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.None,
            UseSystemPasswordChar = password
        }, 12, 9, w - 24, 24);
    }
    static ComboBox Pick(Control p, string[] items, int x, int y, int w)
    {
        var c = Put(p, new ComboBox
        {
            Font = F(16),
            FlatStyle = FlatStyle.Flat,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Soft,
            ForeColor = Color.White
        }, x, y, w, 34);
        c.Items.AddRange(items); c.SelectedIndex = 0; return c;
    }
    static void Clear(Control p)
    {
        while (p.Controls.Count > 0) { var c = p.Controls[0]; if (c is PictureBox pic) pic.Image?.Dispose(); Clear(c); c.Dispose(); }
    }
    async Task Run(Func<Task> work)
    {
        if (busy) return;
        busy = true; UseWaitCursor = true;
        try { await work(); }
        catch (Exception ex) { Note(ex is ArgumentException or FormatException ? "Daxil etdiyin məlumatların formatını yoxla." : ex.Message); }
        finally { busy = false; UseWaitCursor = false; }
    }
    void Note(string message) => MessageBox.Show(this, message, "KADR", MessageBoxButtons.OK, MessageBoxIcon.Information);
    bool Confirm(string message) => MessageBox.Show(this, message, "KADR", MessageBoxButtons.YesNo) == DialogResult.Yes;
    Button B(Control p, string text, int x, int y, int w, Func<Task> click, Color? bg = null, int h = 38)
    {
        var b = Put(p, new Button
        {
            Text = text,
            BackColor = bg ?? Soft,
            ForeColor = bg == Mint || bg == Gold ? Night : Color.White,
            Font = F(14, true),
            Cursor = Cursors.Hand,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            UseMnemonic = false
        }, x, y, w, h);
        using var path = new GraphicsPath();
        path.AddRoundedRectangle(new Rectangle(0, 0, w, h), new Size(9, 9));
        b.Region = new Region(path);
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(b.BackColor, .15f);
        b.Click += async (_, _) => await Run(click);
        return b;
    }
    static Image Asset(string name)
    {
        using var data = typeof(Cinema).Assembly.GetManifestResourceStream("art." + name)
            ?? throw new FileNotFoundException("Afişa tapılmadı: " + name);
        using var img = Image.FromStream(data);
        return new Bitmap(img);
    }
    static PictureBox Photo(Control p, Image img, int x, int y, int w, int h) =>
        Put(p, new PictureBox { Image = img, SizeMode = PictureBoxSizeMode.StretchImage }, x, y, w, h);
    static Image Poster(Movie m)
    {
        if (m.ImageData is byte[] bytes) { using var stream = new MemoryStream(bytes); using var photo = Image.FromStream(stream); return new Bitmap(photo); }
        return Asset((string)m.Poster);
    }
    static string Money(decimal value) => value.ToString("0.##") + " ₼";
    static string Seat(int n) => $"{(char)('A' + (n - 1) / 10)}{(n - 1) % 10 + 1}";
    static Task Done => Task.CompletedTask;
    void Header(string page)
    {
        frame.SuspendLayout();
        Clear(frame);
        L(frame, "◩  KADR", 10, 4, 155, 52, 25, Mint, true);
        int x = 174;
        void Nav(string name, int width, Func<Task> click)
        { B(frame, name, x, 12, width, click, page == name ? Mint : Night); x += width + 5; }
        Nav("Afişa", 86, Home); Nav("Film arxivi", 112, () => Catalog(false)); Nav("Səsvermə", 110, () => Catalog(true));
        Nav("Biletlərim", 106, () => Tickets());
        if (role != "Müştəri") Nav("Kassa", 84, Cash);
        if (role == "Admin") { Nav("İdarəetmə", 112, Manage); Nav("Hesabat", 94, Stats); }
        B(frame, "Çıxış", 967, 12, 80, () => { me = 0; role = ""; Login(false); return Done; });
        Box(frame, 10, 63, 1038, 1, Soft);
        L(frame, email + "    /    " + role, 10, 653, 620, 26, 13, Muted);
        L(frame, "BAKI    /    OFLAYN KİNOTEATR", 786, 653, 266, 26, 13, Muted, true);
        frame.ResumeLayout();
    }
    Surface Welcome()
    {
        Clear(frame);
        for (int i = 0; i < 4; i++)
        {
            string[] keys = ["12", "04", "06", "02"];
            Photo(frame, Asset(keys[i]), 44 + i % 2 * 204, 36 + i / 2 * 306, 202, 304).SizeMode = PictureBoxSizeMode.Zoom;
        }
        var panel = Box(frame, 452, 36, 554, 612);
        L(panel, "◩  KADR", 57, 44, 340, 48, 28, Mint, true);
        L(panel, "FİLM KİTABXANASI    /    BAKI", 58, 94, 420, 24, 13, Muted, true);
        return panel;
    }
    void Login(bool register)
    {
        var p = Welcome();
        L(p, register ? "Hesab yarat" : "Xoş gəlmisən", 56, 140, 440, 60, 32, null, true);
        var mail = Input(p, "E-poçt ünvanı", 58, 220, 434);
        var pass = Input(p, "Şifrə • minimum 8 simvol", 58, 277, 434, true);
        AcceptButton = B(p, register ? "Qeydiyyatdan keç" : "Daxil ol   →", 58, 345, 434, async () =>
        {
            var user = db.Account(mail.Text, pass.Text, register);
            me = user.Id; email = user.Email; role = user.Role; AcceptButton = null;
            await Home();
        }, Mint, 46);
        B(p, register ? "Hesabım var" : "Yeni hesab yarat", 58, 405, 434, () => { Login(!register); return Done; });
        L(p, "İlk qeydiyyatdan keçən şəxs administrator olur.", 58, 466, 448, 32, 14, Muted);
        L(p, "Oflayn rejim   •   Məlumatlar bu kompüterdə saxlanır.", 58, 518, 465, 45, 14, Mint);
    }
    #endregion

    #region 2. Afişa, səsvermə, seanslar və oturacaqlar
    async Task Home()
    {
        await Task.Yield();
        db.Refresh();
        var winner = db.Data.Winners.Find(w => w.Week == db.Week);
        var films = db.Data.Movies.Where(m => db.Data.Shows.Any(x => x.Movie == m.Id && x.Starts > db.Now))
            .OrderByDescending(m => m.Id == winner?.Movie).ToArray();
        Header("Afişa");
        var art = new Bitmap(1038, 182);
        using (var g = Graphics.FromImage(art))
        {
            g.Clear(Hex("402528"));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TranslateTransform(490, -48); g.RotateTransform(-5);
            int index = 0;
            foreach (string name in new[] { "06", "12", "09", "02", "08" })
            {
                using var poster = Asset(name);
                g.DrawImage(poster, index++ * 183, 0, 175, 284);
            }
        }
        var cover = Photo(frame, art, 10, 80, 1038, 182);
        L(cover, "KADR     /     HƏFTƏLİK SƏSVERMƏ", 24, 16, 427, 25, 13, Mint, true);
        L(cover, "Hər yer eyni qiymətə", 22, 42, 459, 51, 32, null, true);
        L(cover, "Həftəsonu ekranda hansı filmi görmək istəyirsən?", 24, 92, 465, 25, 15, Muted);
        B(cover, "Filmi seç   →", 25, 127, 152, () => Catalog(true), Mint, 38);
        L(frame, "Bu həftə ekranda", 10, 269, 355, 45, 24, null, true);
        L(frame, "Bütün yerlər   /   8 ₼", 637, 273, 220, 37, 16, Gold, true);
        B(frame, "Bütün filmlər   →", 884, 273, 163, () => Catalog(false), Night);
        var list = Box(frame, 10, 320, 1040, 325, Night, true);
        Cards(list, films, false, 0, DateTime.MinValue);
    }
    async Task Catalog(bool vote)
    {
        await Task.Yield();
        db.Refresh();
        var films = db.Data.Movies.Where(m => m.Active && (!vote || m.Classic)).ToArray();
        var win = db.Data.Winners.Find(w => w.Week == db.Week);
        Header(vote ? "Səsvermə" : "Film arxivi");
        var week = db.Week;
        int chosen = db.Data.Votes.Find(v => v.Week == week && v.Member == me)?.Movie ?? 0;
        L(frame, vote ? "Klassik gecələr" : "Film arxivi", 10, 78, 650, 45, 27, null, true);
        var search = Input(frame, "Film və ya janr axtar", 720, 82, 324);
        L(frame, vote ? $"{week:dd.MM} – {week.AddDays(6):dd.MM}    /    Hər həftə bir səs. Qalib gələn həftə cümə, şənbə və bazar saat 20:00-da nümayiş olunur." : "Filmə toxunaraq məlumatları və mövcud seansları gör.", 10, 128, 1030, 32, 16, Muted);
        var line = db.Data.Movies.Find(m => m.Id == win?.Movie)?.Title ?? "";
        if (vote) L(frame, (chosen == 0 ? "Səsini ver" : "Səsin qeydə alınıb") + (line != "" ? "     •     Ötən həftənin qalibi   /   " + line : ""), 10, 168, 1024, 35, 17, Mint, true);
        var grid = Box(frame, 10, vote ? 218 : 175, 1040, vote ? 427 : 470, Night, true);
        void Draw()
        {
            grid.AutoScrollPosition = Point.Empty; Clear(grid);
            Cards(grid, films.Where(m => ($"{m.Title} {m.Genre}").Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray(), vote, chosen, week);
        }
        search.TextChanged += (_, _) => Draw(); Draw();
    }
    void Cards(Control list, Movie[] films, bool vote, int chosen, DateTime week)
    {
        if (films.Length == 0) L(list, "Film tapılmadı.", 0, 10, 600, 45, 18, Muted);
        int i = 0;
        foreach (var m in films)
        {
            int id = (int)m.Id;
            var c = Box(list, (i % 5) * 206, (i / 5) * (vote ? 389 : 333), 192, vote ? 374 : 319);
            i++;
            var pic = Photo(c, Poster(m), 18, 0, 156, 234);
            pic.SizeMode = PictureBoxSizeMode.Zoom; pic.Cursor = Cursors.Hand; pic.Click += async (_, _) => await Run(() => Details(m));
            B(c, (string)m.Title, 0, 235, 192, () => Details(m), PanelBg, 36);
            var tag = vote ? $"{m.Year}    •    {db.Data.Votes.Count(v => v.Movie == id && v.Week == week)} səs" : $"{m.Year}   /   {m.Minutes} dəq";
            L(c, tag, 17, 272, 170, 32, 14, Muted);
            if (vote)
            {
                if (chosen != 0)
                {
                    var state = L(c, chosen == id ? "✓  Sənin seçimin" : "Səs verilib", 12, 317, 168, 38, 15, chosen == id ? Mint : Muted, true);
                    state.TextAlign = ContentAlignment.MiddleCenter;
                    continue;
                }
                B(c, "Səs ver", 12, 317, 168, async () =>
                {
                    if (!Confirm($"{m.Title} filminə səs verirsən? Bu həftə seçimi dəyişmək olmur.")) return;
                    db.Vote(me, id, week); await Catalog(true);
                }, Mint);
            }
        }
    }
    async Task Details(Movie movie)
    {
        await Task.Yield();
        var shows = db.Data.Shows.Where(x => x.Movie == movie.Id && x.Starts > db.Now).OrderBy(x => x.Starts).ToArray();
        Header("Afişa");
        Photo(frame, Poster(movie), 12, 93, 342, 513).SizeMode = PictureBoxSizeMode.Zoom;
        L(frame, $"{movie.Genre}    /    {movie.Year}    /    {movie.Minutes} dəq", 389, 88, 650, 32, 15, Mint, true);
        L(frame, (string)movie.Title, 386, 124, 650, 56, 33, null, true);
        L(frame, (string)movie.Info, 388, 182, 648, 86, 17, Muted);
        L(frame, "Seans seç", 388, 277, 330, 42, 22, null, true);
        B(frame, "←  Afişa", 890, 279, 148, Home);
        var rows = Box(frame, 390, 330, 654, 305, Night, true);
        if (shows.Length == 0) L(rows, "Hazırda planlaşdırılmış seans yoxdur.", 0, 8, 600, 45, 17, Muted);
        int i = 0;
        foreach (var s in shows)
        {
            var row = Box(rows, 0, i++ * 62, 623, 54);
            L(row, $"{s.Starts:dd.MM.yyyy    HH:mm}", 12, 4, 202, 44, 17, null, true);
            L(row, $"Zal {s.Hall}    •    {60 - db.Taken(s.Id).Count} boş yer", 216, 4, 178, 44, 15, Muted);
            L(row, Money(Store.Price), 399, 4, 80, 44, 16, Gold, true);
            B(row, "Yerlər  →", 483, 8, 128, () => Seats(movie, s), Mint);
        }
    }
    async Task Seats(Movie m, Show s)
    {
        await Task.Yield();
        var taken = db.Taken(s.Id);
        Header("Afişa");
        L(frame, "Yerini seç", 10, 82, 326, 46, 28, null, true);
        B(frame, "←  Seanslar", 471, 86, 147, () => Details(m));
        var map = Box(frame, 10, 149, 610, 462);
        Box(map, 54, 24, 500, 4, Mint); L(map, "E K R A N", 271, 32, 150, 28, 14, Muted, true);
        var cart = Box(frame, 640, 149, 408, 462);
        L(cart, (string)m.Title, 22, 12, 365, 54, 23, null, true);
        L(cart, $"{s.Starts:dd.MM.yyyy    HH:mm}    /    Zal {s.Hall}", 22, 67, 366, 29, 16, Muted);
        decimal price = Store.Price;
        L(cart, $"Bütün yerlər   •   {Money(price)}", 22, 106, 362, 32, 16, Gold);
        var names = L(cart, "Oturacaq seçilməyib", 22, 146, 356, 79, 16);
        var total = L(cart, "0 ₼", 22, 228, 358, 51, 29, Mint, true);
        var pay = Pick(cart, role == "Müştəri" ? ["Kart (test)"] : ["Nağd (test)", "Kart (test)"], 23, 297, 359);
        var selected = new SortedSet<int>();
        for (int row = 0; row < 6; row++)
        {
            L(map, ((char)(65 + row)).ToString(), 13, 78 + row * 51, 28, 42, 16, Muted, true);
            for (int col = 0; col < 10; col++)
            {
                int n = row * 10 + col + 1;
                var normal = Soft;
                Button seat = null!;
                seat = B(map, (col + 1).ToString(), 44 + col * 51 + (col >= 5 ? 24 : 0), 78 + row * 51, 44, () =>
                {
                    if (!selected.Add(n)) selected.Remove(n);
                    seat.BackColor = selected.Contains(n) ? Mint : normal;
                    seat.ForeColor = selected.Contains(n) ? Night : Color.White;
                    names.Text = selected.Count == 0 ? "Oturacaq seçilməyib" : string.Join(", ", selected.Select(Seat));
                    total.Text = Money(selected.Count * price);
                    return Done;
                }, taken.Contains(n) ? Hex("50303F") : normal, 41);
                seat.Enabled = !taken.Contains(n);
            }
        }
        L(map, "■  Boş", 41, 402, 103, 30, 15, Muted); L(map, "■  Seçilib", 166, 402, 114, 30, 15, Mint);
        L(map, "■  Satılıb", 316, 402, 131, 30, 15, Red);
        B(cart, "Alışı təsdiqlə   →", 23, 347, 359, async () =>
        {
            if (selected.Count == 0 || !Confirm($"{selected.Count} bilet • {total.Text}\nTest ödənişini təsdiqləyirsən?")) return;
            db.Buy(me, s.Id, selected.ToArray(), pay.Text);
            await Tickets();
        }, Mint, 52);
        L(cart, "Simulyasiya • real ödəniş aparılmır.", 22, 408, 365, 32, 14, Muted);
    }
    #endregion

    #region 3. Biletlər, QR kod və kassa
    async Task Tickets()
    {
        await Task.Yield();
        var data = db.Passes().Where(x => x.Ticket.Owner == me).ToArray();
        Header("Biletlərim");
        L(frame, "Biletlərim", 10, 82, 445, 50, 28, null, true);
        L(frame, "QR kodu göstərmək və ya bileti çap etmək üçün siyahıdan seçim et.", 10, 136, 985, 36, 16, Muted);
        var list = Box(frame, 10, 192, 1040, 447, Night, true);
        if (data.Length == 0) L(list, "Hələ bilet almamısan.", 0, 5, 620, 49, 18, Muted);
        var i = 0;
        foreach (var r in data)
        {
            var row = Box(list, 0, i++ * 84, 1010, 74);
            L(row, (string)r.Title, 17, 4, 278, 37, 18, null, true);
            L(row, $"{r.Show.Starts:dd.MM.yyyy    HH:mm}    /    Zal {r.Show.Hall}", 17, 39, 284, 28, 15, Muted);
            L(row, Seat((int)r.Ticket.Seat) + "    •    " + Money(Store.Price), 307, 10, 156, 54, 17, Gold, true);
            var status = (bool)r.Ticket.Cancelled ? "Ləğv edilib" : (bool)r.Ticket.Used ? "İstifadə edilib" : r.Show.Starts > db.Now ? "Aktiv" : "Vaxtı keçib";
            L(row, status, 482, 10, 165, 54, 16, status == "Aktiv" ? Mint : Muted);
            if (status == "Aktiv")
                B(row, "Ləğv et", 694, 18, 130, async () =>
                {
                    if (!Confirm("Bileti ləğv etmək istəyirsən?")) return;
                    if (!db.Change(r.Ticket.Code, me, false)) Note("Bileti ləğv etmək mümkün olmadı.");
                    await Tickets();
                });
            if (!(bool)r.Ticket.Cancelled) B(row, "Biletə bax", 840, 18, 151, () => { ShowTicket(r, status); return Done; }, Mint);
        }
    }
    void ShowTicket(Pass r, string state)
    {
        using var popup = new Form { ClientSize = new(720, 375), BackColor = Night, ForeColor = Color.White, Text = "KADR • Elektron bilet", StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false };
        var code = r.Ticket.Code.ToString()!;
        using var qr = new QRCodeGenerator();
        using var data = qr.CreateQrCode(code, QRCodeGenerator.ECCLevel.M);
        using var png = new PngByteQRCode(data);
        using var stream = new MemoryStream(png.GetGraphic(7));
        using var img = Image.FromStream(stream);
        var card = Box(popup, 16, 16, 688, 281, Color.White);
        L(card, "KADR   /   " + state, 20, 10, 375, 46, 20, Color.DarkSlateGray, true);
        L(card, (string)r.Title, 19, 60, 417, 47, 26, Night, true);
        L(card, $"{r.Show.Starts:dd.MM.yyyy    HH:mm}\nZal {r.Show.Hall}     /     Yer {Seat((int)r.Ticket.Seat)}     /     {Money(Store.Price)}", 20, 114, 407, 78, 19, Night, true);
        L(card, code, 19, 211, 427, 38, 15, Night);
        Photo(card, img, 438, 24, 230, 230);
        void ActionButton(string name, int x, Action click)
        {
            var button = Put(popup, new Button { Text = name, BackColor = Soft, FlatStyle = FlatStyle.Flat, Font = F(15, true) }, x, 313, 218, 42);
            button.FlatAppearance.BorderSize = 0;
            button.Click += (_, _) => { try { click(); } catch (Exception e) { Note(e.Message); } };
        }
        using var ticket = new Bitmap(card.Width, card.Height);
        popup.Shown += (_, _) => card.DrawToBitmap(ticket, card.ClientRectangle);
        ActionButton("Kodu kopyala", 16, () => Clipboard.SetText(code));
        ActionButton("PNG kimi saxla", 251, () =>
        {
            using var dialog = new SaveFileDialog { Filter = "PNG|*.png", FileName = "Kadr-" + code };
            if (dialog.ShowDialog() == DialogResult.OK) ticket.Save(dialog.FileName, System.Drawing.Imaging.ImageFormat.Png);
        });
        ActionButton("Çap et  /  PDF", 486, () =>
        {
            using var doc = new PrintDocument();
            doc.PrintPage += (_, e) => e.Graphics!.DrawImage(ticket, 46, 66, 688, 281);
            using var dialog = new PrintDialog { Document = doc, UseEXDialog = true };
            if (dialog.ShowDialog() == DialogResult.OK) doc.Print();
        });
        popup.ShowDialog(this);
    }
    Task Cash()
    {
        Header("Kassa");
        L(frame, "Bilet yoxlanışı", 10, 93, 695, 56, 29, null, true);
        L(frame, "QR oxuyucudan gələn kodu və ya bilet nömrəsini daxil et.", 10, 150, 900, 42, 17, Muted);
        var field = Input(frame, "Biletin UUID kodu", 10, 217, 630);
        var result = L(frame, "", 10, 287, 1020, 110, 20, Mint, true);
        B(frame, "Yoxla", 659, 217, 178, async () =>
        {
            result.Text = "";
            if (!Guid.TryParse(field.Text.Trim(), out var id)) { Note("Kod düzgün deyil."); return; }
            await Task.Yield();
            var r = db.Passes().FirstOrDefault(p => p.Ticket.Code == id);
            if (r == null) { result.Text = "Bilet tapılmadı."; return; }
            string info = $"{r.Title}    /    {r.Show.Starts:dd.MM.yyyy HH:mm}    /    Zal {r.Show.Hall}    /    {Seat((int)r.Ticket.Seat)}";
            result.Text = info + "\n" + ((bool)r.Ticket.Cancelled ? "Ləğv edilib" : (bool)r.Ticket.Used ? "Artıq istifadə olunub" : !db.Valid(r) ? "Giriş vaxtı deyil." : "Giriş mümkündür.");
            if ((bool)r.Ticket.Cancelled || (bool)r.Ticket.Used || !db.Valid(r) || !Confirm(info + "\nGirişi qeydə al?")) return;
            result.Text = db.Change(id, me, true) ? "✓  Giriş qeydə alındı." : "Giriş rədd edildi.";
        }, Mint);
        B(frame, "Bilet sat   →", 850, 217, 192, Home);
        L(frame, "Giriş seansdan 60 dəqiqə əvvəl açılır və başlanğıcdan 30 dəqiqə sonra bağlanır.", 10, 434, 1000, 54, 16, Muted);
        return Done;
    }
    #endregion

    #region 4. İdarəetmə və hesabatlar
    async Task Manage()
    {
        await Task.Yield();
        var films = db.Data.Movies.ToArray();
        var users = db.Data.Members.Where(u => u.Id != me).ToArray();
        Header("İdarəetmə");
        L(frame, "İdarəetmə", 10, 75, 670, 53, 28, null, true);
        var a = Box(frame, 10, 143, 503, 492);
        L(a, "Film məlumatları", 20, 9, 430, 45, 21, null, true);
        var film = Pick(a, ["＋  Yeni film", .. films.Select(m => (string)m.Title)], 22, 65, 457);
        var name = Input(a, "Filmin adı", 22, 110, 457);
        var genre = Input(a, "Janr", 22, 162, 214);
        var year = Input(a, "İl", 245, 162, 100);
        var minutes = Input(a, "Dəqiqə", 354, 162, 125);
        var info = Input(a, "Qısa təsvir", 22, 214, 457);
        var category = Pick(a, ["Adi film", "Klassik • səsvermə"], 22, 269, 221);
        var active = Pick(a, ["Aktiv", "Arxivə köçür"], 254, 269, 225);
        byte[]? photo = null;
        Button upload = null!;
        upload = B(a, "Afişa seç  •  JPG / PNG", 22, 320, 457, () =>
        {
            using var dialog = new OpenFileDialog { Filter = "Afişa|*.jpg;*.jpeg;*.png" };
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                using var src = Image.FromFile(dialog.FileName);
                using var dst = new Bitmap(src, 500, 750);
                using var ms = new MemoryStream(); dst.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                photo = ms.ToArray(); upload.Text = "✓  Afişa seçildi";
            }
            return Done;

        });
        film.SelectedIndexChanged += (_, _) =>
        {
            var m = film.SelectedIndex == 0 ? null : films[film.SelectedIndex - 1];
            name.Text = m?.Title.ToString() ?? ""; genre.Text = m?.Genre.ToString() ?? "";
            year.Text = m?.Year.ToString() ?? ""; minutes.Text = m?.Minutes.ToString() ?? "";
            info.Text = m?.Info.ToString() ?? ""; photo = null; upload.Text = "Afişa seç  •  JPG / PNG";
            category.SelectedIndex = m != null && (bool)m.Classic ? 1 : 0;
            active.SelectedIndex = m != null && !(bool)m.Active ? 1 : 0;
        };
        B(a, "Yadda saxla", 22, 376, 457, async () =>
        {
            if (!int.TryParse(year.Text, out var y) || y < 1888 || y > 2100 || !int.TryParse(minutes.Text, out var min) || min < 1 || min > 220 || name.Text.Trim() == "" || genre.Text.Trim() == "")
            { Note("Adı, janrı, ili və müddəti (1–220 dəqiqə) yoxla."); return; }
            var old = film.SelectedIndex == 0 ? null : films[film.SelectedIndex - 1];
            if (old == null && photo == null) { Note("Afişa seç."); return; }
            db.Edit(new Movie(old?.Id ?? films.Length + 1, name.Text.Trim(), y, genre.Text.Trim(), min, info.Text,
                old?.Poster ?? "", category.SelectedIndex == 1, active.SelectedIndex == 0, photo ?? old?.ImageData));
            await Manage();
        }, Mint, 43);
        L(a, "Arxivə köçürmək mövcud seansları ləğv etmir.", 21, 435, 466, 42, 14, Muted);
        var b = Box(frame, 530, 143, 518, 286);
        L(b, "Seans yarat   /   Zal 3", 20, 8, 480, 45, 21, null, true);
        var selected = Pick(b, films.Select(m => (string)m.Title).ToArray(), 23, 64, 470);
        var date = Put(b, new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy", Font = F(16), Value = DateTime.Today.AddDays(1) }, 23, 114, 166, 37);
        var time = Pick(b, ["10:00", "15:00"], 203, 114, 126);
        L(b, "Bilet   /   8 ₼", 341, 109, 152, 40, 16, Gold, true);
        B(b, "Seans əlavə et", 23, 165, 470, async () =>
        {
            var starts = DateTime.SpecifyKind(date.Value.Date + TimeSpan.Parse(time.Text), DateTimeKind.Unspecified);
            db.AddShow(selected.SelectedItem != null ? films[selected.SelectedIndex] : films[0], starts);
            Note("Seans yaradıldı."); await Done;
        }, Mint, 43);
        L(b, "20:00 seansı həftəlik qalib üçün ayrılıb.", 23, 221, 475, 40, 14, Muted);
        var people = Box(frame, 530, 445, 518, 190);
        L(people, "İstifadəçi rolları", 20, 9, 440, 45, 21, null, true);
        if (users.Length == 0) { L(people, "Hələ başqa hesab yoxdur.", 22, 68, 460, 50, 16, Muted); return; }
        var user = Pick(people, users.Select(u => $"{u.Email}   /   {u.Role}").ToArray(), 22, 61, 471);
        var type = Pick(people, ["Müştəri", "Kassir", "Admin"], 22, 117, 207);
        B(people, "Rolu dəyiş", 244, 111, 249, async () =>
        {
            if (!Confirm($"{user.Text} → {type.Text}?")) return;
            db.Role(users[user.SelectedIndex].Id, type.Text); await Manage();
        }, Mint);
    }
    async Task Stats()
    {
        await Task.Yield();
        var now = db.Now;
        var list = db.Passes().Where(x => !x.Ticket.Cancelled).GroupBy(x => x.Title)
            .OrderByDescending(g => g.Count()).Select(g => new object[]{
            g.Key,g.LongCount(),Store.Price*g.Count(),
            Store.Price*g.Count(x=>x.Ticket.Sold.Date==now.Date),
            Store.Price*g.Count(x=>x.Ticket.Sold.Month==now.Month&&x.Ticket.Sold.Year==now.Year)
        }).ToArray();
        Header("Hesabat");
        L(frame, "Satış hesabatı", 10, 82, 600, 54, 28, null, true);
        B(frame, "CSV yüklə   ↓", 866, 87, 179, () =>
        {
            using var d = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "Kadr-hesabat" };
            if (d.ShowDialog() == DialogResult.OK)
            {
                string Safe(string name) => "\"'" + name.Replace("\"", "\"\"") + "\"";
                File.WriteAllLines(d.FileName, ["Film;Bilet;Cəmi AZN;Bu gün;Bu ay", .. list.Select(r => $"{Safe((string)r[0])};{r[1]};{r[2]};{r[3]};{r[4]}")], new UTF8Encoding(true));
            }
            return Done;
        }, Mint);
        void Metric(int x, string title, string value)
        {
            var p = Box(frame, x, 156, 248, 112); L(p, title, 15, 9, 214, 34, 15, Muted);
            L(p, value, 15, 43, 217, 55, 27, Mint, true);
        }
        Metric(10, "Satılmış bilet", list.Sum(r => (long)r[1]).ToString());
        Metric(273, "Bu gün", Money(list.Sum(r => (decimal)r[3])));
        Metric(536, "Bu ay", Money(list.Sum(r => (decimal)r[4])));
        Metric(799, "Ümumi gəlir", Money(list.Sum(r => (decimal)r[2])));
        L(frame, "Filmlər üzrə gəlir   /   Ləğvlər çıxılıb", 10, 286, 880, 51, 20, null, true);
        var chart = Box(frame, 10, 352, 1036, 290, Night, true);
        if (list.Length == 0) L(chart, "Hələ satış yoxdur.", 0, 0, 450, 40, 16, Muted);
        int i = 0;
        foreach (var r in list)
        {
            var row = Box(chart, 0, i++ * 54, 1000, 48);
            L(row, (string)r[0], 13, 4, 246, 40, 16, null, true);
            Box(row, 265, 19, Math.Max(2, (int)(462 * (decimal)r[2] / (decimal)list[0][2])), 10, Mint);
            L(row, $"{r[1]} bilet", 752, 4, 110, 40, 15, Muted);
            L(row, Money((decimal)r[2]), 873, 4, 120, 40, 16, Gold, true);
        }
    }
    #endregion
}
#endif

#region 5. Filmlər və təsvirləri
static class Selection
{
    public static List<Movie> All() => [
        new(1,"Thesis",1996,"Psixoloji triller",125,"Alejandro Amenábar • İspaniya\nAnxela ekrandakı zorakılıq haqqında diplom işi yazarkən universitetdə gizlədilən videokaseti tapır.","01"),
        new(2,"Fish Story",2009,"Musiqili fantastika",112,"Yoşihiro Nakamura • Yaponiya\nDünyaya kometa yaxınlaşır. Vaxtilə heç kimin dinləmədiyi pank mahnısı müxtəlif nəsillərin hekayələrini birləşdirir.","02"),
        new(3,"Dear Zachary",2008,"Sənədli film",93,"Kurt Kuenne • ABŞ\nA Letter to a Son About His Father. Rejissor dostu Endryunun xatirəsini oğlu Zakari üçün müsahibələrdə yaşadır.","03"),
        new(4,"Kes",1969,"Dram",112,"Ken Louç • Böyük Britaniya\nMədən şəhərciyində yaşayan Billi bir kerkənəz tapır. Onu öyrətmək oğlanın gündəlik həyatını dəyişir.","04"),
        new(5,"Come and See",1985,"Müharibə dramı",142,"Elem Klimov • SSRİ\nİşğal altındakı Belarusda partizanlara qoşulan yeniyetmə müharibənin dəhşəti ilə üzləşir.","05"),
        new(6,"Incendies",2010,"Dram",131,"Deni Vilnöv • Kanada, Fransa\nƏkizlər analarının vəsiyyətinə əsasən iki məktubu çatdırmaq üçün ailə tarixinin izinə düşürlər.","06"),
        new(7,"Thelma & Louise",1991,"Yol filmi",129,"Ridli Skott • ABŞ\nİki rəfiqənin qısa istirahət planı gözlənilməz hadisədən sonra uzun bir qaçışa çevrilir.","07"),
        new(8,"Grave of the Fireflies",1988,"Animasiya",89,"İsao Takahata • Yaponiya\nMüharibənin son aylarında Seyta və balaca bacısı Setsuko dağıdılmış şəhərdə sığınacaq axtarırlar.","08"),
        new(9,"City of God",2002,"Kriminal dram",130,"Fernando Meyrelles və Katia Lund • Braziliya\nRio məhəlləsində böyüyən gənc fotoqraf kamerası ilə ətrafındakı dəyişiklikləri qeydə alır.","09"),
        new(10,"The Shining",1980,"Psixoloji qorxu",144,"Stenli Kubrik • ABŞ versiyası\nYazıçı ailəsi ilə birlikdə qışda boş qalan dağ otelinə köçür. Qar yolları bağladıqca evdə gərginlik artır.","10"),
        new(11,"The Thing",1982,"Elmi fantastika",109,"Con Karpenter • ABŞ\nAntarktidadakı tədqiqatçılar canlıların görünüşünü təkrarlaya bilən varlıqla qarşılaşırlar.","11"),
        new(12,"Run Lola Run",1998,"Triller",80,"Tom Tıkver • Almaniya\nLolanın sevgilisini xilas etmək üçün cəmi iyirmi dəqiqəsi var. Kiçik bir qərar hadisələrin gedişini dəyişir.","12")
    ];
}
#endregion

#region 6. Məlumat modelləri, JSON yaddaşı və satış qaydaları
record Movie(int Id, string Title, int Year, string Genre, int Minutes, string Info, string Poster, bool Classic = true, bool Active = true, byte[]? ImageData = null);
record Member(int Id, string Email, string Role, string Password);
record Show(int Id, int Movie, int Hall, DateTime Starts);
record Ticket(Guid Code, int Owner, int ShowId, int Seat, DateTime Sold, string Payment, bool Used = false, bool Cancelled = false);
record Pass(Ticket Ticket, Show Show, string Title);
record Ballot(DateTime Week, int Member, int Movie);
record Result(DateTime Week, int Movie);
class Library
{
    public List<Member> Members { get; set; } = [];
    public List<Movie> Movies { get; set; } = Selection.All();
    public List<Show> Shows { get; set; } = [];
    public List<Ticket> Tickets { get; set; } = [];
    public List<Ballot> Votes { get; set; } = [];
    public List<Result> Winners { get; set; } = [];
}

// Bir Windows profili üçün JSON faylı. Eyni vaxtda yalnız bir proqram yaza bilər.
sealed class Store : IDisposable
{
    public const decimal Price = 8m;
    readonly string file;
    readonly FileStream guard;
    readonly Func<DateTime> clock;
    public DateTime Now => clock();
    public DateTime Week => Now.Date.AddDays(-(((int)Now.DayOfWeek + 6) % 7));
    public Library Data { get; private set; }
    public Store(string? folder = null, Func<DateTime>? time = null)
    {
        clock = time ?? (() => DateTime.UtcNow.AddHours(4));
        folder ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LumenKadr");
        Directory.CreateDirectory(folder);
        file = Path.Combine(folder, "kadr.json");
        try { guard = new FileStream(file + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None); }
        catch (IOException) { throw new Exception("KADR artıq açıqdır və ya məlumat qovluğu əlçatan deyil."); }
        try
        {
            Data = File.Exists(file) ? Read() : new Library();
            Refresh();
        }
        catch { guard.Dispose(); throw; }
    }
    Library Read() => JsonSerializer.Deserialize<Library>(File.ReadAllBytes(file)) ?? throw new InvalidDataException("Fayl boşdur.");
    public void Dispose() => guard.Dispose();
    void Save()
    {
        try
        {
            using (var f = File.Create(file + ".new")) { JsonSerializer.Serialize(f, Data); f.Flush(true); }
            if (File.Exists(file)) File.Replace(file + ".new", file, file + ".bak");
            else File.Move(file + ".new", file);
        }
        catch { if (File.Exists(file)) Data = Read(); throw; }
    }
    static byte[] Hash(string text, byte[] salt) => Rfc2898DeriveBytes.Pbkdf2(text, salt, 600000, HashAlgorithmName.SHA256, 32);
    public Member Account(string email, string pass, bool register)
    {
        email = email.Trim().ToLowerInvariant();
        if (!System.Net.Mail.MailAddress.TryCreate(email, out var address) || address.Address != email || pass.Length < 8)
            throw new Exception("E-poçt formatını və şifrənin uzunluğunu yoxla. Ən azı 8 simvol lazımdır.");
        var user = Data.Members.Find(x => x.Email == email);
        if (register)
        {
            if (user != null) throw new Exception("Bu e-poçt artıq qeydiyyatdan keçib.");
            var salt = RandomNumberGenerator.GetBytes(16);
            user = new(Data.Members.Count + 1, email, Data.Members.Count == 0 ? "Admin" : "Müştəri", Convert.ToHexString(salt) + "." + Convert.ToHexString(Hash(pass, salt)));
            Data.Members.Add(user); Save(); return user;
        }
        if (user != null)
        {
            var parts = user.Password.Split('.');
            if (CryptographicOperations.FixedTimeEquals(Hash(pass, Convert.FromHexString(parts[0])), Convert.FromHexString(parts[1]))) return user;
        }
        throw new Exception("E-poçt və ya şifrə yanlışdır.");
    }
    public void Role(int id, string role)
    {
        int index = Data.Members.FindIndex(x => x.Id == id);
        Data.Members[index] = Data.Members[index] with { Role = role }; Save();
    }
    public void Edit(Movie m)
    {
        if (Data.Movies.Any(x => x.Id != m.Id && x.Title.Equals(m.Title, StringComparison.OrdinalIgnoreCase))) throw new Exception("Bu film artıq var.");
        int index = Data.Movies.FindIndex(x => x.Id == m.Id);
        if (index < 0) Data.Movies.Add(m); else Data.Movies[index] = m;
        Save();
    }
    bool Schedule(int movie, int hall, DateTime start)
    {
        if (start <= Now || Data.Shows.Any(x => x.Hall == hall && x.Starts == start)) return false;
        Data.Shows.Add(new(Data.Shows.Count + 1, movie, hall, start)); return true;
    }
    public void AddShow(Movie m, DateTime start)
    {
        if (!m.Active || !(start.Hour is 10 or 15) || !Schedule(m.Id, 3, start)) throw new Exception("Zal doludur, film arxivdədir və ya vaxt keçib.");
        Save();
    }
    public void Refresh()
    {
        int previous = Data.Shows.Count, results = Data.Winners.Count;
        var week = Week;
        var votes = Data.Votes.Where(x => x.Week == week.AddDays(-7));
        var winner = Data.Winners.Find(x => x.Week == week);
        if (winner == null && votes.Any())
        {
            int movie = votes.GroupBy(x => x.Movie).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;
            winner = new(week, movie); Data.Winners.Add(winner);
        }
        if (winner != null) for (int day = 4; day <= 6; day++) Schedule(winner.Movie, 3, week.AddDays(day).AddHours(20));
        var titles = Data.Movies.Where(x => x.Active).ToArray();
        var today = Now.Date;
        for (int d = 0; d < 7 && titles.Length > 0; d++)
        {
            var date = today.AddDays(d);
            for (int i = 0; i < 6; i++)
            {
                var film = titles[(DateOnly.FromDateTime(date).DayNumber * 6 + i) % titles.Length];
                Schedule(film.Id, 1 + i / 3, date.AddHours(11 + i % 3 * 4));
            }
        }
        if (previous != Data.Shows.Count || results != Data.Winners.Count || !File.Exists(file)) Save();
    }
    public void Vote(int user, int movie, DateTime week)
    {
        if (week != Week || Data.Votes.Any(v => v.Week == week && v.Member == user) || !Data.Movies.Any(m => m.Id == movie && m.Classic && m.Active))
            throw new Exception("Səs qəbul edilmədi. Həftəni və əvvəlki səsini yoxla.");
        Data.Votes.Add(new(week, user, movie)); Save();
    }
    public HashSet<int> Taken(int show) => Data.Tickets.Where(t => t.ShowId == show && !t.Cancelled).Select(t => t.Seat).ToHashSet();
    public void Buy(int user, int show, int[] seats, string method)
    {
        var taken = Taken(show);
        if (!Data.Shows.Any(s => s.Id == show && s.Starts > Now)) throw new Exception("Seans başlayıb.");
        if (seats.Length == 0 || seats.Any(n => n < 1 || n > 60 || !taken.Add(n))) throw new Exception("Oturacaq artıq satılıb və ya seçim yanlışdır.");
        foreach (var n in seats) Data.Tickets.Add(new(Guid.NewGuid(), user, show, n, Now, method));
        Save();
    }
    public IEnumerable<Pass> Passes() => from t in Data.Tickets
                                         join s in Data.Shows on t.ShowId equals s.Id
                                         join m in Data.Movies on s.Movie equals m.Id
                                         orderby t.Sold descending
                                         select new Pass(t, s, m.Title);
    public bool Valid(Pass p) => Now >= p.Show.Starts.AddMinutes(-60) && Now <= p.Show.Starts.AddMinutes(30);
    public bool Change(Guid code, int actor, bool admit)
    {
        var p = Passes().FirstOrDefault(x => x.Ticket.Code == code);
        if (p == null || p.Ticket.Used || p.Ticket.Cancelled) return false;
        if (admit ? !Valid(p) || !Data.Members.Any(u => u.Id == actor && u.Role != "Müştəri") : p.Ticket.Owner != actor || p.Show.Starts <= Now) return false;
        Data.Tickets[Data.Tickets.IndexOf(p.Ticket)] = p.Ticket with { Used = admit, Cancelled = !admit };
        Save(); return true;
    }
}
#endregion

#if KADR_TESTS
#region 7. Avtomatik yoxlamalar
static class Tests
{
    static void Main()
    {
        var dir=Directory.CreateTempSubdirectory("kadr-").FullName;
        var now=new DateTime(2026,12,20,13,00,00);
        void Check(bool value,string name)
        {
            if(!value)throw new Exception(name);
            Console.WriteLine("OK  "+name);
        }
        bool Reject(Action action){try{action();return false;}catch{return true;}}
        using(var db=new Store(dir,()=>now))
        {
            var admin=db.Account("admin@example.org","pass1234",true);
            var user=db.Account("test@example.org","pass2345",true);
            Check(admin.Role=="Admin"&&user.Role=="Müştəri","Roles");
            Check(db.Data.Shows.Select(x=>x.Movie).Distinct().Count()==12,"All films");
            var show=db.Data.Shows.First();
            db.Buy(2,show.Id,[1,60],"test");
            Check(db.Passes().Count()*Store.Price==16m,"A1 + F10");
            Check(Reject(()=>db.Buy(1,show.Id,[2,60],"test"))&&!db.Taken(show.Id).Contains(2),"Atomic purchase");
            db.Vote(1,8,db.Week);
            Check(Reject(()=>db.Vote(1,3,db.Week)),"Duplicate vote");
            db.Vote(2,8,db.Week);
            db.AddShow(db.Data.Movies[3],now.Date.AddDays(1).AddHours(15));
            Check(Reject(()=>db.AddShow(db.Data.Movies[4],now.Date.AddDays(1).AddHours(15))),"Hall conflict");
        }
        using(var db=new Store(dir,()=>now))
        {
            Check(db.Account("test@example.org","pass2345",false).Id==2&&db.Passes().Count()==2,"Reload");
            var t=db.Passes().First();
            Check(db.Change(t.Ticket.Code,2,false),"Cancellation");
            db.Buy(1,t.Show.Id,[t.Ticket.Seat],"test");
            now=t.Show.Starts.AddMinutes(-15);
            var last=db.Passes().First(x=>!x.Ticket.Cancelled);
            Check(db.Change(last.Ticket.Code,1,true)&&!db.Change(last.Ticket.Code,1,true),"Single admission");
            now=new DateTime(2026,12,21,09,00,00);
            db.Refresh();db.Refresh();
            Check(db.Data.Shows.Count(x=>x.Movie==8&&x.Hall==3&&x.Starts.Hour==20)==3,"Three winner shows");
        }
        Directory.Delete(dir,true);
    }
}
#endregion
#endif
