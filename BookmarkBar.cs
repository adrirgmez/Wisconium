using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

// The row of bookmarks under the address. Folders open as menus, and what doesn't fit goes to the menu at its end.
class BookmarkBar : ToolStrip
{
    readonly Bookmarks marks;
    readonly SiteIcons icons;
    public event Action<string> Open, OpenBehind;
    public event Action<Point, Bookmark> Menu; // right click, in screen coordinates; null when it wasn't on a bookmark
    public event Action Import;

    public BookmarkBar(Bookmarks marks, SiteIcons icons)
    {
        this.marks = marks;
        this.icons = icons;
        Dock = DockStyle.None;
        AutoSize = false;
        GripStyle = ToolStripGripStyle.Hidden;
        Renderer = new MenuLook();
        BackColor = Ui.Surface;
        AccessibleName = "Barra de marcadores";
        ShowItemToolTips = true;
        MouseUp += (_, e) => { if (e.Button == MouseButtons.Right && GetItemAt(e.Location) == null) Menu(PointToScreen(e.Location), null); };
    }

    public void Fill()
    {
        SuspendLayout();
        Padding = new Padding(this.S(6), 0, this.S(6), this.S(4));
        int size = this.S(16);
        ImageScalingSize = new Size(size, size);
        var old = Items.Cast<ToolStripItem>().ToList();
        Items.Clear();
        foreach (var i in old) i.Dispose();
        foreach (var b in marks.Items)
        {
            ToolStripItem item;
            if (b.Items == null) item = new ToolStripButton();
            else
            {
                var folder = new ToolStripDropDownButton { ShowDropDownArrow = false, DropDown = MenuLook.NewMenu() };
                AddTo(folder.DropDownItems, b.Items);
                item = folder;
            }
            item.AutoSize = false;
            item.Font = this.Font(12.5f);
            // Long names are cut, like in other browsers; the whole one is in the tip.
            int Wide(string s) => s == "" ? 0 : TextRenderer.MeasureText(s, item.Font, Size.Empty, TextFormatFlags.NoPrefix).Width;
            var name = b.Name.Length > 40 ? b.Name[..40] + "…" : b.Name;
            while (Wide(name) > this.S(140)) name = name.TrimEnd('…')[..^1].TrimEnd() + "…";
            item.Text = name.Replace("&", "&&");
            item.Size = new Size(size + Wide(name) + this.S(18), this.S(28));
            Dress(item, b);
            Items.Add(item);
        }
        if (marks.Items.Count == 0)
            Items.Add(new ToolStripButton("Importar marcadores de otro navegador…", Glyph(Ui.Import), (_, _) => Import()) { ForeColor = Ui.Dim, Font = this.Font(12.5f) });
        ResumeLayout();
    }

    void AddTo(ToolStripItemCollection into, List<Bookmark> items)
    {
        foreach (var b in items)
        {
            var item = MenuLook.Item(this, (b.Name.Length > 60 ? b.Name[..60] + "…" : b.Name == "" ? b.Url : b.Name).Replace("&", "&&"), null);
            if (b.Items != null) { item.DropDown = MenuLook.NewMenu(); AddTo(item.DropDownItems, b.Items); }
            Dress(item, b);
            into.Add(item);
        }
    }

    void Dress(ToolStripItem item, Bookmark b)
    {
        item.ForeColor = Ui.Text;
        item.Image = b.Items != null ? Glyph(Ui.Folder) : icons.Get(b.Url) ?? Glyph(Ui.Globe);
        item.ImageAlign = item.TextAlign = ContentAlignment.MiddleLeft;
        item.ToolTipText = b.Items != null ? b.Name : b.Name + "\n" + b.Url;
        item.AccessibleName = b.Name == "" ? b.Url : b.Name;
        if (b.Items == null) item.Click += (_, _) => Open(b.Url);
        item.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Middle && b.Items == null) OpenBehind(b.Url);
            if (e.Button == MouseButtons.Right) Menu(Cursor.Position, b);
        };
    }

    readonly Dictionary<(string, int), Bitmap> glyphs = new();
    Bitmap Glyph(string glyph)
    {
        int size = this.S(16);
        if (glyphs.TryGetValue((glyph, size), out var b)) return b;
        b = new Bitmap(size, size);
        using var g = Graphics.FromImage(b);
        Ui.Icon(g, this, glyph, new Rectangle(0, 0, size, size), Ui.Dim, 14);
        return glyphs[(glyph, size)] = b;
    }
}

// Icons of the bookmarked sites, kept on disk by host.
class SiteIcons
{
    const int Max = 200_000; // bytes
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(8), MaxResponseContentBufferSize = Max };
    readonly string folder;
    readonly Dictionary<string, Image> icons = new();

    public SiteIcons(string folder) => this.folder = folder;

    string PathOf(string host) => Path.Combine(folder, host.Replace(':', '_') + ".png");

    public Image Get(string url)
    {
        var host = Browser.HostOf(url);
        if (icons.TryGetValue(host, out var icon)) return icon;
        try { if (File.Exists(PathOf(host))) using (var img = Image.FromStream(new MemoryStream(File.ReadAllBytes(PathOf(host))))) icon = new Bitmap(img); }
        catch (Exception) { } // damaged: as if there were none
        return icons[host] = icon;
    }

    public void Set(string url, Image icon)
    {
        var host = Browser.HostOf(url);
        icons[host] = new Bitmap(icon, 32, 32);
        try { Directory.CreateDirectory(folder); icons[host].Save(PathOf(host)); }
        catch (Exception) { } // still shown until the browser closes
    }

    // Asks each site for its own icon, so the list of bookmarks is never sent to anyone else.
    public async Task Fetch(IEnumerable<string> urls)
    {
        using var few = new SemaphoreSlim(6);
        await Task.WhenAll(urls.Where(u => Get(u) == null).DistinctBy(Browser.HostOf).ToList().Select(async url =>
        {
            await few.WaitAsync();
            try
            {
                var bytes = await http.GetByteArrayAsync(new Uri(new Uri(url), "/favicon.ico"));
                using var img = Image.FromStream(new MemoryStream(bytes));
                Set(url, img);
            }
            catch (Exception) { } // no icon there: it arrives when the page is visited
            finally { few.Release(); }
        }));
    }
}
